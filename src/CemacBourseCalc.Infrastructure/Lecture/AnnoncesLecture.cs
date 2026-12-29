using CemacBourseCalc.Application.Annonces.Common;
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
        a.source AS Source, a.lien_source AS LienSource, a.a_la_une AS ALaUne, a.publiee_le AS PublieeLe
        """;

    private const string ColonnesEntieres = $"""
        {Colonnes}, a.corps AS Corps, a.corps_en AS CorpsEn, a.titre_id AS TitreId, a.modifiee_le AS ModifieeLe,
        (a.statut = '{nameof(StatutAnnonce.Publiee)}') AS Publiee
        """;

    private const string SqlPubliees = $"""
        SELECT {Colonnes}, (a.corps IS NOT NULL) AS Suite,
               (SELECT i.id FROM annonce_image i WHERE i.annonce_id = a.id ORDER BY i.ordre LIMIT 1) AS ImageId,
               (SELECT COUNT(*)::int FROM annonce_image i WHERE i.annonce_id = a.id) AS NombreImages
        FROM annonce a
        WHERE a.statut = '{nameof(StatutAnnonce.Publiee)}' AND a.id IN (
            (SELECT id FROM annonce WHERE statut = '{nameof(StatutAnnonce.Publiee)}' ORDER BY publiee_le DESC LIMIT @Maximum)
            UNION
            (SELECT id FROM annonce WHERE statut = '{nameof(StatutAnnonce.Publiee)}' AND a_la_une ORDER BY publiee_le DESC LIMIT 1))
        """;

    private const string SqlToutes = $"""
        SELECT {ColonnesEntieres} FROM annonce a ORDER BY a.modifiee_le DESC;
        SELECT i.annonce_id AS AnnonceId, i.id AS Id, i.legende AS Legende FROM annonce_image i ORDER BY i.annonce_id, i.ordre
        """;

    private const string SqlUne = $"""
        SELECT {ColonnesEntieres}, t.nom AS TitreNom
        FROM annonce a LEFT JOIN titre t ON t.id = a.titre_id
        WHERE a.id = @Id AND a.statut = '{nameof(StatutAnnonce.Publiee)}';
        SELECT i.annonce_id AS AnnonceId, i.id AS Id, i.legende AS Legende FROM annonce_image i WHERE i.annonce_id = @Id ORDER BY i.ordre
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

    public async Task<IReadOnlyList<AnnoncePublieeLue>> PublieesAsync(int maximum, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(SqlPubliees, new { Maximum = maximum }, cancellationToken: ct));
        return lignes.Select(l => new AnnoncePublieeLue(l.Id, l.Categorie, l.Titre, l.Texte, l.TitreEn, l.TexteEn, l.Source, l.LienSource,
            l.ALaUne, Utc(l.PublieeLe!.Value), l.ImageId, l.NombreImages, l.Suite)).ToList();
    }

    public async Task<IReadOnlyList<AnnonceAdminDto>> ToutesAsync(CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        await using var lecture = await connexion.QueryMultipleAsync(new CommandDefinition(SqlToutes, cancellationToken: ct));
        var lignes = await lecture.ReadAsync<Ligne>();
        var images = (await lecture.ReadAsync<LigneImage>()).ToLookup(i => i.AnnonceId);
        return lignes.Select(l => new AnnonceAdminDto(l.Id, l.Categorie, l.Titre, l.Texte, l.Corps, l.TitreEn, l.TexteEn, l.CorpsEn, l.Source, l.LienSource,
            l.TitreId, l.ALaUne, l.Publiee, l.PublieeLe is { } p ? Utc(p) : null, Utc(l.ModifieeLe), References(images[l.Id]))).ToList();
    }

    public async Task<AnnonceEntiereDto?> LireAsync(Guid id, CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        await using var lecture = await connexion.QueryMultipleAsync(new CommandDefinition(SqlUne, new { Id = id }, cancellationToken: ct));
        if (await lecture.ReadSingleOrDefaultAsync<Ligne>() is not { } l) return null;
        var images = await lecture.ReadAsync<LigneImage>();
        return new AnnonceEntiereDto(l.Id, l.Categorie, HeureMarche.Jour(Utc(l.PublieeLe!.Value)), l.Titre, l.Texte, l.Corps, l.TitreEn, l.TexteEn, l.CorpsEn,
            l.Source, l.LienSource, References(images), l.TitreId is { } titre ? new TitreAnnonceDto(titre, l.TitreNom!) : null);
    }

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

    private static List<ImageAnnonceRefDto> References(IEnumerable<LigneImage> images) => images.Select(i => new ImageAnnonceRefDto(i.Id, i.Legende)).ToList();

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
        public int NombreImages { get; init; }
        public bool Suite { get; init; }
        public string? Corps { get; init; }
        public string? CorpsEn { get; init; }
        public Guid? TitreId { get; init; }
        public string? TitreNom { get; init; }
    }

    private sealed class LigneImage
    {
        public Guid AnnonceId { get; init; }
        public Guid Id { get; init; }
        public string? Legende { get; init; }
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
