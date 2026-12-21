using CemacBourseCalc.Application.Assistant.Interfaces;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>Les réglages de Wouri (4 lignes au plus, clé primaire), avec le nom de l'administrateur qui les a modifiés.</summary>
public sealed class ReglagesWouriLecture(NpgsqlDataSource source) : IReglagesWouriLecture
{
    private const string Sql = """
        SELECT p.cle AS Cle, p.valeur AS Valeur, p.modifie_le AS ModifieLe, a.nom AS ModifiePar
        FROM parametre p
        LEFT JOIN administrateur a ON a.id = p.modifie_par_id
        WHERE p.cle = ANY(@Cles)
        """;

    public async Task<IReadOnlyList<ParametreLu>> LireAsync(IReadOnlyCollection<string> cles, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(Sql, new { Cles = cles.ToArray() }, cancellationToken: ct));
        return lignes.Select(l => new ParametreLu(l.Cle, l.Valeur,
            l.ModifieLe is { } le ? new DateTimeOffset(DateTime.SpecifyKind(le, DateTimeKind.Utc)) : null,
            l.ModifiePar)).ToList();
    }

    private sealed record Ligne(string Cle, string Valeur, DateTime? ModifieLe, string? ModifiePar);
}
