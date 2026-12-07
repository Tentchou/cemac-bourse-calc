using System.Globalization;

namespace CemacBourseCalc.Infrastructure.Bulletins;

/// <summary>Les heures de passage de la récupération automatique, en heure locale d'un fuseau.</summary>
public static class HorairesPassage
{
    /// <summary>Le prochain horaire strictement après <paramref name="maintenant"/>, en UTC.</summary>
    public static DateTimeOffset Prochain(DateTimeOffset maintenant, IReadOnlyList<TimeOnly> horaires, TimeZoneInfo fuseau)
    {
        var local = TimeZoneInfo.ConvertTime(maintenant, fuseau);
        for (var jour = 0; jour <= 1; jour++)
        {
            var date = DateOnly.FromDateTime(local.DateTime).AddDays(jour);
            foreach (var h in horaires)
            {
                var candidat = date.ToDateTime(h);
                var utc = new DateTimeOffset(candidat, fuseau.GetUtcOffset(candidat));
                if (utc > maintenant) return utc.ToUniversalTime();
            }
        }
        throw new InvalidOperationException("Aucun horaire de passage.");
    }

    public static IReadOnlyList<TimeOnly> Lire(IEnumerable<string> textes) =>
        textes.Select(t => TimeOnly.TryParseExact(t, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var h) ? h : (TimeOnly?)null)
            .OfType<TimeOnly>()
            .Distinct()
            .Order()
            .ToList();
}
