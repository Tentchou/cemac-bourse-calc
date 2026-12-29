using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Domain.Communs;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>
/// Résumé d'une séance : les séances voisines par l'index ix_cours_date_seance (bornes min/max), la synthèse par la clé
/// de seance, et les cours du jour (une quarantaine de lignes) avec, pour chacun, son cours précédent lu par l'index
/// unique (titre_id, date_seance) et LIMIT 1.
/// </summary>
public sealed class ResumeSeanceLecture(NpgsqlDataSource source) : IResumeSeanceLecture
{
    private const string SqlVoisines = """
        WITH cible AS (
            SELECT COALESCE(
                (SELECT date_seance FROM cours WHERE date_seance = @Date LIMIT 1),
                CASE WHEN @Date::date IS NULL THEN (SELECT MAX(date_seance) FROM cours) END) AS d
        )
        SELECT c.d AS Seance,
               (SELECT MAX(date_seance) FROM cours WHERE date_seance < c.d) AS Precedente,
               (SELECT MIN(date_seance) FROM cours WHERE date_seance > c.d) AS Suivante,
               (SELECT MAX(date_seance) FROM cours) AS Derniere
        FROM cible c
        WHERE c.d IS NOT NULL
        """;

    private const string SqlSynthese = """
        SELECT numero_bulletin AS NumeroBulletin, indice AS Indice, variation_indice AS VariationIndice,
               nombre_transactions AS NombreTransactions, valeur_actions AS ValeurActions, valeur_obligations AS ValeurObligations
        FROM seance WHERE date_seance = @Seance
        """;

    private static readonly string SqlCours = $"""
        SELECT t.id AS TitreId, t.nom AS Nom, t.type_titre AS TypeTitre, t.nominal AS Nominal,
               (o.mode_remboursement = '{nameof(ModeRemboursement.InFine)}') AS InFine,
               c.cours_cloture AS Cours, p.cours_cloture AS CoursPrecedent, c.volume AS Volume,
               c.coupon_couru_publie AS CouponCouruPublie,
               {SqlFractionnement.Diviseur("c.titre_id", "p.date_seance", "c.date_seance")} AS Division
        FROM cours c
        JOIN titre t ON t.id = c.titre_id
        LEFT JOIN obligation o ON o.titre_id = t.id
        LEFT JOIN LATERAL (
            SELECT x.cours_cloture, x.date_seance FROM cours x
            WHERE x.titre_id = c.titre_id AND x.date_seance < c.date_seance AND x.cours_cloture IS NOT NULL
            ORDER BY x.date_seance DESC LIMIT 1
        ) p ON TRUE
        WHERE c.date_seance = @Seance AND t.statut <> '{nameof(StatutTitre.Radie)}'
        """;

    public async Task<SeancesVoisines?> VoisinesAsync(DateOnly? date, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var l = await connexion.QuerySingleOrDefaultAsync<LigneVoisines>(new CommandDefinition(
            SqlVoisines, new { Date = date?.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return l is null
            ? null
            : new SeancesVoisines(DateOnly.FromDateTime(l.Seance), Date(l.Precedente), Date(l.Suivante), DateOnly.FromDateTime(l.Derniere));
    }

    public async Task<SyntheseSeanceLue?> SyntheseAsync(DateOnly seance, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        return await connexion.QuerySingleOrDefaultAsync<SyntheseSeanceLue>(new CommandDefinition(
            SqlSynthese, new { Seance = seance.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CoursDuJour>> CoursAsync(DateOnly seance, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<LigneCours>(new CommandDefinition(
            SqlCours, new { Seance = seance.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return lignes.Select(l => new CoursDuJour(l.TitreId, l.Nom, l.TypeTitre, l.Nominal, l.InFine ?? false,
            l.Cours, l.CoursPrecedent, l.Volume, l.CouponCouruPublie, l.Division)).ToList();
    }

    private static DateOnly? Date(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

    private sealed class LigneVoisines
    {
        public DateTime Seance { get; init; }
        public DateTime? Precedente { get; init; }
        public DateTime? Suivante { get; init; }
        public DateTime Derniere { get; init; }
    }

    private sealed class LigneCours
    {
        public Guid TitreId { get; init; }
        public string Nom { get; init; } = "";
        public string TypeTitre { get; init; } = "";
        public decimal? Nominal { get; init; }
        public bool? InFine { get; init; }
        public decimal? Cours { get; init; }
        public decimal? CoursPrecedent { get; init; }
        public long? Volume { get; init; }
        public decimal? CouponCouruPublie { get; init; }
        public int Division { get; init; }
    }
}
