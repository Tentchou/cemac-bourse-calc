namespace CemacBourseCalc.Application.Calculs.Dtos;

/// <summary>Un paiement d'obligation, pour un titre (FCFA). DernierPaiement : le capital est alors entièrement remboursé.</summary>
public sealed record PaiementCalendrierDto(
    Guid TitreId,
    string Titre,
    string Pays,
    DateOnly DatePaiement,
    decimal CouponParTitre,
    decimal CapitalParTitre,
    decimal TotalParTitre,
    bool DernierPaiement);

/// <summary>Les paiements de toutes les obligations cotées entre deux dates incluses, par date puis par titre.</summary>
public sealed record CalendrierPaiementsDto(DateOnly Du, DateOnly Au, IReadOnlyList<PaiementCalendrierDto> Paiements);
