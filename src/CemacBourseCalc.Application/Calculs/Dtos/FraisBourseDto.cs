namespace CemacBourseCalc.Application.Calculs.Dtos;

/// <summary>
/// Les taux de frais proposés par défaut, en %. SDB, TVA et BR se changent dans la simulation ;
/// BVMAC et la part COSUMAF (comprise dans la commission BVMAC) sont fixes.
/// </summary>
public sealed record FraisBourseDto(
    decimal CommissionSdb,
    decimal CommissionSdbMaximum,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal PartCosumaf,
    decimal CommissionBrVente);
