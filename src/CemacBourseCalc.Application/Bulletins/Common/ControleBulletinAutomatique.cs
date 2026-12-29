using System.Globalization;
using CemacBourseCalc.Application.Bulletins.Dtos;

namespace CemacBourseCalc.Application.Bulletins.Common;

/// <summary>
/// La règle de l'import sans intervention : le bulletin doit être importable (aucune ligne illisible ou
/// inconnue, séance pas encore saisie), daté de la séance annoncée sur le site, et les coupons courus
/// publiés identiques à notre calcul. Quelques coupons différents (ImportAutomatique:MaximumCouponsDifferents)
/// n'empêchent pas l'import : les cours sont bien lus, l'écart est signalé. Au-delà, c'est peut-être une
/// erreur de lecture : l'administrateur vérifie et valide lui-même.
/// </summary>
public static class ControleBulletinAutomatique
{
    /// <summary>null si tout est bon ; sinon la raison, en une phrase.</summary>
    public static string? Raison(BulletinAnalyseDto analyse, DateOnly seanceAnnoncee, int maximumCouponsDifferents)
    {
        if (analyse.DateSeance != seanceAnnoncee)
            return $"Le PDF annoncé pour le {seanceAnnoncee:dd/MM/yyyy} porte la séance du {analyse.DateSeance:dd/MM/yyyy}.";
        if (analyse.CoursDejaEnregistres > 0) return "Cette séance a déjà des cours en base.";
        if (analyse.Anomalies.Count > 0) return $"{analyse.Anomalies.Count} ligne(s) illisible(s) dans le PDF.";
        if (analyse.Lignes.FirstOrDefault(l => l is { TitreId: not null, Probleme: not null }) is { } arret) return $"{arret.Nom} : {arret.Probleme}";
        var problemes = analyse.Lignes.Count(l => l.Probleme is not null);
        if (problemes > 0) return $"{problemes} titre(s) inconnu(s).";
        if (!analyse.Importable) return "Le bulletin n'est pas importable.";
        var ecarts = Ecarts(analyse).Count();
        return ecarts > Math.Max(0, maximumCouponsDifferents) ? $"{ecarts} coupon(s) couru(s) publié(s) différent(s) de notre calcul." : null;
    }

    /// <summary>Les coupons différents, titre par titre, en une phrase ; null s'il n'y en a pas.</summary>
    public static string? DetailEcarts(BulletinAnalyseDto analyse)
    {
        var details = Ecarts(analyse)
            .Select(l => $"{l.Nom} (BVMAC {Montant(l.Controle!.Publie)}, notre calcul {(l.Controle.Calcule is { } c ? Montant(c) : "impossible")})")
            .ToList();
        return details.Count == 0 ? null : $"Coupon couru différent : {string.Join(" ; ", details)}.";
    }

    private static IEnumerable<LigneBulletinDto> Ecarts(BulletinAnalyseDto analyse) =>
        analyse.Lignes.Where(l => l.Controle is { } c && (c.Erreur is not null || !c.Identique));

    private static string Montant(decimal valeur) => valeur.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
}
