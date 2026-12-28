using CemacBourseCalc.Application.Annonces.Dtos;

namespace CemacBourseCalc.Application.Annonces.Interfaces;

/// <summary>Un titre public et sa toute première séance connue.</summary>
public sealed record PremiereCotationLue(Guid TitreId, string Nom, string TypeTitre, string Emetteur, DateOnly DateSeance, int? NumeroBulletin);

/// <summary>Lecture des annonces (Dapper). Les listes ne chargent jamais le contenu des images.</summary>
public interface IAnnoncesLecture
{
    /// <summary>Les dernières annonces publiées ; celle à la une la plus récente est toujours comprise.</summary>
    Task<IReadOnlyList<AnnonceAdminDto>> PublieesAsync(int maximum, CancellationToken ct);
    Task<IReadOnlyList<AnnonceAdminDto>> ToutesAsync(CancellationToken ct);
    Task<IReadOnlySet<string>> ClesMasqueesAsync(CancellationToken ct);

    /// <summary>Les titres cotés pour la première fois depuis cette date (jamais ceux de la première séance en base).</summary>
    Task<IReadOnlyList<PremiereCotationLue>> NouveauxTitresAsync(DateOnly depuis, CancellationToken ct);
    Task<IReadOnlyDictionary<string, string>> ReglagesAsync(IReadOnlyCollection<string> cles, CancellationToken ct);

    /// <summary>L'image ; pour le public, seulement si son annonce est publiée.</summary>
    Task<ImageAnnonceDto?> ImageAsync(Guid imageId, bool publieesSeulement, CancellationToken ct);
}
