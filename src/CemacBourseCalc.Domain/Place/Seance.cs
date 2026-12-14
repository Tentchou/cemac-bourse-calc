using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Place;

/// <summary>
/// La synthèse d'une séance, lue en tête du bulletin officiel de la cote : son numéro, l'indice BVMAC-AS et sa
/// variation du jour, le nombre de transactions et les montants échangés. Une ligne par séance. Les cours restent
/// dans <c>cours</c> ; ces chiffres-là ne se recalculent pas à partir d'eux (l'indice est publié par la BVMAC).
/// </summary>
public sealed class Seance
{
    public DateOnly DateSeance { get; private set; }
    public int NumeroBulletin { get; private set; }
    public decimal? Indice { get; private set; }
    public decimal? VariationIndice { get; private set; }
    public int? NombreTransactions { get; private set; }
    public decimal? ValeurActions { get; private set; }
    public decimal? ValeurObligations { get; private set; }

    private Seance() { } // EF Core

    public Seance(DateOnly dateSeance, int numeroBulletin, decimal? indice, decimal? variationIndice,
        int? nombreTransactions, decimal? valeurActions, decimal? valeurObligations)
    {
        DateSeance = dateSeance;
        Remplacer(numeroBulletin, indice, variationIndice, nombreTransactions, valeurActions, valeurObligations);
    }

    /// <summary>Le bulletin de la séance relu (par exemple après une correction de la BVMAC).</summary>
    public void Remplacer(int numeroBulletin, decimal? indice, decimal? variationIndice,
        int? nombreTransactions, decimal? valeurActions, decimal? valeurObligations)
    {
        if (numeroBulletin <= 0) throw new DomainException("Le numéro du bulletin doit être supérieur à 0.");
        if (indice is <= 0m) throw new DomainException("L'indice doit être supérieur à 0.");
        if (variationIndice is <= -100m) throw new DomainException("La variation de l'indice doit être supérieure à -100 %.");
        if (nombreTransactions < 0) throw new DomainException("Le nombre de transactions ne peut pas être négatif.");
        if (valeurActions < 0m || valeurObligations < 0m) throw new DomainException("Un montant échangé ne peut pas être négatif.");

        NumeroBulletin = numeroBulletin;
        Indice = indice;
        VariationIndice = variationIndice;
        NombreTransactions = nombreTransactions;
        ValeurActions = valeurActions;
        ValeurObligations = valeurObligations;
    }
}
