namespace CemacBourseCalc.Application.Apercus.Dtos;

/// <summary>
/// Ce qu'une messagerie affiche quand on lui envoie le lien d'une page. Version : elle change avec le contenu, et avec elle
/// l'adresse de l'image (les messageries gardent une image par adresse).
/// </summary>
public sealed record ApercuDto(string Titre, string Description, string Version);
