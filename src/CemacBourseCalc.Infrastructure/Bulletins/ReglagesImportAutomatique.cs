using CemacBourseCalc.Application.Bulletins.Interfaces;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Bulletins;

/// <summary>La date du jour dans le fuseau configuré (UTC si le fuseau est inconnu) et le maximum par passage.</summary>
public sealed class ReglagesImportAutomatique(IOptions<OptionsImportAutomatique> options, TimeProvider horloge) : IReglagesImportAutomatique
{
    private readonly TimeZoneInfo _fuseau =
        TimeZoneInfo.TryFindSystemTimeZoneById(options.Value.FuseauHoraire, out var f) ? f : TimeZoneInfo.Utc;

    public DateOnly Aujourdhui() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(horloge.GetUtcNow(), _fuseau).DateTime);

    public int MaximumParPassage => options.Value.MaximumParPassage;
}
