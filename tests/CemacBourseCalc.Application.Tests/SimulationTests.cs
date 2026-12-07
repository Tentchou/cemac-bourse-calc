using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirFraisBourse;
using CemacBourseCalc.Application.Calculs.Queries.SimulerAchatRevente;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Tests;

public class SimulationTests
{
    private static readonly Guid Id = Guid.NewGuid();

    private static SimulerAchatReventeQuery Demande(decimal? tauxSdb = null, DateOnly? vente = null) =>
        new(Id, 10, new DateOnly(2026, 1, 12), 98.50m, vente, vente is null ? null : 100m, tauxSdb, null, null);

    [Fact]
    public async Task Les_taux_parametres_s_appliquent_et_sont_rendus()
    {
        var r = await new SimulerAchatReventeQueryHandler(new Lecture()).Handle(Demande(vente: new DateOnly(2027, 1, 12)), default);

        Assert.True(r.Reussi, r.Message);
        Assert.Equal(new FraisBourseDto(0.30m, 0.50m, 19.25m, 0.30m, 10m, 0m), r.Valeur!.Taux);
        // T+3 : négociation lundi 12/01/2026 → règlement jeudi 15/01/2026.
        Assert.Equal(new DateOnly(2026, 1, 15), r.Valeur.Achat.DateReglement);
        Assert.Equal(new DateOnly(2026, 1, 12), r.Valeur.Achat.DateNegociation);
        Assert.Equal(649m, r.Valeur.Achat.Frais.Total);
        Assert.NotNull(r.Valeur.Vente);
    }

    [Fact]
    public async Task Une_commission_SDB_au_dessus_du_plafond_est_refusee()
    {
        var r = await new SimulerAchatReventeQueryHandler(new Lecture()).Handle(Demande(tauxSdb: 0.6m), default);
        Assert.False(r.Reussi);
        Assert.Contains("0,50", r.Message);
    }

    [Fact]
    public async Task Sans_taux_parametres_la_simulation_est_indisponible()
    {
        var lecture = new Lecture { SansFrais = true };
        Assert.False((await new SimulerAchatReventeQueryHandler(lecture).Handle(Demande(), default)).Reussi);
        Assert.False((await new ObtenirFraisBourseQueryHandler(lecture).Handle(new ObtenirFraisBourseQuery(), default)).Reussi);
    }

    private sealed class Lecture : ILectureCalculs
    {
        public bool SansFrais { get; init; }

        public Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct) =>
            Task.FromResult<CaracteristiquesObligation?>(new(
                "Exemple in fine 6,50 % 2025-2030", 10_000m, 6.5m, Periodicite.Annuelle,
                new DateOnly(2025, 6, 30), null, new DateOnly(2030, 6, 30), ModeRemboursement.InFine, 0, "EXACT_365"));

        public Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct) => throw new NotSupportedException();

        public Task<string?> ParametreAsync(string cle, CancellationToken ct) =>
            Task.FromResult(ClesParametres.ValeursInitiales.FirstOrDefault(p => p.Cle == cle)?.Valeur);

        public Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(SansFrais
                ? new Dictionary<string, string>()
                : ClesParametres.ValeursInitiales.Where(p => cles.Contains(p.Cle)).ToDictionary(p => p.Cle, p => p.Valeur));

        public Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<DateOnly>>(new HashSet<DateOnly>());
    }
}
