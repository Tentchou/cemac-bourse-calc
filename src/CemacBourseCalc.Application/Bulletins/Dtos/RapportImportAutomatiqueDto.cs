namespace CemacBourseCalc.Application.Bulletins.Dtos;

/// <summary>Ce qu'est devenue une séance lors d'un passage automatique.</summary>
public sealed record SeanceImportAutomatiqueDto(DateOnly DateSeance, string Statut, string Detail, string Adresse)
{
    public const string Importee = "Importee";
    public const string AVerifier = "AVerifier";
    public const string Erreur = "Erreur";
    /// <summary>Le PDF annoncé par le site est celui d'une autre séance : à déposer à la main.</summary>
    public const string LienFaux = "LienFaux";
    /// <summary>Séance déjà en base : l'indice et la synthèse de son bulletin ont été ajoutés.</summary>
    public const string SyntheseAjoutee = "SyntheseAjoutee";
}

/// <summary>
/// Le compte rendu d'un passage de la récupération automatique. Aucune séance : rien de nouveau sur le site.
/// Erreur : le passage n'a pas pu lire la liste des bulletins.
/// </summary>
public sealed record RapportImportAutomatiqueDto(
    DateTimeOffset Le,
    DateOnly? DerniereSeanceEnBase,
    IReadOnlyList<SeanceImportAutomatiqueDto> Seances,
    string? Erreur);
