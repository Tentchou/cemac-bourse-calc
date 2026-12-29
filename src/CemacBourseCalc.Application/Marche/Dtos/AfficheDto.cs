namespace CemacBourseCalc.Application.Marche.Dtos;

/// <summary>
/// Un titre de l'affiche de l'accueil, calculé au dernier cours de la cote. Obligation ou Action est renseigné, selon le type.
/// </summary>
public sealed record AfficheTitreDto(
    Guid Id, string Isin, string Nom, string Emetteur, string Pays, decimal Cours, DateOnly DateSeance,
    AfficheObligationDto? Obligation, AfficheActionDto? Action);

/// <summary>Ce que l'acheteur paie pour la quantité montrée (hors frais), et ce qu'il recevra année par année.</summary>
public sealed record AfficheObligationDto(
    int Quantite, decimal PrixPiedCoupon, decimal CouponCouru, decimal PrixPleinCoupon, decimal RendementActuariel,
    IReadOnlyList<PaiementsAnneeDto> Paiements);

/// <summary>Les paiements d'une année civile, coupons et capital séparés, en FCFA.</summary>
public sealed record PaiementsAnneeDto(int Annee, decimal Coupon, decimal Capital);

/// <summary>Le dernier dividende saisi et son rendement brut au cours affiché.</summary>
public sealed record AfficheActionDto(int Exercice, decimal DividendeBrut, decimal RendementBrut);
