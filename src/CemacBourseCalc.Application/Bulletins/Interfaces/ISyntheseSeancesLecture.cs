namespace CemacBourseCalc.Application.Bulletins.Interfaces;

/// <summary>Les séances dont les cours sont en base sans la synthèse de leur bulletin (Dapper, lecture seule).</summary>
public interface ISyntheseSeancesLecture
{
    /// <summary>Les séances après <paramref name="depuis"/> qui ont des cours mais pas de synthèse, de la plus ancienne à la plus récente.</summary>
    Task<IReadOnlyList<DateOnly>> SeancesSansSyntheseAsync(DateOnly depuis, CancellationToken ct);
}
