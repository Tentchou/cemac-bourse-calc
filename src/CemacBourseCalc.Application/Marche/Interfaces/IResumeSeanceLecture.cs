namespace CemacBourseCalc.Application.Marche.Interfaces;

/// <summary>Les séances voisines d'une date : la séance demandée (ou la dernière), la précédente et la suivante.</summary>
public sealed record SeancesVoisines(DateOnly Seance, DateOnly? Precedente, DateOnly? Suivante, DateOnly Derniere);

/// <summary>La synthèse du bulletin gardée pour la séance (table seance).</summary>
public sealed record SyntheseSeanceLue(int NumeroBulletin, decimal? Indice, decimal? VariationIndice, int? NombreTransactions, decimal? ValeurActions, decimal? ValeurObligations);

/// <summary>
/// Le cours d'un titre public à la séance, avec son cours de clôture précédent. Division : en combien l'action a été
/// divisée entre les deux (1 : pas de division).
/// </summary>
public sealed record CoursDuJour(
    Guid TitreId, string Nom, string TypeTitre, decimal? Nominal, bool InFine,
    decimal? Cours, decimal? CoursPrecedent, long? Volume, decimal? CouponCouruPublie, int Division = 1);

/// <summary>Lecture du résumé d'une séance (Dapper), titres radiés exclus.</summary>
public interface IResumeSeanceLecture
{
    /// <summary>Null si aucune séance n'a de cours (date donnée absente, ou base vide).</summary>
    Task<SeancesVoisines?> VoisinesAsync(DateOnly? date, CancellationToken ct);
    Task<SyntheseSeanceLue?> SyntheseAsync(DateOnly seance, CancellationToken ct);
    Task<IReadOnlyList<CoursDuJour>> CoursAsync(DateOnly seance, CancellationToken ct);
}
