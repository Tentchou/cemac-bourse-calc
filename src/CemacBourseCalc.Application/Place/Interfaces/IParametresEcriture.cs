using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Place.Interfaces;

/// <summary>Écriture des paramètres de la place (EF Core). Les changements sont enregistrés par l'unité de travail.</summary>
public interface IParametresEcriture
{
    /// <summary>Les paramètres existants parmi ces clés, suivis pour modification.</summary>
    Task<IReadOnlyList<Parametre>> ListerAsync(IReadOnlyCollection<string> cles, CancellationToken ct);

    void Ajouter(Parametre parametre);
}
