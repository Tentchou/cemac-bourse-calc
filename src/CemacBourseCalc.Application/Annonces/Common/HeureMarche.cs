namespace CemacBourseCalc.Application.Annonces.Common;

/// <summary>Le jour à Douala (UTC+1 toute l'année) : le serveur est à l'heure UTC.</summary>
public static class HeureMarche
{
    public static DateOnly Jour(DateTimeOffset instant) => DateOnly.FromDateTime(instant.ToOffset(TimeSpan.FromHours(1)).DateTime);
}
