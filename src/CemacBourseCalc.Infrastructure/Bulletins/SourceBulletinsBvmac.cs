using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Common;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Bulletins;

/// <summary>
/// Le site de la BVMAC, en lecture : une requête pour la liste, une par PDF. Hôte vérifié (https seulement),
/// redirections refusées, PDF limité à la taille d'un dépôt manuel et gardé en mémoire (jamais sur disque).
/// </summary>
public sealed class SourceBulletinsBvmac : ISourceBulletins, IDisposable
{
    private readonly OptionsImportAutomatique _options;
    private readonly HttpClient _http;

    public SourceBulletinsBvmac(IOptions<OptionsImportAutomatique> options)
    {
        _options = options.Value;
        _http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(5, _options.DelaiSecondes)),
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(_options.AgentUtilisateur);
    }

    public async Task<Result<IReadOnlyList<BulletinPublie>>> ListerAsync(CancellationToken ct)
    {
        if (!Uri.TryCreate(_options.PageListe, UriKind.Absolute, out var page) || !Autorisee(page))
            return Result<IReadOnlyList<BulletinPublie>>.Echec("La page des bulletins n'est pas configurée (ImportAutomatique:PageListe).");
        try
        {
            using var reponse = await _http.GetAsync(page, ct);
            if (!reponse.IsSuccessStatusCode)
                return Result<IReadOnlyList<BulletinPublie>>.Echec($"Le site de la BVMAC a répondu {(int)reponse.StatusCode}.");
            var html = await reponse.Content.ReadAsStringAsync(ct);
            return Result<IReadOnlyList<BulletinPublie>>.Succes(ListeBulletinsBvmac.Lire(html, _options.HoteAutorise));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return Result<IReadOnlyList<BulletinPublie>>.Echec("Le site de la BVMAC ne répond pas.");
        }
    }

    public async Task<Result<byte[]>> TelechargerAsync(BulletinPublie bulletin, CancellationToken ct)
    {
        if (!Autorisee(bulletin.Adresse)) return Result<byte[]>.Echec("Adresse de PDF refusée : elle n'est pas sur le site de la BVMAC.");
        try
        {
            using var reponse = await _http.GetAsync(bulletin.Adresse, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!reponse.IsSuccessStatusCode) return Result<byte[]>.Echec($"Le PDF n'a pas pu être téléchargé ({(int)reponse.StatusCode}).");
            if (reponse.Content.Headers.ContentLength > AnalyserBulletinQuery.TailleMaximum)
                return Result<byte[]>.Echec("Le PDF dépasse 10 Mo : ce n'est pas un bulletin de la cote.");

            await using var flux = await reponse.Content.ReadAsStreamAsync(ct);
            using var memoire = new MemoryStream();
            var tampon = new byte[81920];
            int lus;
            while ((lus = await flux.ReadAsync(tampon, ct)) > 0)
            {
                if (memoire.Length + lus > AnalyserBulletinQuery.TailleMaximum)
                    return Result<byte[]>.Echec("Le PDF dépasse 10 Mo : ce n'est pas un bulletin de la cote.");
                memoire.Write(tampon, 0, lus);
            }
            return Result<byte[]>.Succes(memoire.ToArray());
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return Result<byte[]>.Echec("Le site de la BVMAC ne répond pas.");
        }
    }

    private bool Autorisee(Uri adresse) =>
        adresse.Scheme == Uri.UriSchemeHttps
        && !string.IsNullOrWhiteSpace(_options.HoteAutorise)
        && string.Equals(adresse.Host, _options.HoteAutorise, StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _http.Dispose();
}
