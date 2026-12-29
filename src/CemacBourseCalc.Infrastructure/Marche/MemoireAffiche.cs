using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Marche.Interfaces;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Marche;

/// <summary>En mémoire, une seule instance pour toute l'API (qui n'a qu'un serveur).</summary>
public sealed class MemoireAffiche(TimeProvider horloge, IOptions<OptionsAffiche> options) : IMemoireAffiche
{
    private sealed record Garde(DateTimeOffset Fin, IReadOnlyList<AfficheTitreDto> Titres);

    private volatile Garde? _garde;

    public IReadOnlyList<AfficheTitreDto>? Lire() => _garde is { } g && horloge.GetUtcNow() < g.Fin ? g.Titres : null;

    public void Garder(IReadOnlyList<AfficheTitreDto> titres) =>
        _garde = new Garde(horloge.GetUtcNow().AddMinutes(options.Value.MemoireMinutes), titres);
}
