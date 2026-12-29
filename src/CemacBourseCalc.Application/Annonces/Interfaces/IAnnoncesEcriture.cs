using CemacBourseCalc.Domain.Annonces;

namespace CemacBourseCalc.Application.Annonces.Interfaces;

/// <summary>Écriture des annonces (EF Core). Les changements sont enregistrés par l'unité de travail.</summary>
public interface IAnnoncesEcriture
{
    /// <summary>L'annonce suivie pour modification, avec ses images.</summary>
    Task<Annonce?> TrouverAsync(Guid id, CancellationToken ct);
    Task<bool> TitreExisteAsync(Guid titreId, CancellationToken ct);
    void Ajouter(Annonce annonce);
    void Supprimer(Annonce annonce);

    Task<AnnonceMasquee?> TrouverMasqueeAsync(string cle, CancellationToken ct);
    void Masquer(AnnonceMasquee masquee);
    void Afficher(AnnonceMasquee masquee);
}
