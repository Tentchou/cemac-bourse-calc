using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Tests;

public class CalendrierPaiementsTests
{
    private static readonly Guid InFine = Guid.NewGuid();
    private static readonly Guid Amortie = Guid.NewGuid();

    // In fine annuelle 6,50 % (10 000 FCFA) : coupon de 650 chaque 30/06, capital à l'échéance 30/06/2028.
    // Amortissement constant semestriel 7 % sur 2 ans : 2 500 FCFA de capital à chaque échéance.
    private static readonly ObligationCalendrierLecture[] Obligations =
    [
        new(InFine, "CM", new CaracteristiquesObligation("B in fine 6,50 % 2025-2028", 10_000m, 6.5m, Periodicite.Annuelle,
            new DateOnly(2025, 6, 30), null, new DateOnly(2028, 6, 30), ModeRemboursement.InFine, 0, "EXACT_365")),
        new(Amortie, "GA", new CaracteristiquesObligation("A amortie 7 % 2026-2028", 10_000m, 7m, Periodicite.Semestrielle,
            new DateOnly(2026, 1, 15), null, new DateOnly(2028, 1, 15), ModeRemboursement.AmortissementConstant, 0, "EXACT_365")),
    ];

    private static Task<Result<CalendrierPaiementsDto>> Calendrier(DateOnly du, DateOnly au, Lecture? lecture = null) =>
        new ObtenirCalendrierPaiementsQueryHandler(new Lecture.Calendrier(Obligations), lecture ?? new Lecture())
            .Handle(new ObtenirCalendrierPaiementsQuery(du, au), default);

    [Fact]
    public async Task Seuls_les_paiements_de_la_periode_sont_rendus_tries_par_date()
    {
        var r = await Calendrier(new DateOnly(2026, 6, 1), new DateOnly(2027, 1, 31));

        Assert.True(r.Reussi, r.Message);
        Assert.Equal(
            new[] { (InFine, new DateOnly(2026, 6, 30)), (Amortie, new DateOnly(2026, 7, 15)), (Amortie, new DateOnly(2027, 1, 15)) },
            r.Valeur!.Paiements.Select(p => (p.TitreId, p.DatePaiement)));
    }

    [Fact]
    public async Task Les_montants_sont_pour_un_titre_et_le_total_additionne_coupon_et_capital()
    {
        var r = await Calendrier(new DateOnly(2026, 6, 30), new DateOnly(2026, 7, 31));

        var inFine = Assert.Single(r.Valeur!.Paiements, p => p.TitreId == InFine);
        Assert.Equal(650m, inFine.CouponParTitre);
        Assert.Equal(0m, inFine.CapitalParTitre);
        Assert.Equal(650m, inFine.TotalParTitre);
        Assert.Equal("CM", inFine.Pays);

        var amortie = Assert.Single(r.Valeur.Paiements, p => p.TitreId == Amortie);
        Assert.Equal(2_500m, amortie.CapitalParTitre);
        Assert.Equal(amortie.CouponParTitre + 2_500m, amortie.TotalParTitre);
        Assert.False(amortie.DernierPaiement);
    }

    [Fact]
    public async Task Le_paiement_qui_rembourse_tout_le_capital_est_marque_dernier()
    {
        var r = await Calendrier(new DateOnly(2028, 1, 1), new DateOnly(2028, 12, 31));

        Assert.All(r.Valeur!.Paiements, p => Assert.True(p.DernierPaiement));
        Assert.Equal(10_000m, r.Valeur.Paiements.Single(p => p.TitreId == InFine).CapitalParTitre);
    }

    [Fact]
    public async Task Chaque_paiement_donne_le_capital_restant_juste_avant()
    {
        var r = await Calendrier(new DateOnly(2026, 6, 1), new DateOnly(2027, 1, 31));

        Assert.Equal(
            new[] { 10_000m, 7_500m },
            r.Valeur!.Paiements.Where(p => p.TitreId == Amortie).Select(p => p.NominalDebutParTitre));
        Assert.Equal(10_000m, r.Valeur.Paiements.Single(p => p.TitreId == InFine).NominalDebutParTitre);
    }

    [Fact]
    public async Task Sans_regle_de_report_prise_en_charge_le_calendrier_est_indisponible()
    {
        var r = await Calendrier(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), new Lecture { SansReport = true });
        Assert.False(r.Reussi);
    }

    [Theory]
    [InlineData("2026-12-31", "2026-01-01")] // fin avant le début
    [InlineData("2026-01-01", "2028-01-10")] // plus de deux ans
    public void Une_periode_invalide_est_refusee(string du, string au)
    {
        var v = new ObtenirCalendrierPaiementsQueryValidator().Validate(new ObtenirCalendrierPaiementsQuery(DateOnly.Parse(du), DateOnly.Parse(au)));
        Assert.False(v.IsValid);
    }

    private sealed class Lecture : ILectureCalculs
    {
        public bool SansReport { get; init; }

        public sealed class Calendrier(IReadOnlyList<ObligationCalendrierLecture> obligations) : ILectureCalendrier
        {
            public Task<IReadOnlyList<ObligationCalendrierLecture>> ObligationsAsync(CancellationToken ct) => Task.FromResult(obligations);
        }

        public Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();

        public Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();

        public Task<string?> ParametreAsync(string cle, CancellationToken ct) =>
            Task.FromResult(SansReport && cle == ClesParametres.RegleReport
                ? "AUCUN"
                : ClesParametres.ValeursInitiales.FirstOrDefault(p => p.Cle == cle)?.Valeur);

        public Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly>());
    }
}
