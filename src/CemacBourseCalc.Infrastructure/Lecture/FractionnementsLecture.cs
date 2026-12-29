using CemacBourseCalc.Application.Fractionnements.Dtos;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

public sealed class FractionnementsLecture(NpgsqlDataSource source) : IFractionnementsLecture
{
    private const string SqlToutes = """
        SELECT f.id AS Id, f.titre_id AS TitreId, t.isin AS Isin, t.nom AS Nom, f.facteur AS Facteur,
               f.date_effet AS DateEffet, f.lien_avis AS LienAvis, f.applique_le AS AppliqueLe
        FROM fractionnement f
        JOIN titre t ON t.id = f.titre_id
        ORDER BY f.date_effet DESC, t.nom
        """;

    public async Task<IReadOnlyList<FractionnementAdminDto>> ToutesAsync(CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(SqlToutes, cancellationToken: ct));
        return lignes.Select(l => new FractionnementAdminDto(
            l.Id, l.TitreId, l.Isin, l.Nom, l.Facteur, DateOnly.FromDateTime(l.DateEffet), l.LienAvis, LecturePaginee.Date(l.AppliqueLe))).ToList();
    }

    private sealed class Ligne
    {
        public Guid Id { get; init; }
        public Guid TitreId { get; init; }
        public string Isin { get; init; } = null!;
        public string Nom { get; init; } = null!;
        public int Facteur { get; init; }
        public DateTime DateEffet { get; init; }
        public string LienAvis { get; init; } = null!;
        public DateTime? AppliqueLe { get; init; }
    }
}
