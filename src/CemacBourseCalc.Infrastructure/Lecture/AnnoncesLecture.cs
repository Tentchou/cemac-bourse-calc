using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Domain.Communs;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>Lecture des annonces avec Dapper. L'image n'est lue que par sa clé, une à la fois.</summary>
public sealed class AnnoncesLecture(NpgsqlDataSource source) : IAnnoncesLecture
{
    private const string Colonnes = $"""
        a.id AS Id, a.categorie AS Categorie, a.titre AS Titre, a.texte AS Texte, a.titre_en AS TitreEn, a.texte_en AS TexteEn,
        a.source AS Source, a.lien_source AS LienSource, a.a_la_une AS ALaUne,
        (a.statut = '{nameof(StatutAnnonce.Publiee)}') AS Publiee, a.publiee_le AS PublieeLe, a.modifiee_le AS ModifieeLe, i.id AS ImageId
        """;

    private const string SqlPubliees = $"""
        SELECT {Colonnes}
        FROM annonce a LEFT JOIN annonce_image i ON i.annonce_id = a.id
        WHERE a.statut = '{nameof(StatutAnnonce.Publiee)}' AND a.id IN (
            (SELECT id FROM annonce WHERE statut = '{nameof(StatutAnnonce.Publiee)}' ORDER BY publiee_le DESC LIMIT @Maximum)
            UNION
            (SELECT id FROM annonce WHERE statut = '{nameof(StatutAnnonce.Publiee)}' AND a_la_une ORDER BY publiee_le DESC LIMIT 1))
        """;

    private const string SqlToutes = $"""
        SELECT {Colonnes}
        FROM annonce a LEFT JOIN annonce_image i ON i.annonce_id = a.id
        ORDER BY a.modifiee_le DESC
        """;

    // La première séance d'un titre : une ligne par titre, par l'index unique (titre_id, date_seance).
    private const string SqlNouveauxTitres = $"""
        SELECT t.id AS TitreId, t.nom AS Nom, t.type_titre AS TypeTitre, e.nom AS Emetteur, p.date_seance AS DateSeance, s.numero_bulletin AS NumeroBulletin
        FROM titre t
        JOIN emetteur e ON e.id = t.emetteur_id
        CROSS JOIN LATERAL (SELECT c.date_seance FROM cours c WHERE c.titre_id = t.id ORDER BY c.date_seance LIMIT 1) p
        LEFT JOIN seance s ON s.date_seance = p.date_seance
        WHERE t.statut <> '{nameof(StatutTitre.Radie)}' AND p.date_seance >= @Depuis
          AND p.date_seance > (SELECT MIN(date_seance) FROM cours)
        """;

    private const string SqlImage = $"""
        SELECT i.type_mime AS TypeMime, i.contenu AS Contenu
        FROM annonce_image i JOIN annonce a ON a.id = i.annonce_id
        WHERE i.id = @ImageId AND (NOT @PublieesSeulement OR a.statut = '{nameof(StatutAnnonce.Publiee)}')
        """;

    public Task<IReadOnlyList<AnnonceAdminDto>> PublieesAsync(int maximum, CancellationToken ct) => ListerAsync(SqlPubliees, new { Maximum = maximum }, ct);

    public Task<IReadOnlyList<AnnonceAdminDto>> ToutesAsync(CancellationToken ct) => ListerAsync(SqlToutes, null, ct);

    public async Task<IReadOnlySet<string>> ClesMasqueesAsync(CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        return (await connexion.QueryAsync<string>(new CommandDefinition("SELECT cle FROM annonce_masquee", cancellationToken: ct))).ToHashSet();
    }

    public async Task<IReadOnlyList<PremiereCotationLue>> NouveauxTitresAsync(DateOnly depuis, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<LigneTitre>(new CommandDefinition(
            SqlNouveauxTitres, new { Depuis = depuis.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return lignes.Select(l => new PremiereCotationLue(l.TitreId, l.Nom, l.TypeTitre, l.Emetteur, DateOnly.FromDateTime(l.DateSeance), l.NumeroBulletin)).ToList();
    }

    public async Task<IReadOnlyDictionary<string, string>> ReglagesAsync(IReadOnlyCollection<string> cles, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<(string Cle, string Valeur)>(new CommandDefinition(
            "SELECT cle, valeur FROM parametre WHERE cle = ANY(@Cles)", new { Cles = cles.ToArray() }, cancellationToken: ct));
        return lignes.ToDictionary(l => l.Cle, l => l.Valeur);
    }

    public async Task<ImageAnnonceDto?> ImageAsync(Guid imageId, bool publieesSeulement, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        return await connexion.QuerySingleOrDefaultAsync<ImageAnnonceDto>(new CommandDefinition(
            SqlImage, new { ImageId = imageId, PublieesSeulement = publieesSeulement }, cancellationToken: ct));
    }

    private async Task<IReadOnlyList<AnnonceAdminDto>> ListerAsync(string sql, object? parametres, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(sql, parametres, cancellationToken: ct));
        return lignes.Select(l => new AnnonceAdminDto(l.Id, l.Categorie, l.Titre, l.Texte, l.TitreEn, l.TexteEn, l.Source, l.LienSource,
            l.ALaUne, l.Publiee, l.PublieeLe is { } p ? Utc(p) : null, Utc(l.ModifieeLe), l.ImageId)).ToList();
    }

    private static DateTimeOffset Utc(DateTime d) => new(DateTime.SpecifyKind(d, DateTimeKind.Utc));

    private sealed class Ligne
    {
        public Guid Id { get; init; }
        public string Categorie { get; init; } = "";
        public string Titre { get; init; } = "";
        public string Texte { get; init; } = "";
        public string? TitreEn { get; init; }
        public string? TexteEn { get; init; }
        public string Source { get; init; } = "";
        public string? LienSource { get; init; }
        public bool ALaUne { get; init; }
        public bool Publiee { get; init; }
        public DateTime? PublieeLe { get; init; }
        public DateTime ModifieeLe { get; init; }
        public Guid? ImageId { get; init; }
    }

    private sealed class LigneTitre
    {
        public Guid TitreId { get; init; }
        public string Nom { get; init; } = "";
        public string TypeTitre { get; init; } = "";
        public string Emetteur { get; init; } = "";
        public DateTime DateSeance { get; init; }
        public int? NumeroBulletin { get; init; }
    }
}
