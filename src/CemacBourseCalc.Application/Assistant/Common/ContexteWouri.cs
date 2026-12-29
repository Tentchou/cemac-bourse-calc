using System.Globalization;
using System.Text;
using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Titres.Dtos;
using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Application.Assistant.Common;

/// <summary>
/// Les données de l'appli données à Wouri avec chaque question : les titres cotés avec leur dernier cours, et la
/// dernière séance. Wouri répond à partir de ces chiffres seulement. Texte court (une ligne par titre).
/// </summary>
public static class ContexteWouri
{
    public static string Construire(IReadOnlyList<TitreResumeDto> titres, ResumeSeanceDto? seance)
    {
        var c = new NumberFormatInfo { NumberDecimalSeparator = ".", NumberGroupSeparator = "" };
        var d = CultureInfo.InvariantCulture;
        var t = new StringBuilder();
        t.AppendLine("TITRES (nom | type | pays | dernier cours | date du cours | nominal | taux | échéance | remboursement | page)");
        foreach (var x in titres.OrderBy(x => x.TypeTitre).ThenBy(x => x.Nom))
            t.AppendLine(string.Join(" | ",
                x.Nom, x.TypeTitre, x.Pays,
                x.DernierCours?.ToString("0.####", c) ?? "-",
                x.DateDernierCours?.ToString("yyyy-MM-dd", d) ?? "-",
                x.Nominal?.ToString("0.####", c) ?? "-",
                x.TauxFacial is { } taux ? taux.ToString("0.####", c) + " %" : "-",
                x.DateEcheance?.ToString("yyyy-MM-dd", d) ?? "-",
                Remboursement(x),
                $"/titres/{x.Id}"));

        foreach (var x in titres)
            foreach (var f in x.Fractionnements ?? [])
                t.AppendLine($"DIVISION : {x.Nom}, 1 ancienne action = {f.Facteur} nouvelles depuis le {f.DateEffet.ToString("yyyy-MM-dd", d)}. La valeur totale n'a pas changé.");

        if (seance is null)
        {
            t.AppendLine("DERNIÈRE SÉANCE : aucune.");
            return t.ToString();
        }

        t.AppendLine($"DERNIÈRE SÉANCE : {seance.DateSeance.ToString("yyyy-MM-dd", d)} (page /marche)");
        t.AppendLine($"Bulletin n° {seance.NumeroBulletin?.ToString("0.####", c) ?? "-"} ; indice {seance.Indice?.ToString("0.####", c) ?? "-"} ; variation {seance.VariationIndice?.ToString("0.####", c) ?? "-"} % ; transactions {seance.NombreTransactions?.ToString("0.####", c) ?? "-"}");
        t.AppendLine($"Montant actions {seance.MontantActions?.ToString("0.####", c) ?? "-"} FCFA ; montant obligations {seance.MontantObligations?.ToString("0.####", c) ?? "-"} FCFA ; hausses {seance.Hausses} ; baisses {seance.Baisses}");
        foreach (var m in seance.Mouvements)
            t.AppendLine($"Mouvement : {m.Nom} de {m.Avant.ToString("0.####", c)} à {m.Apres.ToString("0.####", c)} ({m.Variation.ToString("0.####", c)} %)");
        foreach (var v in seance.Divisions ?? [])
            t.AppendLine($"Division : {v.Nom}, divisée par {v.Facteur} (ni hausse ni baisse)");
        foreach (var e in seance.Echanges)
            t.AppendLine($"Échange : {e.Nom}, {e.Volume.ToString("0.####", c)} titres, {e.Montant?.ToString("0.####", c) ?? "-"} FCFA");
        return t.ToString();
    }

    private static string Remboursement(TitreResumeDto x) => (x.ModeRemboursement, x.DiffereMois) switch
    {
        (nameof(ModeRemboursement.InFine), _) => "in fine",
        (nameof(ModeRemboursement.AmortissementConstant), > 0 and var mois) => $"amortissable, différé {mois} mois",
        (nameof(ModeRemboursement.AmortissementConstant), _) => "amortissable, sans différé",
        _ => "-",
    };
}
