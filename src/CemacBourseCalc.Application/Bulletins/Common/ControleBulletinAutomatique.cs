using CemacBourseCalc.Application.Bulletins.Dtos;

namespace CemacBourseCalc.Application.Bulletins.Common;

/// <summary>
/// La règle de l'import sans intervention : le bulletin doit être importable (aucune ligne illisible ou
/// inconnue, séance pas encore saisie), daté de la séance annoncée sur le site, et chaque coupon couru
/// publié doit être identique à notre calcul. Sinon, l'administrateur vérifie et valide lui-même.
/// </summary>
public static class ControleBulletinAutomatique
{
    /// <summary>null si tout est bon ; sinon la raison, en une phrase.</summary>
    public static string? Raison(BulletinAnalyseDto analyse, DateOnly seanceAnnoncee)
    {
        if (analyse.DateSeance != seanceAnnoncee)
            return $"Le PDF annoncé pour le {seanceAnnoncee:dd/MM/yyyy} porte la séance du {analyse.DateSeance:dd/MM/yyyy}.";
        if (analyse.CoursDejaEnregistres > 0) return "Cette séance a déjà des cours en base.";
        if (analyse.Anomalies.Count > 0) return $"{analyse.Anomalies.Count} ligne(s) illisible(s) dans le PDF.";
        var problemes = analyse.Lignes.Count(l => l.Probleme is not null);
        if (problemes > 0) return $"{problemes} titre(s) inconnu(s) ou de type différent.";
        if (!analyse.Importable) return "Le bulletin n'est pas importable.";
        var ecarts = analyse.Lignes.Count(l => l.Controle is { } c && (c.Erreur is not null || !c.Identique));
        return ecarts > 0 ? $"{ecarts} coupon(s) couru(s) publié(s) différent(s) de notre calcul." : null;
    }
}
