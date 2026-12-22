using CemacBourseCalc.Application.Calculs.Dtos;

namespace CemacBourseCalc.Application.Calculs.Interfaces;

/// <summary>Ce que le calendrier des paiements lit en base (Dapper). Aucune écriture.</summary>
public interface ILectureCalendrier
{
    /// <summary>Toutes les obligations cotées (non radiées), avec le pays de l'émetteur, en une seule requête.</summary>
    Task<IReadOnlyList<ObligationCalendrierLecture>> ObligationsAsync(CancellationToken ct);
}
