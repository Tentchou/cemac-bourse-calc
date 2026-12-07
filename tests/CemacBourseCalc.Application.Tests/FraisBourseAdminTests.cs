using CemacBourseCalc.Application.Place.Commands.ModifierFraisBourse;
using CemacBourseCalc.Application.Place.Dtos;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Application.Place.Queries.LireFraisBourseAdmin;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Tests;

public class FraisBourseAdminTests
{
    private static readonly Guid Admin = Guid.NewGuid();
    private static readonly ModifierFraisBourseCommand Proposes = new(0.30m, 0.50m, 19.25m, 0.30m, 10m, 0m);

    private sealed class FauxParametres(FausseBase base_, params Parametre[] depart) : IParametresEcriture, IFraisBourseLecture
    {
        public Task<IReadOnlyList<TauxFraisAdminDto>> LireAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TauxFraisAdminDto>>(Tous.Where(p => cles.Contains(p.Cle))
                .Select(p => new TauxFraisAdminDto(p.Cle, p.Libelle, decimal.Parse(p.Valeur, System.Globalization.CultureInfo.InvariantCulture), p.ModifieLe, null)).ToList());

        public List<Parametre> Tous { get; } = [.. depart];

        public Task<IReadOnlyList<Parametre>> ListerAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Parametre>>(Tous.Where(p => cles.Contains(p.Cle)).ToList());

        public void Ajouter(Parametre parametre) => base_.Plus_tard(() => Tous.Add(parametre), () => Tous.Remove(parametre));
    }

    private static Parametre[] Initiaux() =>
        ClesParametres.ValeursInitiales.Select(p => new Parametre(p.Cle, p.Valeur, p.Libelle)).ToArray();

    private static ModifierFraisBourseCommandHandler Handler(FausseBase b, FauxParametres p) =>
        new(p, new FauxAdministrateurCourant(Admin), new FauxJournal(b), b, TimeProvider.System);

    [Fact]
    public async Task Seuls_les_taux_changes_sont_modifies_et_notes_une_fois_au_journal()
    {
        var b = new FausseBase();
        var p = new FauxParametres(b, Initiaux());

        var r = await Handler(b, p).Handle(Proposes with { CommissionBrVente = 0.05m }, default);

        Assert.True(r.Reussi, r.Message);
        Assert.Equal(1, r.Valeur);
        var br = p.Tous.Single(x => x.Cle == ClesParametres.TauxCommissionBrVente);
        Assert.Equal("0.05", br.Valeur);
        Assert.Equal(Admin, br.ModifieParId);
        Assert.Null(p.Tous.Single(x => x.Cle == ClesParametres.TauxCommissionSdb).ModifieParId);
        Assert.Single(b.Journal);
    }

    [Fact]
    public async Task Rien_ne_change_si_les_taux_sont_identiques()
    {
        var b = new FausseBase();
        var r = await Handler(b, new FauxParametres(b, Initiaux())).Handle(Proposes, default);
        Assert.Equal(0, r.Valeur);
        Assert.Empty(b.Journal);
    }

    [Fact]
    public async Task Un_taux_absent_de_la_base_est_cree()
    {
        var b = new FausseBase();
        var p = new FauxParametres(b);

        var lus = await new LireFraisBourseAdminQueryHandler(p).Handle(new LireFraisBourseAdminQuery(), default);
        Assert.Equal(6, lus.Count);
        Assert.All(lus, l => Assert.Null(l.Valeur));

        var r = await Handler(b, p).Handle(Proposes, default);
        Assert.Equal(6, r.Valeur);
        Assert.Equal("19.25", p.Tous.Single(x => x.Cle == ClesParametres.TauxTvaCommissionSdb).Valeur);
    }

    [Fact]
    public void La_commission_SDB_ne_depasse_pas_son_plafond_et_les_bornes_sont_controlees()
    {
        var v = new ModifierFraisBourseCommandValidator();
        Assert.True(v.Validate(Proposes).IsValid);
        Assert.False(v.Validate(Proposes with { CommissionSdb = 0.6m }).IsValid);
        Assert.False(v.Validate(Proposes with { TvaSurSdb = -1m }).IsValid);
        Assert.False(v.Validate(Proposes with { PartCosumaf = 120m }).IsValid);
        Assert.False(v.Validate(Proposes with { CommissionBvmac = 0.123456m }).IsValid);
    }
}
