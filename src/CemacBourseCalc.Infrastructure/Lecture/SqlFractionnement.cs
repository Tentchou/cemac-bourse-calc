namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>
/// Le SQL commun aux lectures qui traversent une division. Les montants publiés restent tels quels en base ; ce
/// diviseur les ramène à l'action d'aujourd'hui. La table a quelques lignes (index titre_id, date_effet).
/// </summary>
internal static class SqlFractionnement
{
    /// <summary>
    /// Le produit des divisions qui ont pris effet après une date (1 : aucune). Les arguments sont des noms de
    /// colonnes écrits dans le code, jamais une saisie.
    /// </summary>
    public static string Diviseur(string titreId, string date, string? jusquA = null) => $"""
        (SELECT COALESCE(ROUND(EXP(SUM(LN(f.facteur::numeric)))), 1)::int
         FROM fractionnement f
         WHERE f.titre_id = {titreId} AND f.applique_le IS NOT NULL AND f.date_effet > {date}{(jusquA is null ? "" : $" AND f.date_effet <= {jusquA}")})
        """;

    /// <summary>La date d'un dividende ; sans date, il a été saisi avant toute division (la saisie l'exige ensuite).</summary>
    public const string DateDividende = "COALESCE(date_detachement, date_paiement, make_date(exercice, 1, 1))";

    /// <summary>Un montant ramené à l'action d'aujourd'hui ; intact quand il n'y a pas eu de division.</summary>
    public static decimal Ramener(decimal montant, int diviseur) => diviseur == 1 ? montant : Math.Round(montant / diviseur, 4, MidpointRounding.AwayFromZero);
}
