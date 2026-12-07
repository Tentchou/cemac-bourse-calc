using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Calculs;

/// <summary>Sens d'une opération de bourse : certains frais ne s'appliquent qu'à la vente.</summary>
public enum SensOperation { Achat, Vente }

/// <summary>
/// Les taux des frais d'une opération, en pourcentage. <see cref="PartCosumaf"/> est la part de la commission
/// BVMAC reversée à la COSUMAF : elle est comprise dans la commission BVMAC, jamais ajoutée en plus.
/// </summary>
public sealed record TauxFraisBourse(
    decimal CommissionSdb,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal PartCosumaf,
    decimal CommissionBrVente);

/// <summary>Les frais d'une opération, au franc. <see cref="DontCosumaf"/> est déjà compté dans la commission BVMAC.</summary>
public sealed record FraisOperation(
    decimal MontantBrut,
    decimal CommissionSdb,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal DontCosumaf,
    decimal CommissionBr,
    decimal Total);

/// <summary>
/// Les frais de bourse d'un achat ou d'une vente, calculés sur le montant brut (pied de coupon, coupon couru exclu) :
///
///   commission SDB    = montant brut × taux SDB
///   TVA               = commission SDB × taux de TVA       (la TVA ne porte que sur la commission SDB)
///   commission BVMAC  = montant brut × taux BVMAC           (dont rétrocession COSUMAF = commission BVMAC × part COSUMAF)
///   commission BR     = montant brut × taux BR              (à la vente seulement)
///
/// Chaque frais est arrondi au franc, au plus proche.
/// </summary>
public static class FraisBourse
{
    public static FraisOperation Calculer(decimal montantBrut, TauxFraisBourse taux, SensOperation sens)
    {
        if (montantBrut < 0m) throw new DomainException("Le montant brut ne peut pas être négatif.");
        if (taux.CommissionSdb < 0m || taux.TvaSurSdb < 0m || taux.CommissionBvmac < 0m || taux.PartCosumaf < 0m || taux.CommissionBrVente < 0m)
            throw new DomainException("Un taux de frais ne peut pas être négatif.");
        if (taux.PartCosumaf > 100m) throw new DomainException("La part COSUMAF ne peut pas dépasser 100 % de la commission BVMAC.");

        var sdb = AuFranc(montantBrut * taux.CommissionSdb / 100m);
        var tva = AuFranc(sdb * taux.TvaSurSdb / 100m);
        var bvmac = AuFranc(montantBrut * taux.CommissionBvmac / 100m);
        var cosumaf = AuFranc(bvmac * taux.PartCosumaf / 100m);
        var br = sens == SensOperation.Vente ? AuFranc(montantBrut * taux.CommissionBrVente / 100m) : 0m;

        return new FraisOperation(montantBrut, sdb, tva, bvmac, cosumaf, br, sdb + tva + bvmac + br);
    }

    public static decimal AuFranc(decimal valeur) => Math.Round(valeur, 0, MidpointRounding.AwayFromZero);
}
