using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;

namespace CemacBourseCalc.Infrastructure.Annonces;

/// <summary>
/// En mémoire, une seule instance pour toute l'API (qui n'a qu'un serveur). Une séance importée apparaît donc au
/// plus tard dix minutes après.
/// </summary>
public sealed class MemoireAnnonces(TimeProvider horloge) : IMemoireAnnonces
{
    public static readonly TimeSpan Duree = TimeSpan.FromMinutes(10);

    private readonly Lock _verrou = new();
    private (DateOnly Jour, DateTimeOffset Fin, AnnoncesDto Annonces)? _gardees;
    private long _version;

    public long Version { get { lock (_verrou) return _version; } }

    public AnnoncesDto? Lire(DateOnly jour)
    {
        lock (_verrou) return _gardees is { } g && g.Jour == jour && horloge.GetUtcNow() < g.Fin ? g.Annonces : null;
    }

    public void Garder(DateOnly jour, AnnoncesDto annonces, long version)
    {
        lock (_verrou)
            if (version == _version) _gardees = (jour, horloge.GetUtcNow() + Duree, annonces);
    }

    public void Vider()
    {
        lock (_verrou)
        {
            _version++;
            _gardees = null;
        }
    }
}
