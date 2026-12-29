using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Apercus.Dtos;
using CemacBourseCalc.Application.Titres.Dtos;

namespace CemacBourseCalc.Application.Apercus.Common;

/// <summary>
/// Les textes d'un aperçu, en français (une messagerie ne dit pas la langue du lecteur). Aucun cours : une messagerie garde
/// l'image longtemps, un ancien prix tromperait. Seulement ce qui reste vrai : taux, échéance, dividende avec son année.
/// </summary>
public static partial class ComposerApercu
{
    public const int DescriptionMaximum = 200;

    /// <summary>À augmenter quand le dessin change : les messageries rechargent alors les images.</summary>
    private const string VersionDessin = "1";

    private const char Insecable = '\u00a0';
    private static readonly NumberFormatInfo Francais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = Insecable.ToString() };

    public static (ApercuDto Apercu, ImageApercu Image) Titre(FicheTitreDto f)
    {
        var faits = new List<FaitApercu>();
        string surtitre, description;
        if (f.Obligation is { } o)
        {
            surtitre = "Obligation";
            description = $"Obligation · {f.Emetteur} : coupon couru, prix, échéancier et rendement, calculés et expliqués.";
            faits.Add(new("Taux", $"{o.TauxFacial.ToString("0.00", Francais)}{Insecable}% {o.RegimeFiscal.ToLowerInvariant()}"));
            faits.Add(new("Échéance", Date(o.DateEcheance)));
            if (f.Nominal is { } nominal) faits.Add(new("Nominal", Fcfa(nominal)));
        }
        else
        {
            surtitre = "Action";
            description = $"{f.Emetteur} : cours, dividende et rendement, calculés et expliqués.";
            if (f.Action?.Dividendes is { Count: > 0 } dividendes)
            {
                var exercice = dividendes.Max(d => d.Exercice);
                faits.Add(new($"Dividende brut {exercice}", Fcfa(dividendes.Where(d => d.Exercice == exercice).Sum(d => d.Brut))));
            }
            faits.Add(new("Cotée à", "BVMAC"));
        }

        var nom = PourcentColle().Replace(f.Nom, $"$1{Insecable}%");
        // Le régime (« NET ») est déjà écrit avec le taux : le nom reste court sur l'image.
        var image = new ImageApercu(surtitre, f.Obligation is null ? nom : Regime().Replace(nom, " "), f.Emetteur, faits, f.Pays, f.Isin);
        return (new ApercuDto(nom, description, Empreinte(image, null)), image);
    }

    public static (ApercuDto Apercu, ImageApercu Image) Annonce(AnnonceEntiereDto a)
    {
        var photo = PhotoDe(a);
        var image = new ImageApercu($"Annonce · {Date(a.Date)}", a.Titre, photo is null ? $"Source : {a.Source}" : null, []);
        return (new ApercuDto(a.Titre, Raccourcir(a.Texte), Empreinte(image, photo)), image);
    }

    /// <summary>La première image de l'annonce.</summary>
    public static Guid? PhotoDe(AnnonceEntiereDto a) => a.Images.Count > 0 ? a.Images[0].Id : null;

    private static string Raccourcir(string texte)
    {
        var propre = Blancs().Replace(texte, " ").Trim();
        if (propre.Length <= DescriptionMaximum) return propre;
        var coupe = propre.LastIndexOf(' ', DescriptionMaximum - 1);
        return propre[..(coupe > 0 ? coupe : DescriptionMaximum - 1)].TrimEnd(',', ';', ':', '.', ' ') + "…";
    }

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static string Fcfa(decimal m) => $"{m.ToString("#,0.##", Francais)}{Insecable}FCFA";

    private static string Empreinte(ImageApercu image, Guid? photo) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{VersionDessin}|{JsonSerializer.Serialize(image)}|{photo}")))[..12];

    [GeneratedRegex(@"(\d)\s*%")]
    private static partial Regex PourcentColle();

    [GeneratedRegex(@"\s+(NET|BRUT)\s+")]
    private static partial Regex Regime();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Blancs();
}
