namespace CemacBourseCalc.Application.Bulletins.Dtos;

/// <summary>Ce que le bulletin de la cote dit d'un titre pour la séance.</summary>
public sealed record CoursLu(
    int Page,
    string Isin,
    string Libelle,
    string Section,
    decimal? CoursCloture,
    long? Volume,
    decimal? CouponCouruPublie);

/// <summary>
/// Une action du tableau « Capitalisation boursière » : son nom court et le nombre total de ses titres.
/// Le nombre n'est retenu que s'il est confirmé par le bulletin lui-même : cours × nombre = capitalisation.
/// </summary>
public sealed record ActionCapitalisee(string Isin, string Nom, long NombreTitres);

/// <summary>
/// Le bulletin lu : son numéro, la date de la séance, les cours lus, les lignes illisibles
/// (une ligne illisible bloque l'import : on n'enregistre jamais une valeur devinée) et les actions
/// du tableau de capitalisation (pour créer une action nouvellement cotée).
/// </summary>
public sealed record BulletinLu(
    int Numero,
    DateOnly DateSeance,
    IReadOnlyList<CoursLu> Cours,
    IReadOnlyList<string> Anomalies,
    IReadOnlyList<ActionCapitalisee> Capitalisations,
    SyntheseLue? Synthese = null);

/// <summary>
/// La synthèse de la séance imprimée en tête du bulletin : l'indice BVMAC-AS et sa variation du jour (page 1), le
/// nombre de transactions et les montants échangés (tableau « Synthèse du marché », page 2). Chaque chiffre
/// illisible reste vide ; la synthèse n'empêche jamais l'import des cours.
/// </summary>
public sealed record SyntheseLue(decimal? Indice, decimal? VariationIndice, int? Transactions, decimal? ValeurActions, decimal? ValeurObligations);
