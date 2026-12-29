namespace CemacBourseCalc.Application.Titres.Dtos;

/// <summary>
/// Une séance de l'historique d'un titre. Cours : la clôture, à défaut le cours de référence
/// (en % du nominal pour une obligation, en FCFA pour une action). Volume : titres échangés, null s'il n'est pas publié.
/// Avant une division, le cours est divisé et le volume multiplié : tous les points se comparent.
/// </summary>
public sealed record PointCoursDto(DateOnly DateSeance, decimal Cours, long? Volume);
