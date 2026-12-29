namespace CemacBourseCalc.Application.Annonces.Dtos;

/// <summary>Une annonce écrite, brouillons compris, avec tout ce qu'il faut pour la modifier.</summary>
public sealed record AnnonceAdminDto(
    Guid Id, string Categorie, string Titre, string Texte, string? Corps, string? TitreEn, string? TexteEn, string? CorpsEn,
    string Source, string? LienSource, Guid? TitreId, bool ALaUne, bool Publiee, DateTimeOffset? PublieeLe, DateTimeOffset ModifieeLe,
    IReadOnlyList<ImageAnnonceRefDto> Images);

public sealed record AnnonceAutomatiqueAdminDto(AnnonceDto Annonce, bool Masquee);

public sealed record AnnoncesAdminDto(
    ReglagesAnnonces Reglages, IReadOnlyList<AnnonceAdminDto> Redigees, IReadOnlyList<AnnonceAutomatiqueAdminDto> Automatiques);

public sealed record ImageAnnonceDto(string TypeMime, byte[] Contenu);
