namespace CemacBourseCalc.Application.Apercus.Common;

/// <summary>Un chiffre au bas de l'image : son libellé et sa valeur, déjà écrits.</summary>
public sealed record FaitApercu(string Libelle, string Valeur);

/// <summary>
/// Ce que montre l'image d'un aperçu. Pays : le drapeau avant le surtitre (null : surtitre en orange, sans drapeau).
/// Isin et Pays choisissent le paysage.
/// </summary>
public sealed record ImageApercu(
    string Surtitre, string Titre, string? SousTitre, IReadOnlyList<FaitApercu> Faits, string? Pays = null, string? Isin = null);
