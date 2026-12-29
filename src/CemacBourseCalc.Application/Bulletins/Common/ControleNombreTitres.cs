using System.Globalization;
using CemacBourseCalc.Application.Bulletins.Interfaces;

namespace CemacBourseCalc.Application.Bulletins.Common;

/// <summary>
/// La sécurité contre une division oubliée : le nombre d'actions du bulletin est comparé à celui du site. S'il a
/// changé d'un coup, le cours affiché serait faux : l'import s'arrête. Une petite augmentation ne bloque pas.
/// </summary>
public static class ControleNombreTitres
{
    /// <summary>Probleme : la raison d'arrêter. Suspecte : la division à enregistrer. Appliquee : celle qui prendra effet.</summary>
    public sealed record Verdict(string? Probleme = null, int? Suspecte = null, int? Appliquee = null);

    private const decimal EcartNormal = 1.5m;
    private static readonly NumberFormatInfo Format = new() { NumberGroupSeparator = "\u00a0" };

    public static Verdict Verifier(TitreReference titre, long? nombreAuBulletin, DateOnly seance)
    {
        if (titre.NombreTitres is not { } surLeSite) return new();
        var division = titre.Division is { } d && d.DateEffet <= seance ? d : null;

        if (nombreAuBulletin is not { } nombre)
            return division is null
                ? new()
                : new($"La division par {division.Facteur} est prévue pour cette séance, mais le nombre d'actions est illisible dans ce bulletin : vérifiez-le, puis saisissez les cours à la main.");

        if (division is not null)
        {
            if (nombre == surLeSite * division.Facteur) return new(Appliquee: division.Facteur);
            return new(nombre == surLeSite
                ? $"La division par {division.Facteur} est prévue pour cette séance, mais le bulletin annonce encore {Nombre(nombre)} actions : corrigez la date d'effet."
                : $"Après la division par {division.Facteur}, le site attend {Nombre(surLeSite * division.Facteur)} actions ; le bulletin en annonce {Nombre(nombre)}.");
        }

        if (nombre == surLeSite) return new();
        if (nombre % surLeSite == 0)
        {
            var facteur = nombre / surLeSite;
            return new($"Le bulletin annonce {Nombre(nombre)} actions ; le site en a {Nombre(surLeSite)}, soit {facteur} fois moins. L'action a sans doute été divisée.",
                facteur <= Domain.Titres.Fractionnement.FacteurMaximum ? (int)facteur : null);
        }

        var rapport = (decimal)nombre / surLeSite;
        return rapport >= EcartNormal || rapport <= 1m / EcartNormal
            ? new($"Le bulletin annonce {Nombre(nombre)} actions ; le site en a {Nombre(surLeSite)}. Corrigez ce nombre dans Actions avant l'import.")
            : new();
    }

    private static string Nombre(long n) => n.ToString("#,0", Format);
}
