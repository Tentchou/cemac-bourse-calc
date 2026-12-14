using CemacBourseCalc.Application.Bulletins.Interfaces;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

public sealed class SyntheseSeancesLecture(NpgsqlDataSource source) : ISyntheseSeancesLecture
{
    // Une période bornée (JoursRattrapage) : quelques centaines de cours au plus.
    private const string Sql = """
        SELECT DISTINCT c.date_seance
        FROM cours c
        WHERE c.date_seance > @Depuis::date
          AND NOT EXISTS (SELECT 1 FROM seance s WHERE s.date_seance = c.date_seance)
        ORDER BY c.date_seance
        """;

    public async Task<IReadOnlyList<DateOnly>> SeancesSansSyntheseAsync(DateOnly depuis, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var dates = await connexion.QueryAsync<DateTime>(new CommandDefinition(Sql, new { Depuis = depuis.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return dates.Select(DateOnly.FromDateTime).ToList();
    }
}
