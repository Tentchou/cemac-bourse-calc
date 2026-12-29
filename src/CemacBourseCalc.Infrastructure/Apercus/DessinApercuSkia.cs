using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Apercus.Interfaces;
using SkiaSharp;

namespace CemacBourseCalc.Infrastructure.Apercus;

/// <summary>
/// L'image d'un lien partagé, comme dans maquettes/apercu-liens.html : un paysage du site sous un voile bleu, le logo, le
/// titre et quelques chiffres ; ou la photo de l'annonce, entière, à droite. Polices, paysages et drapeaux sont dans
/// l'assemblage (dossier Ressources) : rien ne dépend du serveur.
/// </summary>
public sealed class DessinApercuSkia : IDessinApercu, IDisposable
{
    public const int Largeur = 1200;
    public const int Hauteur = 630;

    private const float Marge = 60, Haut = 55, Bas = 53;
    private const float LargeurTexte = 860;
    private const float PhotoHauteur = 524, PhotoLargeur = 440, EcartPhoto = 50;
    private const int QualiteJpg = 86;

    private static readonly SKColor Blanc = SKColors.White, Doux = new(0xdc, 0xe6, 0xfb), Orange = new(0xff, 0xb8, 0x66);
    private static readonly SKSamplingOptions Lisse = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    // Le même choix que l'affiche de l'accueil (front/src/components/accueil/affiche/images.js).
    private static readonly Dictionary<string, string> PaysageParPays = new() { ["CM"] = "mont", ["CG"] = "fleuve", ["GQ"] = "ile", ["GA"] = "foret" };
    private static readonly Dictionary<string, string> PaysageParTitre = new() { ["CM0000010025"] = "palmeraie" }; // SOCAPALM
    private const string PaysageAnnonce = "palmeraie", PaysageParDefaut = "mont";

    private readonly SKTypeface _titre = Police("PlusJakartaSans-ExtraBold"), _texte = Police("Inter-Medium"), _fort = Police("Inter-SemiBold");

    public byte[] Dessiner(ImageApercu image, byte[]? photo)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Largeur, Hauteur, SKColorType.Rgba8888, SKAlphaType.Premul))
            ?? throw new InvalidOperationException("L'image de l'aperçu n'a pas pu être créée.");
        var toile = surface.Canvas;
        Fond(toile, Paysage(image));

        using var decodee = Decoder(photo);
        var finTexte = Marge + LargeurTexte;
        if (decodee is not null) finTexte = PoserPhoto(toile, decodee) - EcartPhoto;

        Marque(toile);
        Textes(toile, image, finTexte - Marge, decodee is null ? Largeur - 2 * Marge : finTexte - Marge);

        using var rendu = surface.Snapshot();
        using var jpg = rendu.Encode(SKEncodedImageFormat.Jpeg, QualiteJpg);
        return jpg.ToArray();
    }

    public void Dispose()
    {
        _titre.Dispose();
        _texte.Dispose();
        _fort.Dispose();
    }

    private static string Paysage(ImageApercu i) =>
        i.Pays is null ? PaysageAnnonce
        : i.Isin is not null && PaysageParTitre.TryGetValue(i.Isin, out var titre) ? titre
        : PaysageParPays.GetValueOrDefault(i.Pays, PaysageParDefaut);

    private static void Fond(SKCanvas toile, string paysage)
    {
        using var image = Image(paysage + ".webp") ?? throw new InvalidOperationException($"Paysage « {paysage} » absent.");
        // Toute la largeur, calée en bas : l'horizon reste visible.
        var h = (float)Largeur * image.Height / image.Width;
        toile.DrawImage(image, new SKRect(0, Hauteur - h, Largeur, Hauteur), Lisse);
        using var voile = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(Largeur, 0),
                [new SKColor(18, 32, 72, 240), new SKColor(20, 44, 112, 214), new SKColor(22, 54, 140, 107)], [0f, 0.46f, 1f], SKShaderTileMode.Clamp),
        };
        toile.DrawRect(0, 0, Largeur, Hauteur, voile);
    }

    /// <summary>La photo entière, à droite, aux coins arrondis. Rend son bord gauche.</summary>
    private static float PoserPhoto(SKCanvas toile, SKImage photo)
    {
        var echelle = Math.Min(PhotoLargeur / photo.Width, PhotoHauteur / photo.Height);
        var (l, h) = (photo.Width * echelle, photo.Height * echelle);
        var cadre = SKRect.Create(Largeur - Marge - l, (Hauteur - h) / 2, l, h);
        using var forme = new SKRoundRect(cadre, 20);
        using var ombre = new SKPaint { Color = new SKColor(6, 12, 30, 150), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) };
        toile.DrawRoundRect(SKRect.Create(cadre.Left, cadre.Top + 16, l, h), 20, 20, ombre);
        toile.Save();
        toile.ClipRoundRect(forme, SKClipOperation.Intersect, true);
        toile.DrawImage(photo, cadre, Lisse);
        toile.Restore();
        return cadre.Left;
    }

    private void Marque(SKCanvas toile)
    {
        // Le logo de favicon.svg (36 × 36), agrandi.
        const float taille = 55, k = taille / 36;
        using var p = new SKPaint { IsAntialias = true, Color = new SKColor(0x2f, 0x6f, 0xed) };
        toile.DrawRoundRect(Marge, Haut, taille, taille, 11 * k, 11 * k, p);
        foreach (var (x, y, h, couleur) in new[] { (9f, 19f, 8f, Blanc.WithAlpha(178)), (15.75f, 14f, 13f, Blanc.WithAlpha(217)), (22.5f, 9f, 18f, new SKColor(0xf0, 0x8a, 0x24)) })
        {
            p.Color = couleur;
            toile.DrawRoundRect(Marge + x * k, Haut + y * k, 4.5f * k, h * k, 2.25f * k, 2.25f * k, p);
        }
        Ligne(toile, "CEMAC Bourse Calc", Marge + taille + 17, Haut + 39, _titre, 32, Blanc, -0.01f);
    }

    /// <summary>Surtitre, titre, sous-titre et chiffres : le bloc se pose en bas s'il y a des chiffres, sinon au milieu de la place libre.</summary>
    private void Textes(SKCanvas toile, ImageApercu image, float largeur, float largeurSousTitre)
    {
        var aChiffres = image.Faits.Count > 0;
        var (lignes, taille) = Ajuster(image.Titre, largeur, aChiffres);
        var interligne = taille * 1.06f;
        var sous = image.SousTitre is { } s ? Couper(s, _texte, 32, 0, largeurSousTitre, 1) : [];

        var hauteur = 28 + 16 + lignes.Count * interligne + (sous.Count > 0 ? 50 : 0) + (aChiffres ? 34 + 78 : 0);
        const float sousLogo = Haut + 55;
        var y = aChiffres ? Hauteur - Bas - hauteur : sousLogo + (Hauteur - Bas - sousLogo - hauteur) / 2;

        var x = Marge;
        if (image.Pays is { } pays && Image(pays.ToLowerInvariant() + ".png") is { } drapeau)
        {
            using (drapeau)
            using (var forme = new SKRoundRect(SKRect.Create(Marge, y - 2, 43, 32), 5))
            {
                toile.Save();
                toile.ClipRoundRect(forme, SKClipOperation.Intersect, true);
                toile.DrawImage(drapeau, forme.Rect, Lisse);
                toile.Restore();
            }
            x += 57;
        }
        Ligne(toile, image.Surtitre, x, y + 24, _fort, 28, image.Pays is null ? Orange : Doux);
        y += 28 + 16;

        foreach (var ligne in lignes)
        {
            Ligne(toile, ligne, Marge, y + taille * 0.86f, _titre, taille, Blanc, Serre);
            y += interligne;
        }
        if (sous.Count > 0)
        {
            Ligne(toile, sous[0], Marge, y + 38, _texte, 32, new SKColor(0xe4, 0xec, 0xfb));
            y += 50;
        }

        y += 34;
        x = Marge;
        for (var i = 0; i < image.Faits.Count; i++)
        {
            var (libelle, valeur) = image.Faits[i];
            Ligne(toile, libelle, x, y + 20, _texte, 25, Doux);
            Ligne(toile, valeur, x, y + 70, _titre, 46, i == 0 ? Orange : Blanc, -0.02f);
            x += Math.Max(Mesurer(libelle, _texte, 25, 0), Mesurer(valeur, _titre, 46, -0.02f)) + 58;
        }
    }

    private const float Serre = -0.035f;

    /// <summary>La plus grande taille où le titre tient ; à la plus petite, la fin est coupée par « … ».</summary>
    private (IReadOnlyList<string> Lignes, float Taille) Ajuster(string titre, float largeur, bool aChiffres)
    {
        var maximum = aChiffres ? 2 : 4;
        foreach (var taille in aChiffres ? [77f, 68f, 60f, 52f] : new[] { 86f, 76f, 66f, 58f, 50f })
        {
            // Sur 3 lignes au plus tant que le titre est grand : au-delà il toucherait le logo.
            var lignes = Couper(titre, _titre, taille, Serre, largeur, taille > 58 ? Math.Min(maximum, 3) : maximum);
            if (!lignes[^1].EndsWith('…')) return (Equilibrer(titre, taille, largeur, lignes), taille);
            if (taille is 52f or 50f) return (lignes, taille);
        }
        throw new InvalidOperationException();
    }

    /// <summary>Même nombre de lignes, mais de longueurs proches : pas de mot seul à la fin.</summary>
    private IReadOnlyList<string> Equilibrer(string titre, float taille, float largeur, IReadOnlyList<string> lignes)
    {
        for (var l = largeur * 0.95f; lignes.Count > 1 && l > largeur * 0.4f; l -= largeur * 0.05f)
        {
            var essai = Couper(titre, _titre, taille, Serre, l, lignes.Count);
            if (essai[^1].EndsWith('…') || essai.Any(x => Mesurer(x, _titre, taille, Serre) > l)) break;
            lignes = essai;
        }
        return lignes;
    }

    private static List<string> Couper(string texte, SKTypeface police, float taille, float espacement, float largeur, int maximum)
    {
        var lignes = new List<string>();
        var mots = texte.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ligne = "";
        for (var i = 0; i < mots.Length; i++)
        {
            var suite = ligne.Length == 0 ? mots[i] : $"{ligne} {mots[i]}";
            if (ligne.Length == 0 || Mesurer(suite, police, taille, espacement) <= largeur)
            {
                ligne = suite;
                continue;
            }
            if (lignes.Count == maximum - 1) return [.. lignes, Abreger(suite, police, taille, espacement, largeur)];
            lignes.Add(ligne);
            ligne = mots[i];
        }
        // Un mot plus long que la ligne est coupé lui aussi.
        lignes.Add(Mesurer(ligne, police, taille, espacement) <= largeur ? ligne : Abreger(ligne, police, taille, espacement, largeur));
        return lignes;
    }

    private static string Abreger(string texte, SKTypeface police, float taille, float espacement, float largeur)
    {
        while (texte.Length > 1 && Mesurer(texte + "…", police, taille, espacement) > largeur) texte = texte[..^1].TrimEnd();
        return texte + "…";
    }

    private static float Mesurer(string texte, SKTypeface police, float taille, float espacement)
    {
        using var f = new SKFont(police, taille);
        return f.GetGlyphWidths(texte).Sum(l => l + espacement * taille);
    }

    /// <summary>Une ligne de texte, lettre par lettre : Skia ne connaît pas l'espacement des lettres.</summary>
    private static void Ligne(SKCanvas toile, string texte, float x, float y, SKTypeface police, float taille, SKColor couleur, float espacement = 0)
    {
        using var f = new SKFont(police, taille) { Subpixel = true, Edging = SKFontEdging.Antialias, Hinting = SKFontHinting.None };
        using var p = new SKPaint { Color = couleur, IsAntialias = true };
        var glyphes = f.GetGlyphs(texte);
        if (glyphes.Length == 0) return;
        var largeurs = f.GetGlyphWidths(texte);
        var positions = new SKPoint[glyphes.Length];
        for (var i = 0; i < glyphes.Length; i++)
        {
            positions[i] = new SKPoint(x, y);
            x += largeurs[i] + espacement * taille;
        }
        using var constructeur = new SKTextBlobBuilder();
        constructeur.AddPositionedRun(glyphes, f, positions);
        using var bloc = constructeur.Build();
        toile.DrawText(bloc, 0, 0, p);
    }

    /// <summary>Null si l'image est absente ou illisible : l'aperçu se fait alors sans elle.</summary>
    private static SKImage? Decoder(byte[]? contenu) => contenu is { Length: > 0 } ? SKImage.FromEncodedData(contenu) : null;

    private static SKImage? Image(string nom)
    {
        using var flux = Ressource(nom);
        if (flux is null) return null;
        using var donnees = SKData.Create(flux);
        return SKImage.FromEncodedData(donnees);
    }

    private static SKTypeface Police(string nom)
    {
        using var flux = Ressource(nom + ".ttf") ?? throw new InvalidOperationException($"Police « {nom} » absente.");
        using var donnees = SKData.Create(flux);
        return SKTypeface.FromData(donnees) ?? throw new InvalidOperationException($"Police « {nom} » illisible.");
    }

    private static Stream? Ressource(string nom) => typeof(DessinApercuSkia).Assembly.GetManifestResourceStream($"apercus/{nom}");
}
