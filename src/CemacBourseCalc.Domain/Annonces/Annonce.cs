using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Annonces;

/// <summary>De quoi parle l'annonce : le tri des pilules de la page publique.</summary>
public enum CategorieAnnonce { Marche, Paiement, Societe, Institution, Info }

/// <summary>Un brouillon n'est vu que dans l'administration.</summary>
public enum StatutAnnonce { Brouillon, Publiee }

/// <summary>
/// Ce que l'administrateur écrit. Texte : le résumé, montré dans la liste. Corps : la suite, facultative, lue sur la
/// page de l'annonce. L'anglais est facultatif : sans lui, le visiteur anglais lit le français. TitreId : le titre
/// coté dont parle l'annonce, facultatif.
/// </summary>
public sealed record ContenuAnnonce(
    CategorieAnnonce Categorie, string Titre, string Texte, string? Corps, string? TitreEn, string? TexteEn, string? CorpsEn,
    string Source, string? LienSource, Guid? TitreId, bool ALaUne);

/// <summary>
/// Une annonce écrite dans l'administration : une nouvelle de la finance dans la zone CEMAC, avec sa source. Les
/// annonces automatiques (séance, paiements, nouveau titre) ne sont pas ici : elles se calculent.
/// </summary>
public sealed class Annonce
{
    public const int TitreMaximum = 120;
    public const int TexteMaximum = 300;
    public const int CorpsMaximum = 12_000;
    public const int ImagesMaximum = 5;
    public const int SourceMaximum = 120;
    public const int LienMaximum = 500;

    public Guid Id { get; private set; }
    public CategorieAnnonce Categorie { get; private set; }
    public string Titre { get; private set; } = null!;
    public string Texte { get; private set; } = null!;

    /// <summary>
    /// La suite, en texte simple : « ## » ouvre un intertitre, « - » une ligne de liste, « | a | b | » une ligne de
    /// tableau, « [image 2] » place une image. Le site la met en forme ; aucune balise HTML n'est lue.
    /// </summary>
    public string? Corps { get; private set; }

    public string? TitreEn { get; private set; }
    public string? TexteEn { get; private set; }
    public string? CorpsEn { get; private set; }
    public string Source { get; private set; } = null!;
    public string? LienSource { get; private set; }
    public Guid? TitreId { get; private set; }
    public bool ALaUne { get; private set; }
    public StatutAnnonce Statut { get; private set; }

    /// <summary>La première publication ; gardée ensuite, même si l'annonce repasse en brouillon.</summary>
    public DateTimeOffset? PublieeLe { get; private set; }

    public Guid ModifieeParId { get; private set; }
    public DateTimeOffset ModifieeLe { get; private set; }

    private readonly List<ImageAnnonce> _images = [];

    /// <summary>Cinq au plus, dans l'ordre ; la première illustre l'annonce dans la liste.</summary>
    public IReadOnlyList<ImageAnnonce> Images => _images.OrderBy(i => i.Ordre).ToList();

    private Annonce() { } // EF Core

    public Annonce(ContenuAnnonce contenu, bool publier, Guid auteurId, DateTimeOffset maintenant)
    {
        Id = Identifiant.Nouveau();
        Modifier(contenu, publier, auteurId, maintenant);
    }

    public void Modifier(ContenuAnnonce c, bool publier, Guid auteurId, DateTimeOffset maintenant)
    {
        if (auteurId == Guid.Empty) throw new DomainException("L'auteur de l'annonce est obligatoire.");

        Categorie = c.Categorie;
        Titre = Obligatoire(c.Titre, TitreMaximum, "Le titre");
        Texte = Obligatoire(c.Texte, TexteMaximum, "Le texte");
        Corps = Facultatif(c.Corps, CorpsMaximum, "La suite");
        TitreEn = Facultatif(c.TitreEn, TitreMaximum, "Le titre en anglais");
        TexteEn = Facultatif(c.TexteEn, TexteMaximum, "Le texte en anglais");
        if (TitreEn is null != TexteEn is null)
            throw new DomainException("En anglais, écrivez le titre et le texte, ou aucun des deux.");
        CorpsEn = Facultatif(c.CorpsEn, CorpsMaximum, "La suite en anglais");
        if (CorpsEn is not null && TitreEn is null)
            throw new DomainException("En anglais, la suite demande aussi le titre et le texte.");
        Source = Obligatoire(c.Source, SourceMaximum, "La source");
        LienSource = Lien(c.LienSource);
        TitreId = c.TitreId;
        ALaUne = c.ALaUne;

        Statut = publier ? StatutAnnonce.Publiee : StatutAnnonce.Brouillon;
        ModifieeParId = auteurId;
        ModifieeLe = Horodatage.EnUtc(maintenant);
        if (publier) PublieeLe ??= ModifieeLe;
    }

    /// <summary>Les images voulues, dans l'ordre voulu : celles qui n'y sont plus sont retirées.</summary>
    public void DefinirImages(IReadOnlyList<ImageAnnonce> images)
    {
        if (images.Count > ImagesMaximum) throw new DomainException($"Une annonce porte {ImagesMaximum} images au plus.");
        if (images.Distinct().Count() != images.Count) throw new DomainException("La même image est donnée deux fois.");
        _images.RemoveAll(i => !images.Contains(i));
        for (var rang = 0; rang < images.Count; rang++)
        {
            images[rang].Placer(rang);
            if (!_images.Contains(images[rang])) _images.Add(images[rang]);
        }
    }

    /// <summary>Seule une adresse web complète est gardée : jamais « javascript: » ni un chemin.</summary>
    public static bool LienValide(string? lien) =>
        Uri.TryCreate(lien?.Trim(), UriKind.Absolute, out var adresse) && adresse.Scheme is "https" or "http" && lien!.Trim().Length <= LienMaximum;

    private static string? Lien(string? lien)
    {
        if (string.IsNullOrWhiteSpace(lien)) return null;
        if (!LienValide(lien)) throw new DomainException("Le lien de la source doit être une adresse complète (https://…).");
        return lien.Trim();
    }

    private static string Obligatoire(string? valeur, int maximum, string nom) =>
        Facultatif(valeur, maximum, nom) ?? throw new DomainException($"{nom} est obligatoire.");

    private static string? Facultatif(string? valeur, int maximum, string nom)
    {
        if (string.IsNullOrWhiteSpace(valeur)) return null;
        var net = valeur.Trim();
        return net.Length <= maximum ? net : throw new DomainException($"{nom} dépasse {maximum} caractères.");
    }
}
