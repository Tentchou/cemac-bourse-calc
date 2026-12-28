using CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;
using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Referentiel.Interfaces;
using CemacBourseCalc.Application.Titres.Interfaces;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Referentiel;
using CemacBourseCalc.Domain.Titres;
using CemacBourseCalc.Infrastructure.Pdf;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Action = CemacBourseCalc.Domain.Titres.Action;

namespace CemacBourseCalc.Application.Tests;

/// <summary>
/// Une action nouvellement cotée, sur le vrai bulletin n° 2658 du 11/12/2026 (RENAPROV FINANCE S.A) : le bulletin
/// suffit à la décrire (émetteur, nom court, nombre de titres prouvé par la capitalisation) ; elle est créée avec
/// la séance, tout ou rien. Une obligation inconnue bloque toujours.
/// </summary>
public class NouvelleActionBulletinTests
{
    private const string Renaprov = "CM0000010082";
    private static readonly Guid Admin = Guid.CreateVersion7();

    private static readonly Lazy<IReadOnlyList<PageBulletin>> Pages = new(() =>
    {
        var pdf = BulletinsDeTest.Lire(BulletinsDeTest.Bulletin2658);
        var pages = new LecteurPdfPig(NullLogger<LecteurPdfPig>.Instance).Lire(pdf, AnalyserBulletinQuery.PagesMaximum, AnalyseurBulletin.SeanceLue);
        Assert.True(pages.Reussi, pages.Message);
        return pages.Valeur!;
    });

    private sealed class PdfDejaLu : ILecteurPdf
    {
        public Common.Result<IReadOnlyList<PageBulletin>> Lire(byte[] contenu, int pagesMaximum, Func<IReadOnlyList<PageBulletin>, bool>? suffisant = null) =>
            Common.Result<IReadOnlyList<PageBulletin>>.Succes(Pages.Value);
    }

    private sealed class Base(IReadOnlyList<TitreReference> titres, IReadOnlyList<EmetteurReference> emetteurs) : IBulletinsLecture
    {
        public Task<IReadOnlyList<TitreReference>> TitresAsync(CancellationToken ct) => Task.FromResult(titres);
        public Task<IReadOnlyList<EmetteurReference>> EmetteursAsync(CancellationToken ct) => Task.FromResult(emetteurs);
        public Task<int> CoursDeLaSeanceAsync(DateOnly dateSeance, CancellationToken ct) => Task.FromResult(0);
    }

    private sealed class SansCalcul : ILectureCalculs
    {
        public Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<string?> ParametreAsync(string cle, CancellationToken ct) => Task.FromResult<string?>("3");
        public Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct) => Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly>());
    }

    /// <summary>Les titres du bulletin, tels qu'en base, sauf ceux qu'on retire (sans caractéristiques : pas de contrôle du coupon).</summary>
    private static List<TitreReference> TitresSauf(params string[] absents) =>
        AnalyseurBulletin.Analyser(Pages.Value).Valeur!.Cours
            .Where(c => !absents.Contains(c.Isin))
            .Select(c => new TitreReference(Guid.NewGuid(), c.Isin, c.Libelle, c.Section, "Actif", null))
            .ToList();

    private static async Task<BulletinAnalyseDto> Analyser(List<TitreReference> titres, params EmetteurReference[] emetteurs)
    {
        var resultat = await new AnalyserBulletinQueryHandler(new PdfDejaLu(), new Base(titres, emetteurs), new SansCalcul())
            .Handle(new AnalyserBulletinQuery("%PDF-"u8.ToArray()), CancellationToken.None);
        Assert.True(resultat.Reussi, resultat.Message);
        return resultat.Valeur!;
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public void Le_bulletin_2658_donne_le_nombre_de_titres_de_RENAPROV_prouve_par_la_capitalisation()
    {
        var bulletin = AnalyseurBulletin.Analyser(Pages.Value).Valeur!;

        Assert.Equal(2658, bulletin.Numero);
        Assert.Empty(bulletin.Anomalies);
        var cours = Assert.Single(bulletin.Cours, c => c.Isin == Renaprov);
        Assert.Equal("RENAPROV FINANCE S.A", cours.Libelle);
        Assert.Equal(21_500m, cours.CoursCloture);
        var capitalisation = Assert.Single(bulletin.Capitalisations, a => a.Isin == Renaprov);
        Assert.Equal("RENAPROV", capitalisation.Nom);
        Assert.Equal(558_919, capitalisation.NombreTitres);
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public async Task Une_action_inconnue_decrite_par_le_bulletin_sera_creee_et_ne_bloque_pas()
    {
        var analyse = await Analyser(TitresSauf(Renaprov));

        Assert.True(analyse.Importable);
        var ligne = Assert.Single(analyse.Lignes, l => l.Isin == Renaprov);
        Assert.Null(ligne.Probleme);
        Assert.Null(ligne.TitreId);
        Assert.Equal(new NouvelleActionDto(Renaprov, "RENAPROV", "RENAPROV FINANCE S.A", null, "CM", 558_919), ligne.NouvelleAction);
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public async Task L_emetteur_deja_en_base_est_reconnu_a_son_nom()
    {
        var emetteur = new EmetteurReference(Guid.NewGuid(), "Renaprov  Finance S.A");

        var analyse = await Analyser(TitresSauf(Renaprov), emetteur);

        Assert.Equal(emetteur.Id, Assert.Single(analyse.Lignes, l => l.Isin == Renaprov).NouvelleAction!.EmetteurId);
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public async Task Une_obligation_inconnue_bloque_toujours()
    {
        var obligation = AnalyseurBulletin.Analyser(Pages.Value).Valeur!.Cours.First(c => c.Section == AnalyseurBulletin.SectionObligation).Isin;

        var analyse = await Analyser(TitresSauf(obligation));

        Assert.False(analyse.Importable);
        var ligne = Assert.Single(analyse.Lignes, l => l.Isin == obligation);
        Assert.Null(ligne.NouvelleAction);
        Assert.Contains("Obligation inconnue", ligne.Probleme);
    }

    // ----- Enregistrement : émetteur, action (sans valeur nominale) et cours, tout ou rien -----

    private sealed class FauxEmetteurs(FausseBase base_) : IEmetteursEcriture
    {
        public List<Emetteur> Emetteurs { get; } = [];
        public Task<bool> NomExisteAsync(string nom, CancellationToken ct) =>
            Task.FromResult(Emetteurs.Any(e => string.Equals(e.Nom, nom, StringComparison.OrdinalIgnoreCase)));
        public void Ajouter(Emetteur emetteur) => base_.Plus_tard(() => Emetteurs.Add(emetteur), () => Emetteurs.Remove(emetteur));
    }

    private sealed class FauxTitres(FausseBase base_, FauxEmetteurs emetteurs) : ITitresEcriture
    {
        public List<Titre> Titres { get; } = [];
        public List<Cours> Cours { get; } = [];
        public Task<bool> IsinExisteAsync(string isin, CancellationToken ct) => Task.FromResult(Titres.Any(t => t.Isin.Valeur == isin));
        public Task<bool> EmetteurExisteAsync(Guid emetteurId, CancellationToken ct) => Task.FromResult(emetteurs.Emetteurs.Any(e => e.Id == emetteurId));
        public Task<TypeTitre?> TypeDuTitreAsync(Guid titreId, CancellationToken ct) => Task.FromResult(Titres.SingleOrDefault(t => t.Id == titreId)?.TypeTitre);
        public Task<bool> CoursExisteAsync(Guid titreId, DateOnly dateSeance, CancellationToken ct) => Task.FromResult(Cours.Any(c => c.TitreId == titreId && c.DateSeance == dateSeance));
        public Task<Obligation?> ObligationAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Action?> ActionAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Titre?> TitreAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> AHistoriqueAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public void Ajouter(Titre titre) => base_.Plus_tard(() => Titres.Add(titre), () => Titres.Remove(titre));
        public void Supprimer(Titre titre) => throw new NotSupportedException();
        public void AjouterCours(Cours cours) => base_.Plus_tard(() => Cours.Add(cours), () => Cours.Remove(cours));
        public void AjouterDividende(Dividende dividende) => throw new NotSupportedException();
    }

    private static (ISender Envoi, FausseBase Base, FauxTitres Titres, FauxEmetteurs Emetteurs) Monter() => Monter(out _);

    private static (ISender Envoi, FausseBase Base, FauxTitres Titres, FauxEmetteurs Emetteurs) Monter(out FaussesSeances seances)
    {
        FaussesSeances lues = null!;
        FauxTitres titres = null!;
        FauxEmetteurs emetteurs = null!;
        var (services, base_) = Montage.Creer(Admin, (s, b) =>
        {
            emetteurs = new FauxEmetteurs(b);
            titres = new FauxTitres(b, emetteurs);
            s.AddSingleton<IEmetteursEcriture>(emetteurs);
            s.AddSingleton<ITitresEcriture>(titres);
            lues = new FaussesSeances(b);
            s.AddSingleton<ISeancesEcriture>(lues);
        });
        seances = lues;
        return (services.GetRequiredService<ISender>(), base_, titres, emetteurs);
    }

    private static readonly DateOnly Seance = new(2026, 12, 11);
    private static readonly NouvelleActionDto NouvelleRenaprov = new(Renaprov, "RENAPROV", "RENAPROV FINANCE S.A", null, "CM", 558_919);

    [Fact]
    public async Task La_seance_cree_l_emetteur_et_l_action_sans_valeur_nominale_puis_ses_cours()
    {
        var (envoi, base_, titres, emetteurs) = Monter();

        var resultat = await envoi.Send(new EnregistrerSeanceCommand(Seance, [NouvelleRenaprov],
            [new CoursSeanceDto(null, Renaprov, 21_500m, 27, null)]));

        Assert.True(resultat.Reussi, resultat.Message);
        Assert.True(resultat.Valeur!.Complet);
        Assert.True(base_.TransactionValidee);
        var emetteur = Assert.Single(emetteurs.Emetteurs);
        Assert.Equal(("RENAPROV FINANCE S.A", TypeEmetteur.Entreprise, PaysCemac.CM), (emetteur.Nom, emetteur.Type, emetteur.PaysCode));
        var action = Assert.IsType<Action>(Assert.Single(titres.Titres));
        Assert.Equal(("RENAPROV", emetteur.Id, (decimal?)null, 558_919L), (action.Nom, action.EmetteurId, action.Nominal, action.NombreTitres));
        Assert.Equal(action.Id, Assert.Single(titres.Cours).TitreId);
        Assert.Contains("RENAPROV", resultat.Message);
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public void La_synthese_du_bulletin_est_lue_en_tete_du_PDF()
    {
        // Bulletin n° 2658 : BVMAC-AS 1 115,35 (0,00 %) ; actions 1 018 000 FCFA, obligations 0, 5 transactions.
        Assert.Equal(new SyntheseLue(1115.35m, 0m, 5, 1_018_000m, 0m), AnalyseurBulletin.Analyser(Pages.Value).Valeur!.Synthese);
    }

    [FactSurBulletin(BulletinsDeTest.Bulletin2658)]
    public async Task La_seance_garde_le_numero_et_la_synthese_du_bulletin()
    {
        var (envoi, _, _, _) = Monter(out var seances);
        var bulletin = AnalyseurBulletin.Analyser(Pages.Value).Valeur!;
        var synthese = new SyntheseSeanceDto(1115.35m, 0m, 5, 1_018_000m, 0m);

        var resultat = await envoi.Send(new EnregistrerSeanceCommand(Seance, [NouvelleRenaprov],
            [new CoursSeanceDto(null, Renaprov, 21_500m, 27, null)], bulletin.Numero, synthese));

        Assert.True(resultat.Reussi, resultat.Message);
        var seance = Assert.Single(seances.Seances);
        Assert.Equal((Seance, 2658, 1115.35m, 0m, 5, 1_018_000m, 0m),
            (seance.DateSeance, seance.NumeroBulletin, seance.Indice, seance.VariationIndice, seance.NombreTransactions, seance.ValeurActions, seance.ValeurObligations));
    }

    [Fact]
    public async Task Un_cours_refuse_annule_aussi_la_creation_de_l_action()
    {
        var (envoi, base_, titres, emetteurs) = Monter(out var seances);

        var resultat = await envoi.Send(new EnregistrerSeanceCommand(Seance, [NouvelleRenaprov],
            [new CoursSeanceDto(null, Renaprov, 21_500m, 27, null), new CoursSeanceDto(Guid.NewGuid(), "CM0000010009", 53_000m, 0, null)], 2658, new SyntheseSeanceDto(1115.35m, 0m, 5, 1_018_000m, 0m)));

        Assert.False(resultat.Valeur?.Complet ?? false);
        Assert.True(base_.TransactionAnnulee);
        Assert.Empty(titres.Titres);
        Assert.Empty(emetteurs.Emetteurs);
        Assert.Empty(titres.Cours);
        Assert.Empty(seances.Seances);
    }
}
