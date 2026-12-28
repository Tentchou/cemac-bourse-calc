using CemacBourseCalc.Application.Annonces.Commands.CreerAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.MasquerAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.ModifierAnnonce;
using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Annonces.Queries.ListerAnnonces;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;
using CemacBourseCalc.Infrastructure.Annonces;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace CemacBourseCalc.Application.Tests;

public class AnnoncesTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    private static readonly DateOnly Jour = new(2026, 12, 28);

    private static CreerAnnonceCommand Saisie(string titre = "SEMC : avis aux actionnaires", bool publier = true, bool aLaUne = false,
        byte[]? image = null, bool droit = false, string? lien = null, string? titreEn = null) =>
        new(CategorieAnnonce.Societe, titre, "La BVMAC a publié un avis sur le titre SEMC.", titreEn, null, "BVMAC", lien, aLaUne, publier, image, droit);

    private sealed class Horloge : TimeProvider
    {
        public DateTimeOffset Maintenant { get; set; } = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Maintenant;
    }

    /// <summary>Écriture et lecture sur la même liste, comme la vraie base.</summary>
    private sealed class FaussesAnnonces(FausseBase base_) : IAnnoncesEcriture, IAnnoncesLecture
    {
        public List<Annonce> Annonces { get; } = [];
        public List<AnnonceMasquee> Masquees { get; } = [];
        public Dictionary<string, string> Reglages { get; } = [];
        public List<PremiereCotationLue> Nouveaux { get; } = [];
        public int Lectures { get; private set; }

        public Task<Annonce?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Annonces.SingleOrDefault(a => a.Id == id));
        public void Ajouter(Annonce annonce) => base_.Plus_tard(() => Annonces.Add(annonce), () => Annonces.Remove(annonce));
        public void Supprimer(Annonce annonce) => base_.Plus_tard(() => Annonces.Remove(annonce), () => Annonces.Add(annonce));
        public Task<AnnonceMasquee?> TrouverMasqueeAsync(string cle, CancellationToken ct) => Task.FromResult(Masquees.SingleOrDefault(m => m.Cle == cle));
        public void Masquer(AnnonceMasquee m) => base_.Plus_tard(() => Masquees.Add(m), () => Masquees.Remove(m));
        public void Afficher(AnnonceMasquee m) => base_.Plus_tard(() => Masquees.Remove(m), () => Masquees.Add(m));

        public Task<IReadOnlyList<AnnonceAdminDto>> PublieesAsync(int maximum, CancellationToken ct)
        {
            Lectures++;
            return Task.FromResult<IReadOnlyList<AnnonceAdminDto>>(Annonces.Where(a => a.Statut == StatutAnnonce.Publiee).Select(Dto).ToList());
        }
        public Task<IReadOnlyList<AnnonceAdminDto>> ToutesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnnonceAdminDto>>(Annonces.Select(Dto).ToList());
        public Task<IReadOnlySet<string>> ClesMasqueesAsync(CancellationToken ct) => Task.FromResult<IReadOnlySet<string>>(Masquees.Select(m => m.Cle).ToHashSet());
        public Task<IReadOnlyList<PremiereCotationLue>> NouveauxTitresAsync(DateOnly depuis, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PremiereCotationLue>>(Nouveaux.Where(t => t.DateSeance >= depuis).ToList());
        public Task<IReadOnlyDictionary<string, string>> ReglagesAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(Reglages);
        public Task<ImageAnnonceDto?> ImageAsync(Guid imageId, bool publieesSeulement, CancellationToken ct) => Task.FromResult<ImageAnnonceDto?>(null);

        private static AnnonceAdminDto Dto(Annonce a) => new(a.Id, a.Categorie.ToString(), a.Titre, a.Texte, a.TitreEn, a.TexteEn, a.Source,
            a.LienSource, a.ALaUne, a.Statut == StatutAnnonce.Publiee, a.PublieeLe, a.ModifieeLe, a.Image?.Id);
    }

    /// <summary>Quatre séances ; une obligation qui paie le 30/12.</summary>
    private sealed class Marche : IResumeSeanceLecture, ILectureCalendrier, ILectureCalculs
    {
        private static readonly DateOnly[] Seances = [new(2026, 12, 21), new(2026, 12, 22), new(2026, 12, 23), new(2026, 12, 24)];

        public Task<SeancesVoisines?> VoisinesAsync(DateOnly? date, CancellationToken ct)
        {
            var i = Array.IndexOf(Seances, date ?? Seances[^1]);
            return Task.FromResult<SeancesVoisines?>(new(Seances[i], i > 0 ? Seances[i - 1] : null, null, Seances[^1]));
        }
        public Task<SyntheseSeanceLue?> SyntheseAsync(DateOnly seance, CancellationToken ct) => Task.FromResult<SyntheseSeanceLue?>(new(2667, 1000m, 0m, 3, 994_500m, 0m));
        public Task<IReadOnlyList<CoursDuJour>> CoursAsync(DateOnly seance, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CoursDuJour>>([new(Guid.NewGuid(), "SAFACAM", "Action", null, false, 38_000m, 38_000m, 5, null)]);
        public Task<IReadOnlyList<ObligationCalendrierLecture>> ObligationsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ObligationCalendrierLecture>>([new(Guid.NewGuid(), "CM", new CaracteristiquesObligation(
                "BDEAC 6% NET", 10_000m, 6m, Periodicite.Annuelle, new DateOnly(2024, 12, 30), null, new DateOnly(2028, 12, 30), ModeRemboursement.InFine, 0, "EXACT_365"))]);

        public Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct) => throw new NotSupportedException();
        public Task<string?> ParametreAsync(string cle, CancellationToken ct) =>
            Task.FromResult(ClesParametres.ValeursInitiales.FirstOrDefault(p => p.Cle == cle)?.Valeur);
        public Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly>());
    }

    private static (ISender Mediator, FaussesAnnonces Annonces, FausseBase Base, Horloge Horloge) Creer(bool connecte = true)
    {
        FaussesAnnonces? annonces = null;
        var horloge = new Horloge();
        var (services, base_) = Montage.Creer(connecte ? Guid.NewGuid() : null, (s, b) =>
        {
            annonces = new FaussesAnnonces(b);
            s.AddSingleton<TimeProvider>(horloge);
            s.AddSingleton<IAnnoncesEcriture>(annonces);
            s.AddSingleton<IAnnoncesLecture>(annonces);
            s.AddSingleton<IMemoireAnnonces, MemoireAnnonces>();
            var marche = new Marche();
            s.AddSingleton<IResumeSeanceLecture>(marche);
            s.AddSingleton<ILectureCalendrier>(marche);
            s.AddSingleton<ILectureCalculs>(marche);
        });
        return (services.CreateScope().ServiceProvider.GetRequiredService<ISender>(), annonces!, base_, horloge);
    }

    [Fact]
    public async Task Les_annonces_automatiques_viennent_des_seances_du_calendrier_et_de_la_cote()
    {
        var (mediator, annonces, _, _) = Creer();
        annonces.Nouveaux.Add(new(Guid.NewGuid(), "RENAPROV", "Action", "RENAPROV FINANCE S.A", new DateOnly(2026, 12, 1), 2650));

        var r = await mediator.Send(new ListerAnnoncesQuery());

        Assert.Equal(["paiement:2026-12-30", "seance:2026-12-24", "seance:2026-12-23", "seance:2026-12-22"], r.Annonces.Take(4).Select(a => a.Cle));
        Assert.StartsWith("titre:", r.Annonces[4].Cle);
        Assert.Equal(Jour, r.Annonces[0].Date);
        Assert.False(r.Annonces[0].Paiements!.AvecCapital);
        Assert.Equal(994_500m, r.Annonces[1].Seance!.Montant);
        Assert.False(r.ImageSeance); // éteinte par défaut
    }

    [Fact]
    public async Task Un_type_eteint_et_une_annonce_cachee_ne_sont_pas_sur_le_site()
    {
        var (mediator, annonces, _, _) = Creer();
        annonces.Reglages[ReglagesAnnoncesParametres.Paiements] = "0";
        Assert.True((await mediator.Send(new MasquerAnnonceCommand("seance:2026-12-24"))).Reussi);

        var r = await mediator.Send(new ListerAnnoncesQuery());

        Assert.Equal(["seance:2026-12-23", "seance:2026-12-22"], r.Annonces.Select(a => a.Cle));
    }

    [Fact]
    public async Task Une_annonce_ecrite_est_publiee_journalisee_et_visible_tout_de_suite()
    {
        var (mediator, annonces, base_, _) = Creer();
        await mediator.Send(new ListerAnnoncesQuery()); // la page est en mémoire

        var r = await mediator.Send(Saisie(lien: "https://www.bvm-ac.org/avis", image: Jpeg, droit: true));

        Assert.True(r.Reussi, r.Message);
        Assert.Equal("annonce", Assert.Single(base_.Journal).Entite);
        var page = await mediator.Send(new ListerAnnoncesQuery());
        var vue = Assert.Single(page.Annonces, a => a.Redigee is not null).Redigee!;
        Assert.Equal("SEMC : avis aux actionnaires", vue.Titre);
        Assert.Equal(annonces.Annonces[0].Image!.Id, vue.ImageId);
    }

    [Fact]
    public async Task Un_brouillon_n_est_pas_sur_le_site()
    {
        var (mediator, annonces, _, _) = Creer();
        await mediator.Send(Saisie(publier: false));

        Assert.Single(annonces.Annonces);
        Assert.DoesNotContain((await mediator.Send(new ListerAnnoncesQuery())).Annonces, a => a.Redigee is not null);
    }

    [Fact]
    public async Task Seule_la_derniere_annonce_a_la_une_est_en_tete()
    {
        var (mediator, _, _, horloge) = Creer();
        await mediator.Send(Saisie("Ancienne", aLaUne: true));
        horloge.Maintenant = horloge.Maintenant.AddHours(1);
        await mediator.Send(Saisie("Nouvelle", aLaUne: true));
        horloge.Maintenant = horloge.Maintenant.AddHours(1);
        await mediator.Send(Saisie("Ordinaire"));

        var r = await mediator.Send(new ListerAnnoncesQuery());

        Assert.Equal("Nouvelle", r.Annonces[0].Redigee!.Titre);
        Assert.Single(r.Annonces, a => a.Redigee is { ALaUne: true });
    }

    [Fact]
    public async Task Modifier_garde_la_date_de_publication_et_l_image_sauf_demande()
    {
        var (mediator, annonces, _, horloge) = Creer();
        var id = (await mediator.Send(Saisie(image: Jpeg, droit: true))).Valeur;
        var publiee = annonces.Annonces[0].PublieeLe;
        horloge.Maintenant = horloge.Maintenant.AddDays(2);

        ModifierAnnonceCommand Modif(bool retirer) =>
            new(id, CategorieAnnonce.Institution, "Corrigé", "Texte corrigé.", null, null, "BEAC", null, false, true, null, false, retirer);

        Assert.True((await mediator.Send(Modif(false))).Reussi);
        Assert.Equal(publiee, annonces.Annonces[0].PublieeLe);
        Assert.NotNull(annonces.Annonces[0].Image);

        Assert.True((await mediator.Send(Modif(true))).Reussi);
        Assert.Null(annonces.Annonces[0].Image);
    }

    [Fact]
    public async Task La_page_reste_en_memoire_dix_minutes_puis_est_relue()
    {
        var (mediator, annonces, _, horloge) = Creer();
        await mediator.Send(new ListerAnnoncesQuery());
        await mediator.Send(new ListerAnnoncesQuery());
        Assert.Equal(1, annonces.Lectures);

        horloge.Maintenant += MemoireAnnonces.Duree;
        await mediator.Send(new ListerAnnoncesQuery());
        Assert.Equal(2, annonces.Lectures);
    }

    [Fact]
    public void Un_calcul_commence_avant_un_changement_n_est_pas_garde()
    {
        var memoire = new MemoireAnnonces(new Horloge());
        var version = memoire.Version;
        memoire.Vider();
        memoire.Garder(Jour, new AnnoncesDto(false, []), version);
        Assert.Null(memoire.Lire(Jour));
    }

    public static TheoryData<string, string> SaisiesRefusees() => new()
    {
        { "titre", "Écrivez le titre." },
        { "droit", "Confirmez que vous pouvez utiliser cette image." },
        { "svg", "L'image doit être un JPG, un PNG ou un WebP." },
        { "lourde", "L'image dépasse 1 Mo." },
        { "lien", "Le lien de la source doit être une adresse complète (https://…)." },
        { "anglais", "En anglais, écrivez le titre et le texte, ou aucun des deux." },
    };

    [Theory]
    [MemberData(nameof(SaisiesRefusees))]
    public async Task Une_mauvaise_saisie_est_refusee_avec_un_message(string cas, string message)
    {
        var (mediator, annonces, _, _) = Creer();
        var saisie = cas switch
        {
            "titre" => Saisie(titre: " "),
            "droit" => Saisie(image: Jpeg),
            "svg" => Saisie(image: "<svg onload='x()'/>"u8.ToArray(), droit: true),
            "lourde" => Saisie(image: [.. Jpeg, .. new byte[ImageAnnonce.TailleMaximum]], droit: true),
            "lien" => Saisie(lien: "javascript:alert(1)"),
            _ => Saisie(titreEn: "SEMC notice"),
        };

        var erreur = await Assert.ThrowsAsync<ValidationException>(() => mediator.Send(saisie));

        Assert.Contains(erreur.Errors, e => e.ErrorMessage == message);
        Assert.Empty(annonces.Annonces);
    }

    [Fact]
    public async Task Hors_session_rien_n_est_ecrit()
    {
        var (mediator, annonces, _, _) = Creer(connecte: false);
        Assert.False((await mediator.Send(Saisie())).Reussi);
        Assert.False((await mediator.Send(new MasquerAnnonceCommand("seance:2026-12-24"))).Reussi);
        Assert.Empty(annonces.Annonces);
        Assert.Empty(annonces.Masquees);
    }
}
