using CemacBourseCalc.Application.Place.Common;
using CemacBourseCalc.Application.Place.Dtos;
using CemacBourseCalc.Application.Place.Interfaces;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>Les taux de frais (6 lignes au plus, clé primaire), avec le nom de l'administrateur qui les a modifiés.</summary>
public sealed class FraisBourseLecture(NpgsqlDataSource source) : IFraisBourseLecture
{
    private const string Sql = """
        SELECT p.cle AS Cle, p.libelle AS Libelle, p.valeur AS Valeur, p.modifie_le AS ModifieLe, a.nom AS ModifiePar
        FROM parametre p
        LEFT JOIN administrateur a ON a.id = p.modifie_par_id
        WHERE p.cle = ANY(@Cles)
        """;

    public async Task<IReadOnlyList<TauxFraisAdminDto>> LireAsync(IReadOnlyCollection<string> cles, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(Sql, new { Cles = cles.ToArray() }, cancellationToken: ct));
        return lignes.Select(l => new TauxFraisAdminDto(
            l.Cle, l.Libelle, TauxFraisParametres.Lire(l.Valeur),
            l.ModifieLe is { } le ? new DateTimeOffset(DateTime.SpecifyKind(le, DateTimeKind.Utc)) : null,
            l.ModifiePar)).ToList();
    }

    private sealed record Ligne(string Cle, string Libelle, string Valeur, DateTime? ModifieLe, string? ModifiePar);
}
