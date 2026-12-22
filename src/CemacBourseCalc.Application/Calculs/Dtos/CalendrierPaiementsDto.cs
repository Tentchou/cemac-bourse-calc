namespace CemacBourseCalc.Application.Calculs.Dtos;

/// <summary>
/// Un paiement d'obligation, pour un titre (FCFA). NominalDebutParTitre : le capital restant juste avant ce paiement
/// (sert à valoriser un titre au cours, exprimé en % de ce capital). DernierPaiement : le capital est alors entièrement remboursé.
/// </summary>
public sealed record PaiementCalendrierDto(
    Guid TitreId,
    string Titre,
    string Pays,
    DateOnly DatePaiement,
    decimal NominalDebutParTitre,
    decimal CouponParTitre,
    decimal CapitalParTitre,
    decimal TotalParTitre,
    bool DernierPaiement);

/// <summary>Les paiements de toutes les obligations cotées entre deux dates incluses, par date puis par titre.</summary>
public sealed record CalendrierPaiementsDto(DateOnly Du, DateOnly Au, IReadOnlyList<PaiementCalendrierDto> Paiements);
