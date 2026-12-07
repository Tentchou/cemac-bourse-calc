using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using static CemacBourseCalc.Domain.Tests.Calculs.Exemples;

namespace CemacBourseCalc.Domain.Tests.Calculs;

public class SimulationTests
{
    // SDB 0,30 %, TVA 19,25 % de la SDB, BVMAC 0,30 % (dont COSUMAF 10 %), BR 0,10 % à la vente.
    private static readonly TauxFraisBourse Taux = new(0.30m, 19.25m, 0.30m, 10m, 0.10m);
    private static readonly HashSet<DateOnly> AucunJourFerie = [];

    [Fact]
    public void Frais_d_un_achat_et_d_une_vente_au_franc()
    {
        // 1 000 000 : SDB 3 000, TVA 577,50 → 578, BVMAC 3 000 dont COSUMAF 300, BR 1 000 à la vente seulement.
        var achat = FraisBourse.Calculer(1_000_000m, Taux, SensOperation.Achat);
        Assert.Equal((3_000m, 578m, 3_000m, 300m, 0m, 6_578m), (achat.CommissionSdb, achat.TvaSurSdb, achat.CommissionBvmac, achat.DontCosumaf, achat.CommissionBr, achat.Total));

        var vente = FraisBourse.Calculer(1_000_000m, Taux, SensOperation.Vente);
        Assert.Equal(1_000m, vente.CommissionBr);
        Assert.Equal(7_578m, vente.Total);
    }

    [Fact]
    public void Un_taux_negatif_est_refuse()
    {
        Assert.Throws<DomainException>(() => FraisBourse.Calculer(1_000m, Taux with { CommissionSdb = -0.1m }, SensOperation.Achat));
    }

    [Fact]
    public void Achat_puis_revente_un_an_apres()
    {
        // Achat de 10 titres réglé le 15/01/2026 à 98,50 % : brut 98 500, coupon couru 3 543,84,
        //   frais : SDB 295,50 → 296, TVA 56,98 → 57, BVMAC 295,50 → 296 → 649. Payé : 102 692,84.
        // Coupon du 30/06/2026 perçu : 6 500.
        // Revente réglée le 15/01/2027 à 100 % : brut 100 000, coupon couru 3 543,84,
        //   frais : SDB 300, TVA 57,75 → 58, BVMAC 300, BR 100 → 758. Reçu : 102 785,84.
        // Gain : 6 500 + 102 785,84 − 102 692,84 = 6 593. Rendement : 6 593 / 102 692,84 sur 365 jours = 6,42 %.
        var r = SimulationAchatRevente.Calculer(InFineExact365(), 10, D(2026, 1, 15), 98.50m, (D(2027, 1, 15), 100m), Taux, AucunJourFerie);

        Assert.Equal(98_500m, r.Achat.MontantBrut);
        Assert.Equal(3_543.84m, r.Achat.CouponCouru);
        Assert.Equal(649m, r.Achat.Frais.Total);
        Assert.Equal(102_692.84m, r.Achat.Total);
        Assert.Equal(0m, r.Achat.Frais.CommissionBr);

        var coupon = Assert.Single(r.Flux);
        Assert.Equal(D(2026, 6, 30), coupon.DateTheorique);
        Assert.Equal(6_500m, coupon.Total);

        Assert.NotNull(r.Vente);
        Assert.Equal(758m, r.Vente.Frais.Total);
        Assert.Equal(102_785.84m, r.Vente.Total);

        Assert.Equal(109_285.84m, r.Encaisse);
        Assert.Equal(6_593m, r.Gain);
        Assert.Equal(365, r.JoursDetention);
        Assert.Equal(6.42m, r.RendementNetAnnuel);
    }

    [Fact]
    public void Garde_jusqu_a_l_echeance_sans_frais_de_vente()
    {
        // Coupons 2026 à 2030 (5 × 6 500) et remboursement de 100 000 à l'échéance.
        var r = SimulationAchatRevente.Calculer(InFineExact365(), 10, D(2026, 1, 15), 98.50m, null, Taux, AucunJourFerie);

        Assert.Null(r.Vente);
        Assert.Equal(5, r.Flux.Count);
        Assert.Equal(132_500m, r.Encaisse);
        Assert.Equal(132_500m - 102_692.84m, r.Gain);
    }

    [Fact]
    public void Un_coupon_qui_tombe_le_jour_du_reglement_de_la_revente_reste_au_vendeur()
    {
        var r = SimulationAchatRevente.Calculer(InFineExact365(), 1, D(2026, 1, 15), 100m, (D(2026, 6, 30), 100m), Taux, AucunJourFerie);
        Assert.Equal(D(2026, 6, 30), Assert.Single(r.Flux).DateTheorique);
    }

    [Fact]
    public void Une_revente_avant_l_achat_ou_apres_l_echeance_est_refusee()
    {
        Assert.Throws<DomainException>(() =>
            SimulationAchatRevente.Calculer(InFineExact365(), 1, D(2026, 1, 15), 100m, (D(2026, 1, 15), 100m), Taux, AucunJourFerie));
        Assert.Throws<DomainException>(() =>
            SimulationAchatRevente.Calculer(InFineExact365(), 1, D(2026, 1, 15), 100m, (D(2030, 6, 30), 100m), Taux, AucunJourFerie));
    }
}
