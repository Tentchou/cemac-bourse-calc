namespace CemacBourseCalc.Application.Annonces.Dtos;

/// <summary>La page d'une annonce écrite : tout son texte, ses images dans l'ordre et le titre coté dont elle parle.</summary>
public sealed record AnnonceEntiereDto(
    Guid Id, string Categorie, DateOnly Date, string Titre, string Texte, string? Corps, string? TitreEn, string? TexteEn, string? CorpsEn,
    string Source, string? LienSource, IReadOnlyList<ImageAnnonceRefDto> Images, TitreAnnonceDto? TitreLie);

public sealed record ImageAnnonceRefDto(Guid Id, string? Legende);

public sealed record TitreAnnonceDto(Guid Id, string Nom);
