namespace CemacBourseCalc.Application.Annonces.Dtos;

/// <summary>
/// Une annonce, dans l'ordre d'affichage. Un seul des quatre contenus est rempli : écrite par l'administrateur, ou
/// calculée (le site écrit alors la phrase, dans la langue du visiteur). Categorie : le nom de CategorieAnnonce.
/// </summary>
public sealed record AnnonceDto(
    string Cle, string Categorie, DateOnly Date,
    AnnonceRedigeeDto? Redigee = null, AnnonceSeanceDto? Seance = null,
    AnnoncePaiementsDto? Paiements = null, AnnonceNouveauTitreDto? NouveauTitre = null);

/// <summary>ImageId : la première image. Suite : la page de l'annonce en dit plus.</summary>
public sealed record AnnonceRedigeeDto(
    string Titre, string Texte, string? TitreEn, string? TexteEn, string Source, string? LienSource, bool ALaUne,
    Guid? ImageId, int NombreImages, bool Suite);

/// <summary>Le résumé d'une séance. Montant : null si un montant échangé n'est pas connu.</summary>
public sealed record AnnonceSeanceDto(
    DateOnly DateSeance, int? NumeroBulletin, int? NombreTransactions, decimal? Montant, int Hausses, int Baisses,
    IReadOnlyList<string> TitresEchanges);

public sealed record AnnoncePaiementsDto(DateOnly DatePaiement, IReadOnlyList<string> Titres, bool AvecCapital);

public sealed record AnnonceNouveauTitreDto(Guid TitreId, string Nom, string TypeTitre, string Emetteur, int? NumeroBulletin);

/// <summary>La page publique : les annonces, la plus récente d'abord, et si l'image d'une séance peut être partagée.</summary>
public sealed record AnnoncesDto(bool ImageSeance, IReadOnlyList<AnnonceDto> Annonces);
