using System.Globalization;
using System.Text;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Titres.Dtos;

namespace CemacBourseCalc.Application.Assistant.Common;

/// <summary>Ce que la fiche affiche ; un calcul impossible (titre échu, sans cours, sans dividende) est null.</summary>
public sealed record ChiffresFiche(
    FicheTitreDto Fiche,
    IReadOnlyList<PointCoursDto> Historique,
    CalculCouponCouruDto? Couru = null,
    RendementObligationDto? Rendement = null,
    EcheancierDto? Echeancier = null,
    RendementDividendeDto? Dividende = null);

/// <summary>Les chiffres de la fiche ouverte, écrits pour Wouri (une ligne par sujet). Seulement ce que le visiteur voit.</summary>
public static class ContexteFiche
{
    /// <summary>L'historique affiché par défaut sur la fiche : un an.</summary>
    private const int MoisHistorique = 12;

    public static string Construire(ChiffresFiche c)
    {
        var f = c.Fiche;
        var t = new StringBuilder();
        t.AppendLine($"FICHE OUVERTE par le visiteur : {f.Nom} ({f.TypeTitre}, émetteur {f.Emetteur}, page /titres/{f.Id}). « ce titre », « l'acheter », « le prix » parlent de lui.");
        t.AppendLine($"Dernier cours {N(f.DernierCours)}{(f.Obligation is null ? " FCFA" : " % du capital restant")} le {D(f.DateDernierCours)} ; nominal d'origine {N(f.Nominal)} FCFA.");

        if (f.Obligation is { } o) t.AppendLine($"Taux {N(o.TauxFacial)} % {o.RegimeFiscal.ToLowerInvariant()} par an ; échéance {D(o.DateEcheance)}.");
        if (c.Couru is { } couru)
        {
            t.AppendLine($"Capital restant par titre {N(couru.NominalRestant)} FCFA. Prix d'un titre {N(couru.PrixPiedCouponParTitre)} FCFA, plus {N(couru.CouponCouruParTitre)} FCFA de coupon couru ({couru.Jours} jours depuis le {D(couru.DebutPeriode)}), soit {N(couru.PrixPleinCouponTotal)} FCFA hors frais.");
        }
        if (c.Couru is { } reste && f.Nominal > reste.NominalRestant)
            t.AppendLine($"Pourquoi le prix en FCFA est plus bas que le nominal d'origine : {N(f.Nominal - reste.NominalRestant)} FCFA par titre ont déjà été remboursés aux porteurs. Le cours en % s'applique au capital restant, pas au nominal d'origine. Ce n'est donc pas une baisse du marché.");
        if (c.Rendement is { } r) t.AppendLine($"Rendement actuariel {r.RendementActuariel.ToString("0.00", Point)} % par an jusqu'à l'échéance, hors frais.");
        foreach (var l in c.Echeancier?.Lignes ?? [])
            t.AppendLine($"Versement par titre le {D(l.DatePaiement)} : {N(l.CouponParTitre)} FCFA d'intérêts, {N(l.CapitalParTitre)} FCFA de capital.");

        if (f.Action is { } a) t.AppendLine($"Actions émises : {a.NombreTitres.ToString(Point)}.");
        if (c.Dividende is { } v) t.AppendLine($"Dividende brut {v.Exercice} : {N(v.DividendeBrut)} FCFA par action, soit {v.RendementBrut.ToString("0.00", Point)} % du dernier cours. C'est le passé, pas une promesse.");

        if (c.Historique.Count > 0)
        {
            var debut = c.Historique[^1].DateSeance.AddMonths(-MoisHistorique);
            var points = c.Historique.Where(p => p.DateSeance >= debut).ToList();
            t.AppendLine($"Depuis le {D(points[0].DateSeance)} : cours de {N(points[0].Cours)} à {N(points[^1].Cours)} ; {points.Count} séances, dont {points.Count(p => p.Volume > 0)} avec des échanges, {points.Sum(p => p.Volume ?? 0).ToString(Point)} titres échangés.");
        }
        return t.ToString();
    }

    private static readonly CultureInfo Point = CultureInfo.InvariantCulture;
    private static string N(decimal? v) => v?.ToString("0.##", Point) ?? "-";
    private static string D(DateOnly? d) => d?.ToString("yyyy-MM-dd", Point) ?? "-";
}
