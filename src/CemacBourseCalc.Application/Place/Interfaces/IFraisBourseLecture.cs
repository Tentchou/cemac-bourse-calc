using CemacBourseCalc.Application.Place.Dtos;

namespace CemacBourseCalc.Application.Place.Interfaces;

/// <summary>Lecture des taux de frais pour l'administration (Dapper), avec le nom de l'auteur de la dernière modification.</summary>
public interface IFraisBourseLecture
{
    /// <summary>Les paramètres existants parmi ces clés ; une clé absente de la base n'est pas rendue.</summary>
    Task<IReadOnlyList<TauxFraisAdminDto>> LireAsync(IReadOnlyCollection<string> cles, CancellationToken ct);
}
