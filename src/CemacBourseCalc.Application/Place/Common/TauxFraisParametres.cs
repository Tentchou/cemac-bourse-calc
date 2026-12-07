using System.Globalization;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Place.Common;

/// <summary>Les six taux de frais de bourse de la table parametre, leur ordre d'affichage et leur écriture en base.</summary>
public static class TauxFraisParametres
{
    public static readonly string[] Cles =
    [
        ClesParametres.TauxCommissionSdb, ClesParametres.TauxCommissionSdbMaximum, ClesParametres.TauxTvaCommissionSdb,
        ClesParametres.TauxCommissionBvmac, ClesParametres.PartRetrocessionCosumaf, ClesParametres.TauxCommissionBrVente
    ];

    /// <summary>Le libellé d'origine d'une clé (celui créé par la migration).</summary>
    public static string Libelle(string cle) => ClesParametres.ValeursInitiales.First(p => p.Cle == cle).Libelle;

    /// <summary>Valeur en base : point décimal, au moins deux décimales (0.30, 19.25, 10.00).</summary>
    public static string EnTexte(decimal valeur) => valeur.ToString("0.00##", CultureInfo.InvariantCulture);

    public static decimal? Lire(string? texte) =>
        decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? v : null;
}
