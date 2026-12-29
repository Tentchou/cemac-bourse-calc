using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Commands.AjouterFractionnement;
using CemacBourseCalc.Application.Fractionnements.Commands.ModifierFractionnement;
using CemacBourseCalc.Application.Fractionnements.Commands.SupprimerFractionnement;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;
using CemacBourseCalc.Application.Titres.Commands.AjouterCours;
using CemacBourseCalc.Application.Titres.Commands.AjouterDividende;
using CemacBourseCalc.Application.Titres.Interfaces;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Titres;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Action = CemacBourseCalc.Domain.Titres.Action;

namespace CemacBourseCalc.Application.Tests;

/// <summary>La division de l'action SEMC par 16 (chiffres du communiqué BVMAC du 22/12/2026), avec une date d'exemple.</summary>
public class FractionnementTests
{
    private const string Avis = "https://www.bvm-ac.org/echos-du-marche/";
    private static readonly DateOnly Effet = new(2027, 1, 15);
    private static readonly Guid Admin = Guid.CreateVersion7();

    private sealed class FauxTitres(Action action, FauxFractionnements divisions) : ITitresEcriture
    {
        public Task<bool> IsinExisteAsync(string isin, CancellationToken ct) => Task.FromResult(false);
        public Task<bool> EmetteurExisteAsync(Guid emetteurId, CancellationToken ct) => Task.FromResult(true);
        public Task<TypeTitre?> TypeDuTitreAsync(Guid titreId, CancellationToken ct) => Task.FromResult(titreId == action.Id ? TypeTitre.Action : (TypeTitre?)null);
        public Task<bool> CoursExisteAsync(Guid titreId, DateOnly dateSeance, CancellationToken ct) => Task.FromResult(divisions.Cours.Contains(dateSeance));
        public Task<Obligation?> ObligationAsync(Guid titreId, CancellationToken ct) => Task.FromResult<Obligation?>(null);
        public Task<Action?> ActionAsync(Guid titreId, CancellationToken ct) => Task.FromResult<Action?>(action);
        public Task<Titre?> TitreAsync(Guid titreId, CancellationToken ct) => Task.FromResult<Titre?>(action);
        public Task<bool> AHistoriqueAsync(Guid titreId, CancellationToken ct) => Task.FromResult(true);
        public void Ajouter(Titre titre) { }
        public void Supprimer(Titre titre) { }
        public void AjouterCours(Cours cours) => divisions.Cours.Add(cours.DateSeance);
        public void AjouterDividende(Dividende dividende) { }
    }

    private static (ISender Envoi, Action Semc, FauxFractionnements Divisions, FausseBase Base) Monter()
    {
        const string onze = "CM000001000";
        var semc = new Action(Isin.Creer(onze + Isin.ChiffreControle(onze)), "SEMC", Guid.CreateVersion7(), 10_000m, null, 192_473);
        var divisions = new FauxFractionnements { Cours = { new DateOnly(2026, 12, 24) } };
        var (services, base_) = Montage.Creer(Admin, (s, _) =>
        {
            s.AddSingleton<IFractionnementsEcriture>(divisions);
            s.AddSingleton<ITitresEcriture>(new FauxTitres(semc, divisions));
        });
        return (services.GetRequiredService<ISender>(), semc, divisions, base_);
    }

    private static AjouterCoursCommand Cours(Guid id, DateOnly seance, decimal cours) => new(id, seance, null, cours, 5, null);

    [Fact]
    public async Task La_division_prend_effet_avec_le_premier_cours_a_sa_date_et_pas_avant()
    {
        var (envoi, semc, divisions, base_) = Monter();
        Assert.True((await envoi.Send(new AjouterFractionnementCommand(semc.Id, 16, Effet, Avis))).Reussi);

        Assert.True((await envoi.Send(Cours(semc.Id, Effet.AddDays(-1), 53_000m))).Reussi);
        Assert.Equal((10_000m, 192_473L), (semc.Nominal!.Value, semc.NombreTitres));

        Assert.True((await envoi.Send(Cours(semc.Id, Effet.AddDays(3), 3_312m))).Reussi); // le bulletin peut arriver plus tard
        Assert.Equal((625m, 3_079_568L), (semc.Nominal!.Value, semc.NombreTitres));
        Assert.Equal(Effet.AddDays(3), Assert.Single(divisions.Toutes).AppliqueLe);
        Assert.Contains(base_.Journal, j => j.Entite == Journal.EntiteFractionnement && j.Action == Journal.Modification);

        Assert.True((await envoi.Send(Cours(semc.Id, Effet.AddDays(4), 3_300m))).Reussi); // une seule fois
        Assert.Equal(3_079_568L, semc.NombreTitres);
    }

    [Fact]
    public async Task En_attente_elle_se_corrige_ou_se_retire_puis_ne_change_plus()
    {
        var (envoi, semc, divisions, _) = Monter();
        await envoi.Send(new AjouterFractionnementCommand(semc.Id, 10, Effet, Avis));
        var id = Assert.Single(divisions.Toutes).Id;

        Assert.False((await envoi.Send(new AjouterFractionnementCommand(semc.Id, 16, Effet, Avis))).Reussi); // une seule en attente
        Assert.True((await envoi.Send(new ModifierFractionnementCommand(id, 16, Effet, Avis))).Reussi);
        await envoi.Send(Cours(semc.Id, Effet, 3_312m));

        var modification = await envoi.Send(new ModifierFractionnementCommand(id, 10, Effet.AddDays(30), Avis));
        Assert.Contains("ne change plus", modification.Message);
        Assert.Contains("ne change plus", (await envoi.Send(new SupprimerFractionnementCommand(id))).Message);
        Assert.Equal(16, Assert.Single(divisions.Toutes).Facteur);
    }

    [Fact]
    public async Task Une_date_deja_cotee_un_mauvais_lien_ou_un_facteur_1_sont_refuses()
    {
        var (envoi, semc, divisions, _) = Monter();
        Assert.Contains("déjà enregistré", (await envoi.Send(new AjouterFractionnementCommand(semc.Id, 16, new DateOnly(2026, 12, 24), Avis))).Message);
        await Assert.ThrowsAsync<ValidationException>(() => envoi.Send(new AjouterFractionnementCommand(semc.Id, 1, Effet, Avis)));
        await Assert.ThrowsAsync<ValidationException>(() => envoi.Send(new AjouterFractionnementCommand(semc.Id, 16, Effet, "avis")));
        Assert.Empty(divisions.Toutes);
    }

    [Fact]
    public async Task Apres_une_division_un_dividende_sans_date_est_refuse()
    {
        var (envoi, semc, _, _) = Monter();
        await envoi.Send(new AjouterFractionnementCommand(semc.Id, 16, Effet, Avis));
        Assert.True((await envoi.Send(new AjouterDividendeCommand(semc.Id, 2025, 800m, null, null, null))).Reussi);
        await envoi.Send(Cours(semc.Id, Effet, 3_312m));

        Assert.Contains("divisée", (await envoi.Send(new AjouterDividendeCommand(semc.Id, 2026, 55m, null, null, null))).Message);
        Assert.True((await envoi.Send(new AjouterDividendeCommand(semc.Id, 2026, 55m, null, null, new DateOnly(2027, 7, 1)))).Reussi);
    }

    private static TitreReference Reference(DivisionEnAttente? division = null) =>
        new(Guid.NewGuid(), "CM0000010009", "SEMC", "Action", "Actif", null, 192_473, division);

    [Fact]
    public void Une_division_oubliee_arrete_l_import()
    {
        var v = ControleNombreTitres.Verifier(Reference(), 3_079_568, Effet);
        Assert.Equal(16, v.Suspecte);
        Assert.Contains("16 fois moins", v.Probleme);
        Assert.Null(ControleNombreTitres.Verifier(Reference(), 192_473, Effet).Probleme);
        Assert.Null(ControleNombreTitres.Verifier(Reference(), 200_000, Effet).Probleme); // petite augmentation de capital
        Assert.Null(ControleNombreTitres.Verifier(Reference(), null, Effet).Probleme);
        Assert.NotNull(ControleNombreTitres.Verifier(Reference(), 19_247, Effet).Probleme); // regroupement
    }

    [Fact]
    public void Une_division_enregistree_doit_correspondre_au_bulletin()
    {
        var titre = Reference(new DivisionEnAttente(16, Effet));
        Assert.Equal(new ControleNombreTitres.Verdict(Appliquee: 16), ControleNombreTitres.Verifier(titre, 3_079_568, Effet));
        Assert.Contains("corrigez la date", ControleNombreTitres.Verifier(titre, 192_473, Effet).Probleme);
        Assert.Contains("illisible", ControleNombreTitres.Verifier(titre, null, Effet).Probleme);
        Assert.Null(ControleNombreTitres.Verifier(titre, 192_473, Effet.AddDays(-1)).Probleme); // pas encore la date
        Assert.Equal(16, ControleNombreTitres.Verifier(titre, 3_079_568, Effet.AddDays(-1)).Suspecte); // arrivée plus tôt
    }

    [Fact]
    public void Le_jour_de_la_division_n_est_ni_une_hausse_ni_une_baisse()
    {
        var voisines = new SeancesVoisines(Effet, Effet.AddDays(-1), null, Effet);
        var r = ObtenirResumeSeanceQueryHandler.Resumer(voisines, null,
            [new CoursDuJour(Guid.NewGuid(), "SEMC", "Action", 625m, false, 3_312m, 53_000m, 5, null, 16)]);

        Assert.Equal((0, 0), (r.Hausses, r.Baisses));
        Assert.Empty(r.Mouvements);
        Assert.Empty(r.Stables);
        Assert.Equal(16, Assert.Single(r.Divisions!).Facteur);
        Assert.Contains("divisée par 16", ContexteWouri.Construire([], r));
    }
}
