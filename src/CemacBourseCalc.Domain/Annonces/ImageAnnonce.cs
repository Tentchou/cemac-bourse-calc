using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Annonces;

/// <summary>
/// Une image d'une annonce, dans sa propre table : lire la liste des annonces ne charge jamais les images. Une image
/// remplacée reçoit un nouvel identifiant, donc une nouvelle adresse. Le type est reconnu à ses premiers octets,
/// jamais au nom du fichier ; un SVG (qui peut contenir un script) est refusé.
/// </summary>
public sealed class ImageAnnonce
{
    /// <summary>1 Mo : le navigateur réduit l'image avant l'envoi (1 200 px au plus), elle pèse bien moins.</summary>
    public const int TailleMaximum = 1_000_000;

    public const int LegendeMaximum = 160;

    public Guid Id { get; private set; }
    public Guid AnnonceId { get; private set; }
    public string TypeMime { get; private set; } = null!;
    public byte[] Contenu { get; private set; } = null!;

    /// <summary>Sa place dans l'annonce, à partir de 0.</summary>
    public int Ordre { get; private set; }

    /// <summary>Ce que montre l'image, écrit dessous ; facultatif.</summary>
    public string? Legende { get; private set; }

    private ImageAnnonce() { } // EF Core

    public ImageAnnonce(Guid annonceId, byte[] contenu, string? legende = null)
    {
        if (annonceId == Guid.Empty) throw new DomainException("L'annonce de l'image est obligatoire.");
        if (contenu.Length > TailleMaximum) throw new DomainException("L'image dépasse 1 Mo.");
        Id = Identifiant.Nouveau();
        AnnonceId = annonceId;
        TypeMime = Reconnaitre(contenu) ?? throw new DomainException("L'image doit être un JPG, un PNG ou un WebP.");
        Contenu = contenu;
        Legender(legende);
    }

    public void Legender(string? legende)
    {
        var net = string.IsNullOrWhiteSpace(legende) ? null : legende.Trim();
        if (net?.Length > LegendeMaximum) throw new DomainException($"La légende dépasse {LegendeMaximum} caractères.");
        Legende = net;
    }

    internal void Placer(int ordre) => Ordre = ordre;

    /// <summary>Le type d'après la signature du fichier, ou null si ce n'est pas une image acceptée.</summary>
    public static string? Reconnaitre(ReadOnlySpan<byte> c)
    {
        if (c.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (c.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (c.Length >= 12 && c.StartsWith("RIFF"u8) && c[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
