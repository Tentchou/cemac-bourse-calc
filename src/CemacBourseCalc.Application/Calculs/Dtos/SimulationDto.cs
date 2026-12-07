namespace CemacBourseCalc.Application.Calculs.Dtos;

/// <summary>Les frais d'un achat ou d'une vente, au franc. DontCosumaf est compris dans CommissionBvmac.</summary>
public sealed record FraisOperationDto(
    decimal CommissionSdb,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal DontCosumaf,
    decimal CommissionBr,
    decimal Total);

/// <summary>Un achat ou une vente de la simulation. Total : payé (achat) ou reçu (vente).</summary>
public sealed record OperationSimuleeDto(
    DateOnly DateNegociation,
    DateOnly DateReglement,
    decimal Cours,
    decimal MontantBrut,
    decimal CouponCouru,
    FraisOperationDto Frais,
    decimal Total);

public sealed record FluxPercuDto(DateOnly DateTheorique, DateOnly DatePaiement, decimal Coupon, decimal Capital, decimal Total);

/// <summary>
/// La simulation pédagogique d'un achat puis d'une revente (Vente null : titre gardé jusqu'à l'échéance).
/// Montants en FCFA, taux en %. Les taux utilisés sont rendus pour être affichés et repris dans le PDF.
/// </summary>
public sealed record SimulationDto(
    string Titre,
    int Quantite,
    int DelaiReglementJoursOuvres,
    FraisBourseDto Taux,
    OperationSimuleeDto Achat,
    IReadOnlyList<FluxPercuDto> Flux,
    OperationSimuleeDto? Vente,
    DateOnly DateFin,
    decimal Decaisse,
    decimal Encaisse,
    decimal Gain,
    int JoursDetention,
    decimal RendementNetAnnuel);
