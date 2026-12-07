using System.Globalization;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Calculs.Common;

/// <summary>Les taux de frais de bourse paramétrés (en %), lus ensemble.</summary>
public sealed record TauxFraisPlace(
    decimal CommissionSdb,
    decimal CommissionSdbMaximum,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal PartCosumaf,
    decimal CommissionBrVente);

/// <summary>
/// Lecture des taux de frais de la place, en une requête. Un taux absent ou illisible rend la simulation
/// indisponible avec un message clair, plutôt qu'un résultat faux.
/// </summary>
public static class FraisPlace
{
    public const decimal TauxMaximum = 100m;

    public const string MessageTauxAbsents =
        "Les taux des frais de bourse ne sont pas paramétrés : la simulation est indisponible pour le moment.";

    private static readonly string[] Cles =
    [
        ClesParametres.TauxCommissionSdb, ClesParametres.TauxCommissionSdbMaximum, ClesParametres.TauxTvaCommissionSdb,
        ClesParametres.TauxCommissionBvmac, ClesParametres.PartRetrocessionCosumaf, ClesParametres.TauxCommissionBrVente
    ];

    public static async Task<TauxFraisPlace?> LireAsync(ILectureCalculs lecture, CancellationToken ct)
    {
        var valeurs = await lecture.ParametresAsync(Cles, ct);
        var taux = new decimal[Cles.Length];
        for (var i = 0; i < Cles.Length; i++)
        {
            if (!valeurs.TryGetValue(Cles[i], out var brut)
                || !decimal.TryParse(brut, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out taux[i])
                || taux[i] > TauxMaximum)
                return null;
        }
        return new TauxFraisPlace(taux[0], taux[1], taux[2], taux[3], taux[4], taux[5]);
    }
}
