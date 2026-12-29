using CemacBourseCalc.Application.Fractionnements.Dtos;

namespace CemacBourseCalc.Application.Titres.Dtos;

/// <summary>
/// Une ligne de la liste publique des titres. Taux et échéance : obligations seulement.
/// Remboursement (obligations) : le mode (« InFine », « AmortissementConstant ») et le différé en mois, c'est-à-dire la
/// durée du début où seuls les intérêts sont versés (0 : sans différé).
/// Dernier cours : en % du nominal pour une obligation, en FCFA pour une action ; null si aucun cours saisi.
/// Fractionnements : les divisions qui ont pris effet (actions), pour mettre à jour un portefeuille ; null s'il n'y en a pas.
/// </summary>
public sealed record TitreResumeDto(
    Guid Id,
    string Isin,
    string Nom,
    string Emetteur,
    string Pays,
    string TypeTitre,
    decimal? Nominal,
    string Statut,
    decimal? TauxFacial,
    DateOnly? DateEcheance,
    decimal? DernierCours,
    DateOnly? DateDernierCours,
    string? ModeRemboursement = null,
    int? DiffereMois = null,
    IReadOnlyList<FractionnementDto>? Fractionnements = null);
