namespace CemacBourseCalc.Application.Marche.Dtos;

/// <summary>Un titre dont le cours de clôture a changé depuis sa séance précédente. Variation en %, arrondie à 2 décimales.</summary>
public sealed record MouvementSeanceDto(Guid TitreId, string Nom, string TypeTitre, decimal Avant, decimal Apres, decimal Variation);

/// <summary>
/// Un titre échangé pendant la séance. Montant en FCFA : cours × volume pour une action ; (nominal × cours + coupon
/// couru publié) × volume pour une obligation in fine. Null pour une obligation amortissable : son nominal restant
/// n'est pas connu ici, le montant n'est pas deviné.
/// </summary>
public sealed record EchangeSeanceDto(Guid TitreId, string Nom, string TypeTitre, long Volume, decimal? Montant);

/// <summary>Un titre coté dont le cours n'a pas changé.</summary>
public sealed record TitreStableDto(Guid TitreId, string Nom, string TypeTitre);

/// <summary>Une action divisée depuis la séance précédente : ni une hausse, ni une baisse.</summary>
public sealed record DivisionSeanceDto(Guid TitreId, string Nom, int Facteur, decimal? Avant, decimal? Apres);

/// <summary>
/// Le résumé public d'une séance (« Le marché aujourd'hui »). Precedente et Suivante : les séances voisines, pour
/// passer de l'une à l'autre. Indice, variation, transactions : lus dans le bulletin, vides si la séance a été
/// saisie autrement. Montants : ceux publiés au bulletin, sinon la somme des échanges calculés (null si un montant
/// manque).
/// </summary>
public sealed record ResumeSeanceDto(
    DateOnly DateSeance,
    DateOnly? Precedente,
    DateOnly? Suivante,
    bool Derniere,
    int? NumeroBulletin,
    decimal? Indice,
    decimal? VariationIndice,
    int? NombreTransactions,
    long VolumeTotal,
    decimal? MontantActions,
    decimal? MontantObligations,
    int Hausses,
    int Baisses,
    IReadOnlyList<MouvementSeanceDto> Mouvements,
    IReadOnlyList<EchangeSeanceDto> Echanges,
    IReadOnlyList<TitreStableDto> Stables,
    IReadOnlyList<DivisionSeanceDto>? Divisions = null);
