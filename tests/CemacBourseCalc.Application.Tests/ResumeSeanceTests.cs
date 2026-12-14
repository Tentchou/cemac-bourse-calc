using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;

namespace CemacBourseCalc.Application.Tests;

/// <summary>Le résumé de la séance du 09/12/2026 (bulletin n° 2656), avec les vrais cours de la veille.</summary>
public class ResumeSeanceTests
{
    private static readonly DateOnly Le09 = new(2026, 12, 9);
    private static readonly SeancesVoisines Voisines = new(Le09, new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11));

    private static CoursDuJour Action(string nom, decimal avant, decimal apres, long volume) =>
        new(Guid.NewGuid(), nom, "Action", 10_000m, false, apres, avant, volume, null);

    private static readonly IReadOnlyList<CoursDuJour> Cours =
    [
        Action("LA REGIONALE", 37_499m, 33_750m, 1),
        Action("BGFI HC", 87_000m, 86_000m, 10),
        Action("SOCAPALM", 49_000m, 49_000m, 4),
        Action("SEMC", 53_000m, 53_000m, 0),
        new(Guid.NewGuid(), "EOG MT 6,75% NET 2024-2028-II", "Obligation", 10_000m, true, 97m, 97m, 1, 645m),
        new(Guid.NewGuid(), "BDEAC 6% NET 2022-2029", "Obligation", 10_000m, false, 100m, 100m, 0, 120m),
    ];

    [Fact]
    public void Les_baisses_sont_classees_de_la_plus_forte_a_la_plus_faible()
    {
        var r = ObtenirResumeSeanceQueryHandler.Resumer(Voisines, null, Cours);

        Assert.Equal((0, 2), (r.Hausses, r.Baisses));
        Assert.Equal(["LA REGIONALE", "BGFI HC"], r.Mouvements.Select(m => m.Nom));
        Assert.Equal([-10.00m, -1.15m], r.Mouvements.Select(m => m.Variation));
        Assert.False(r.Derniere);
        Assert.Equal(4, r.Stables.Count);
        Assert.Equal("SEMC", r.Stables[0].Nom); // les actions d'abord
    }

    [Fact]
    public void Sans_synthese_les_montants_sont_calcules_comme_au_bulletin()
    {
        var r = ObtenirResumeSeanceQueryHandler.Resumer(Voisines, null, Cours);

        // Bulletin n° 2656 : actions 1 089 750 FCFA ; obligation 97 % de 10 000 + 645 de coupon couru = 10 345 FCFA.
        Assert.Equal(1_089_750m, r.MontantActions);
        Assert.Equal(10_345m, r.MontantObligations);
        Assert.Equal(16, r.VolumeTotal);
        Assert.Equal(["BGFI HC", "SOCAPALM", "LA REGIONALE", "EOG MT 6,75% NET 2024-2028-II"], r.Echanges.Select(e => e.Nom));
        Assert.Null(r.Indice);
    }

    [Fact]
    public void La_synthese_du_bulletin_prime_et_donne_l_indice()
    {
        var synthese = new SyntheseSeanceLue(2656, 1115.35m, -0.69m, 10, 1_089_750m, 10_345m);
        var r = ObtenirResumeSeanceQueryHandler.Resumer(Voisines, synthese, Cours);

        Assert.Equal((2656, 1115.35m, -0.69m, 10), (r.NumeroBulletin!.Value, r.Indice!.Value, r.VariationIndice!.Value, r.NombreTransactions!.Value));
        Assert.Equal((1_089_750m, 10_345m), (r.MontantActions!.Value, r.MontantObligations!.Value));
    }

    [Fact]
    public void Une_obligation_amortissable_echangee_n_a_pas_de_montant_devine()
    {
        var amortissable = new CoursDuJour(Guid.NewGuid(), "ECMR 6,25% NET 2022-2029", "Obligation", 10_000m, false, 100m, 100m, 3, 186.99m);
        var r = ObtenirResumeSeanceQueryHandler.Resumer(Voisines, null, [amortissable]);

        Assert.Null(Assert.Single(r.Echanges).Montant);
        Assert.Null(r.MontantObligations);
        Assert.Equal(0m, r.MontantActions);
    }

    [Fact]
    public void Une_seance_calme_n_a_aucun_mouvement()
    {
        var calme = new SeancesVoisines(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 10), null, new DateOnly(2026, 12, 11));
        var r = ObtenirResumeSeanceQueryHandler.Resumer(calme, null, [Action("SAFACAM", 38_000m, 38_000m, 20)]);

        Assert.Empty(r.Mouvements);
        Assert.True(r.Derniere);
        Assert.Null(r.Suivante);
        Assert.Equal(760_000m, r.MontantActions);
    }
}
