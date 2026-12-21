using System.Globalization;
using System.Text;
using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Titres.Dtos;

namespace CemacBourseCalc.Application.Assistant.Common;

/// <summary>
/// Les données de l'appli données à Wouri avec chaque question : les titres cotés avec leur dernier cours, et la
/// dernière séance. Wouri répond à partir de ces chiffres seulement. Texte court (une ligne par titre).
/// </summary>
public static class ContexteWouri
{
    public static string Construire(IReadOnlyList<TitreResumeDto> titres, ResumeSeanceDto? seance)
    {
        var c = CultureInfo.InvariantCulture;
        var t = new StringBuilder();
        t.AppendLine("TITRES (nom | type | pays | dernier cours | date du cours | nominal | taux | échéance | page)");
        foreach (var x in titres.OrderBy(x => x.TypeTitre).ThenBy(x => x.Nom))
            t.AppendLine(string.Join(" | ",
                x.Nom, x.TypeTitre, x.Pays,
                x.DernierCours?.ToString(c) ?? "-",
                x.DateDernierCours?.ToString("yyyy-MM-dd", c) ?? "-",
                x.Nominal?.ToString(c) ?? "-",
                x.TauxFacial is { } taux ? taux.ToString(c) + " %" : "-",
                x.DateEcheance?.ToString("yyyy-MM-dd", c) ?? "-",
                $"/titres/{x.Id}"));

        if (seance is null)
        {
            t.AppendLine("DERNIÈRE SÉANCE : aucune.");
            return t.ToString();
        }

        t.AppendLine($"DERNIÈRE SÉANCE : {seance.DateSeance.ToString("yyyy-MM-dd", c)} (page /marche)");
        t.AppendLine($"Bulletin n° {seance.NumeroBulletin?.ToString(c) ?? "-"} ; indice {seance.Indice?.ToString(c) ?? "-"} ; variation {seance.VariationIndice?.ToString(c) ?? "-"} % ; transactions {seance.NombreTransactions?.ToString(c) ?? "-"}");
        t.AppendLine($"Montant actions {seance.MontantActions?.ToString(c) ?? "-"} FCFA ; montant obligations {seance.MontantObligations?.ToString(c) ?? "-"} FCFA ; hausses {seance.Hausses} ; baisses {seance.Baisses}");
        foreach (var m in seance.Mouvements)
            t.AppendLine($"Mouvement : {m.Nom} de {m.Avant.ToString(c)} à {m.Apres.ToString(c)} ({m.Variation.ToString(c)} %)");
        foreach (var e in seance.Echanges)
            t.AppendLine($"Échange : {e.Nom}, {e.Volume.ToString(c)} titres, {e.Montant?.ToString(c) ?? "-"} FCFA");
        return t.ToString();
    }
}
