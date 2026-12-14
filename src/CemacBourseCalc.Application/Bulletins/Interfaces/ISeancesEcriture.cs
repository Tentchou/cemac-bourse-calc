using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Bulletins.Interfaces;

/// <summary>Écriture de la synthèse des séances (EF Core). Les ajouts sont enregistrés par l'unité de travail.</summary>
public interface ISeancesEcriture
{
    Task<Seance?> TrouverAsync(DateOnly dateSeance, CancellationToken ct);
    void Ajouter(Seance seance);
}
