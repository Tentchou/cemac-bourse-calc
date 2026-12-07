using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using CemacBourseCalc.Application.Bulletins.Dtos;

namespace CemacBourseCalc.Application.Bulletins.Common;

/// <summary>
/// Lit la page « Bulletin Officiel de la Cote (BOC) » du site de la BVMAC : chaque lien vers un PDF
/// est intitulé « BOC Séance de cotation du 04 décembre 2026 » (ou « du 1er décembre 2026 »).
/// La date vient de l'intitulé, jamais du nom du fichier : la BVMAC les nomme de façon irrégulière.
/// Seuls les liens https vers l'hôte autorisé sont gardés.
/// </summary>
public static partial class ListeBulletinsBvmac
{
    private static readonly string[] Mois =
        ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    [GeneratedRegex("""<a\b[^>]*\bhref\s*=\s*["']([^"']+\.pdf)["'][^>]*>(.*?)</a>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Lien();

    [GeneratedRegex(@"s[ée]ance\s+de\s+cotation\s+du\s+(\d{1,2})(?:er)?\s+(\p{L}+)\s+(\d{4})", RegexOptions.IgnoreCase)]
    private static partial Regex Intitule();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Balise();

    public static IReadOnlyList<BulletinPublie> Lire(string html, string hoteAutorise)
    {
        var trouves = new Dictionary<DateOnly, BulletinPublie>();
        foreach (Match lien in Lien().Matches(html))
        {
            if (!Uri.TryCreate(WebUtility.HtmlDecode(lien.Groups[1].Value), UriKind.Absolute, out var adresse)
                || adresse.Scheme != Uri.UriSchemeHttps
                || !string.Equals(adresse.Host, hoteAutorise, StringComparison.OrdinalIgnoreCase))
                continue;

            var texte = WebUtility.HtmlDecode(Balise().Replace(lien.Groups[2].Value, " "));
            var m = Intitule().Match(texte);
            if (!m.Success) continue;
            var mois = Array.FindIndex(Mois, x => string.Equals(x, Normaliser(m.Groups[2].Value), StringComparison.Ordinal)) + 1;
            if (mois == 0
                || !int.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, out var jour)
                || !int.TryParse(m.Groups[3].Value, CultureInfo.InvariantCulture, out var annee)
                || jour > DateTime.DaysInMonth(annee, mois))
                continue;

            var date = new DateOnly(annee, mois, jour);
            trouves.TryAdd(date, new BulletinPublie(date, adresse)); // le premier lien d'une séance l'emporte
        }
        return trouves.Values.OrderBy(b => b.DateSeance).ToList();
    }

    /// <summary>« Décembre », « decembre », « fevrier » : comparés à la forme accentuée en minuscules.</summary>
    private static string Normaliser(string mot)
    {
        var bas = mot.ToLowerInvariant();
        return bas switch
        {
            "fevrier" => "février",
            "aout" => "août",
            "decembre" => "décembre",
            _ => bas,
        };
    }
}
