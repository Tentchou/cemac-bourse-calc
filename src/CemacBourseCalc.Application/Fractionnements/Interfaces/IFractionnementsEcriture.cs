using CemacBourseCalc.Domain.Titres;

namespace CemacBourseCalc.Application.Fractionnements.Interfaces;

/// <summary>Écriture des divisions d'actions (EF Core). Les changements sont enregistrés par l'unité de travail.</summary>
public interface IFractionnementsEcriture
{
    Task<Fractionnement?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>La division enregistrée qui n'a pas encore pris effet (une seule par action), ou null.</summary>
    Task<Fractionnement?> EnAttenteAsync(Guid titreId, CancellationToken ct);

    /// <summary>Une division de cette action a-t-elle déjà pris effet ?</summary>
    Task<bool> DejaDiviseeAsync(Guid titreId, CancellationToken ct);

    /// <summary>Un cours est-il déjà enregistré à cette date ou après ?</summary>
    Task<bool> CoursDepuisAsync(Guid titreId, DateOnly date, CancellationToken ct);

    void Ajouter(Fractionnement fractionnement);
    void Supprimer(Fractionnement fractionnement);
}
