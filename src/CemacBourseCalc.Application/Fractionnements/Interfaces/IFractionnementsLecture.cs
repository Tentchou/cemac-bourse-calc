using CemacBourseCalc.Application.Fractionnements.Dtos;

namespace CemacBourseCalc.Application.Fractionnements.Interfaces;

/// <summary>Lecture des divisions d'actions pour l'administration (Dapper).</summary>
public interface IFractionnementsLecture
{
    /// <summary>Toutes les divisions, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<FractionnementAdminDto>> ToutesAsync(CancellationToken ct);
}
