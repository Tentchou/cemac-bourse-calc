using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Infrastructure.Marche;
using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>
/// Les quelques titres de l'affiche, par leur ISIN (index unique), chacun avec sa dernière séance (index titre_id,
/// date_seance et LIMIT 1). Le dernier cours se lit comme sur la liste : clôture, à défaut référence.
/// </summary>
public sealed class AfficheLecture(NpgsqlDataSource source, IOptions<OptionsAffiche> options) : IAfficheLecture
{
    private const string Sql = $"""
        SELECT t.id AS Id, t.isin AS Isin, t.nom AS Nom, e.nom AS Emetteur, e.pays_code AS Pays, t.type_titre AS TypeTitre,
               dc.cours AS Cours, dc.date_seance AS DateSeance
        FROM titre t
        JOIN emetteur e ON e.id = t.emetteur_id
        LEFT JOIN LATERAL (
            SELECT COALESCE(c.cours_cloture, c.cours_reference) AS cours, c.date_seance
            FROM cours c
            WHERE c.titre_id = t.id
            ORDER BY c.date_seance DESC
            LIMIT 1
        ) dc ON TRUE
        WHERE t.isin = ANY(@Isins) AND t.statut <> '{nameof(StatutTitre.Radie)}'
        ORDER BY array_position(@Isins, t.isin::text)
        """;

    public async Task<IReadOnlyList<TitreAfficheLu>> TitresAsync(CancellationToken ct)
    {
        if (options.Value.Isins is not { Length: > 0 } isins) return [];
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(Sql, new { Isins = isins }, cancellationToken: ct));
        return lignes.Select(l => new TitreAfficheLu(l.Id, l.Isin, l.Nom, l.Emetteur, l.Pays, l.TypeTitre, l.Cours,
            l.DateSeance is { } d ? DateOnly.FromDateTime(d) : null)).ToList();
    }

    private sealed class Ligne
    {
        public Guid Id { get; init; }
        public string Isin { get; init; } = null!;
        public string Nom { get; init; } = null!;
        public string Emetteur { get; init; } = null!;
        public string Pays { get; init; } = null!;
        public string TypeTitre { get; init; } = null!;
        public decimal? Cours { get; init; }
        public DateTime? DateSeance { get; init; }
    }
}
