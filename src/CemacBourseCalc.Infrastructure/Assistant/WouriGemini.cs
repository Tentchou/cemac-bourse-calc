using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using CemacBourseCalc.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Assistant;

/// <summary>
/// Wouri avec l'IA de Google (API Gemini, offre gratuite). Une requête par question : les consignes et les données
/// du site en instruction système, le fil, puis la question. La réponse est demandée en JSON (texte + liens).
/// Tout échec (réseau, quota de Google atteint, réponse bloquée ou illisible) rend un Result en échec : la question
/// est alors rendue au visiteur. La clé n'est jamais écrite dans le journal.
/// </summary>
public sealed class WouriGemini : IAssistantIa
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // La forme imposée à la réponse : { texte, liens: [{ libelle, chemin }] }.
    private static readonly object SchemaReponse = new
    {
        type = "OBJECT",
        properties = new
        {
            texte = new { type = "STRING" },
            liens = new
            {
                type = "ARRAY",
                items = new
                {
                    type = "OBJECT",
                    properties = new { libelle = new { type = "STRING" }, chemin = new { type = "STRING" } },
                    required = new[] { "libelle", "chemin" },
                },
            },
        },
        required = new[] { "texte", "liens" },
    };

    private readonly OptionsGemini _options;
    private readonly HttpClient _http;
    private readonly ILogger<WouriGemini> _journal;

    public WouriGemini(IOptions<OptionsWouri> options, ILogger<WouriGemini> journal)
        : this(options, journal, new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) }) { }

    /// <summary>Pour les tests : un gestionnaire HTTP qui simule Google.</summary>
    public WouriGemini(IOptions<OptionsWouri> options, ILogger<WouriGemini> journal, HttpMessageHandler gestionnaire)
    {
        _options = options.Value.Gemini;
        _journal = journal;
        _http = new HttpClient(gestionnaire)
        {
            BaseAddress = new Uri(_options.AdresseApi),
            Timeout = TimeSpan.FromSeconds(Math.Max(5, _options.DelaiSecondes)),
        };
        _http.DefaultRequestHeaders.Add("x-goog-api-key", _options.CleApi);
    }

    public async Task<Result<ReponseIa>> RepondreAsync(DemandeIa demande, CancellationToken ct)
    {
        var contenus = Fil(demande);

        var corps = new
        {
            systemInstruction = new { parts = new[] { new { text = ConsignesWouri.Construire(demande.Langue, demande.Contexte) } } },
            contents = contenus,
            generationConfig = new
            {
                temperature = 0.3,
                maxOutputTokens = _options.JetonsMaximum,
                responseMimeType = "application/json",
                responseSchema = SchemaReponse,
            },
        };

        // Le modèle principal, encore une fois après une courte pause s'il est surchargé, puis le modèle de secours.
        var essais = new List<string> { _options.Modele, _options.Modele };
        if (!string.IsNullOrWhiteSpace(_options.ModeleSecours)) essais.Add(_options.ModeleSecours);

        for (var i = 0; i < essais.Count; i++)
        {
            var (resultat, statut) = await EssayerAsync(essais[i], corps, ct);
            if (resultat is not null) return resultat;

            var dernier = i == essais.Count - 1;
            if (dernier) break;
            if (statut is HttpStatusCode.TooManyRequests)
            {
                // Quota épuisé : réessayer le même modèle ne sert à rien, on passe au secours.
                if (essais[i] == essais[i + 1]) i++;
                continue;
            }
            if (statut is not (HttpStatusCode.ServiceUnavailable or HttpStatusCode.InternalServerError or null)) break;
            if (essais[i] == essais[i + 1]) await Task.Delay(Math.Max(0, _options.PauseAvantNouvelEssaiMs), ct);
        }
        return Result<ReponseIa>.Echec("Gemini indisponible.");
    }

    /// <summary>
    /// Un appel à un modèle. Rend la réponse (succès, ou échec définitif : réponse bloquée ou illisible), ou null et le
    /// statut HTTP (null : réseau) quand un autre essai peut réussir.
    /// </summary>
    private async Task<(Result<ReponseIa>? Resultat, HttpStatusCode? Statut)> EssayerAsync(string modele, object corps, CancellationToken ct)
    {
        HttpResponseMessage reponse;
        try
        {
            reponse = await _http.PostAsJsonAsync($"models/{modele}:generateContent", corps, Json, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _journal.LogWarning("Wouri : {Modele} injoignable ({Erreur}).", modele, e.GetType().Name);
            return (null, null);
        }

        using (reponse)
        {
            if (!reponse.IsSuccessStatusCode)
            {
                // 429 : quota gratuit atteint ; 503 : modèle surchargé.
                _journal.LogWarning("Wouri : {Modele} a répondu {Statut}.", modele, (int)reponse.StatusCode);
                return (null, reponse.StatusCode);
            }
            var lue = Lire(await reponse.Content.ReadAsStringAsync(ct));
            if (lue is null)
            {
                _journal.LogWarning("Wouri : réponse de {Modele} vide, bloquée ou illisible.", modele);
                return (Result<ReponseIa>.Echec("Réponse de Gemini illisible."), reponse.StatusCode);
            }
            return (Result<ReponseIa>.Succes(lue), reponse.StatusCode);
        }
    }

    /// <summary>
    /// Le fil envoyé à Gemini : les échanges puis la question, en tours alternés « user » / « model » qui commencent
    /// par « user » (deux messages de suite du même côté, après une réponse manquée, sont réunis).
    /// </summary>
    public static object[] Fil(DemandeIa demande)
    {
        var tours = new List<(string Role, string Texte)>();
        foreach (var (role, texte) in demande.Historique
                     .Select(e => (e.Role == LimitesWouri.RoleWouri ? "model" : "user", e.Texte))
                     .Append(("user", demande.Question)))
        {
            if (tours.Count == 0 && role == "model") continue;
            if (tours.Count > 0 && tours[^1].Role == role) tours[^1] = (role, tours[^1].Texte + "\n\n" + texte);
            else tours.Add((role, texte));
        }
        return tours.Select(t => (object)new { role = t.Role, parts = new[] { new { text = t.Texte } } }).ToArray();
    }

    /// <summary>
    /// La réponse de Gemini : le premier candidat, terminé normalement (STOP), dont le texte (hors pensées) est le JSON
    /// demandé. null si la réponse est bloquée, coupée ou ne suit pas la forme.
    /// </summary>
    public static ReponseIa? Lire(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidats) || candidats.GetArrayLength() == 0) return null;
            var candidat = candidats[0];
            if (!candidat.TryGetProperty("finishReason", out var fin) || fin.GetString() != "STOP") return null;
            if (!candidat.TryGetProperty("content", out var contenu) || !contenu.TryGetProperty("parts", out var parts)) return null;

            var texte = string.Concat(parts.EnumerateArray()
                .Where(p => !(p.TryGetProperty("thought", out var pensee) && pensee.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : null));
            if (string.IsNullOrWhiteSpace(texte)) return null;

            var reponse = JsonSerializer.Deserialize<ReponseJson>(texte, Json);
            if (string.IsNullOrWhiteSpace(reponse?.Texte)) return null;
            var liens = (reponse.Liens ?? [])
                .Where(l => !string.IsNullOrWhiteSpace(l.Libelle) && !string.IsNullOrWhiteSpace(l.Chemin))
                .Select(l => new LienWouriDto(l.Libelle!.Trim(), l.Chemin!.Trim()))
                .ToList();
            return new ReponseIa(reponse.Texte.Trim(), liens);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ReponseJson(string? Texte, List<LienJson>? Liens);

    private sealed record LienJson(string? Libelle, string? Chemin);
}
