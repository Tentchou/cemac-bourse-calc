using CemacBourseCalc.Application.Apercus.Interfaces;

namespace CemacBourseCalc.Infrastructure.Apercus;

/// <summary>
/// En mémoire, une seule instance. Au plus 60 images (environ 6 Mo) : la plus ancienne laisse sa place. Une image se dessine
/// à la fois, pour ne pas charger un petit serveur quand plusieurs liens partent ensemble.
/// </summary>
public sealed class MemoireApercus : IMemoireApercus, IDisposable
{
    public const int Maximum = 60;

    private readonly SemaphoreSlim _tour = new(1, 1);
    private readonly Dictionary<string, byte[]> _images = [];
    private readonly Queue<string> _ordre = new();

    public async Task<byte[]> LireOuDessinerAsync(string version, Func<Task<byte[]>> dessiner, CancellationToken ct)
    {
        await _tour.WaitAsync(ct);
        try
        {
            if (_images.TryGetValue(version, out var gardee)) return gardee;
            var image = await dessiner();
            if (_ordre.Count >= Maximum) _images.Remove(_ordre.Dequeue());
            _images[version] = image;
            _ordre.Enqueue(version);
            return image;
        }
        finally
        {
            _tour.Release();
        }
    }

    public void Dispose() => _tour.Dispose();
}
