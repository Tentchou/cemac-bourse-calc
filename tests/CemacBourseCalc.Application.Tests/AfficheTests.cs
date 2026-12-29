using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Application.Marche.Queries.ObtenirAffiche;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;
using CemacBourseCalc.Infrastructure.Marche;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Application.Tests;

/// <summary>L'affiche de l'accueil, sur l'ECMR 6,25 % 2022-2029 et SOCAPALM à la séance du 24/12/2026 (bulletin n° 2667).</summary>
public class AfficheTests
{
    private static readonly DateOnly Seance = new(2026, 12, 24);
    private static readonly TitreAfficheLu Ecmr = new(Guid.NewGuid(), "CM0000020305", "ECMR 6,25% NET 2022-2029", "État du Cameroun", "CM", "Obligation", 100m, Seance);
    private static readonly TitreAfficheLu Socapalm = new(Guid.NewGuid(), "CM0000010025", "SOCAPALM", "Société Camerounaise de Palmeraies", "CM", "Action", 48_500m, Seance);

    [Fact]
    public async Task Une_obligation_montre_le_prix_et_les_paiements_de_chaque_annee()
    {
        var titre = Assert.Single(await Calculer(Ecmr));
        var o = titre.Obligation!;

        Assert.Null(titre.Action);
        Assert.Equal((600_000m, 22_294.52m, 622_294.52m), (o.PrixPiedCoupon, o.CouponCouru, o.PrixPleinCoupon));
        Assert.Equal(6.2064m, o.RendementActuariel);
        Assert.Equal([(2027, 37_500m, 200_000m), (2028, 25_000m, 200_000m), (2029, 12_500m, 200_000m)],
            o.Paiements.Select(p => (p.Annee, p.Coupon, p.Capital)));
    }

    [Fact]
    public async Task Une_action_montre_son_dernier_dividende()
    {
        var a = Assert.Single(await Calculer(Socapalm)).Action!;
        Assert.Equal((2025, 2_325m, 4.7938m), (a.Exercice, a.DividendeBrut, a.RendementBrut));
    }

    [Fact]
    public async Task Un_titre_jamais_cote_ou_echu_quitte_l_affiche_et_les_autres_restent_dans_l_ordre()
    {
        var jamaisCote = Ecmr with { Id = Guid.NewGuid(), Cours = null, DateSeance = null };
        var echue = Ecmr with { Id = Guid.NewGuid(), DateSeance = new DateOnly(2029, 6, 1) };
        Assert.Equal([Socapalm.Id, Ecmr.Id], (await Calculer(jamaisCote, Socapalm, echue, Ecmr)).Select(t => t.Id));
    }

    [Fact]
    public async Task La_base_n_est_relue_qu_apres_le_delai()
    {
        var horloge = new Horloge();
        var lecture = new Lecture(Ecmr);
        var handler = new ObtenirAfficheQueryHandler(lecture, lecture, new MemoireAffiche(horloge, Options.Create(new OptionsAffiche { MemoireMinutes = 10 })));

        await handler.Handle(new ObtenirAfficheQuery(), default);
        await handler.Handle(new ObtenirAfficheQuery(), default);
        Assert.Equal(1, lecture.Lectures);

        horloge.Maintenant += TimeSpan.FromMinutes(10);
        await handler.Handle(new ObtenirAfficheQuery(), default);
        Assert.Equal(2, lecture.Lectures);
    }

    private static Task<IReadOnlyList<Marche.Dtos.AfficheTitreDto>> Calculer(params TitreAfficheLu[] titres)
    {
        var lecture = new Lecture(titres);
        return new ObtenirAfficheQueryHandler(lecture, lecture, new MemoireAffiche(TimeProvider.System, Options.Create(new OptionsAffiche())))
            .Handle(new ObtenirAfficheQuery(), default);
    }

    private sealed class Horloge : TimeProvider
    {
        public DateTimeOffset Maintenant { get; set; } = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Maintenant;
    }

    private sealed class Lecture(params TitreAfficheLu[] titres) : IAfficheLecture, ILectureCalculs
    {
        public int Lectures { get; private set; }

        public Task<IReadOnlyList<TitreAfficheLu>> TitresAsync(CancellationToken ct)
        {
            Lectures++;
            return Task.FromResult<IReadOnlyList<TitreAfficheLu>>(titres);
        }

        public Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct) =>
            Task.FromResult<CaracteristiquesObligation?>(new(Ecmr.Nom, 10_000m, 6.25m, Periodicite.Annuelle,
                new DateOnly(2022, 5, 27), null, new DateOnly(2029, 5, 27), ModeRemboursement.AmortissementConstant, 2, "EXACT_365"));

        public Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct) =>
            Task.FromResult<DernierDividendeLecture?>(new("SOCAPALM", 2025, 2_325m, null, 1));

        public Task<string?> ParametreAsync(string cle, CancellationToken ct) =>
            Task.FromResult(ClesParametres.ValeursInitiales.FirstOrDefault(p => p.Cle == cle)?.Valeur);

        public Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct) => throw new NotSupportedException();

        // Le 25/12 est férié : règlement T+3 le 30/12/2026.
        public Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly> { new(2026, 12, 25) });
    }
}
