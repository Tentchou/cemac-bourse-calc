using System.Net;
using System.Text;
using System.Text.Json;
using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using CemacBourseCalc.Infrastructure.Assistant;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Application.Tests;

/// <summary>Wouri avec Gemini, sans appel réel : un faux Google répond à la place de l'API.</summary>
public class WouriGeminiTests
{
    /// <summary>Rend les réponses prévues, dans l'ordre (la dernière se répète), et note chaque appel.</summary>
    private sealed class FauxGoogle(params (HttpStatusCode Statut, string Corps)[] reponses) : HttpMessageHandler
    {
        public List<string> Adresses { get; } = [];
        public HttpRequestMessage? Requete { get; private set; }
        public string? CorpsEnvoye { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            Requete = requete;
            CorpsEnvoye = await requete.Content!.ReadAsStringAsync(ct);
            var (statut, corps) = reponses[Math.Min(Adresses.Count, reponses.Length - 1)];
            Adresses.Add(requete.RequestUri!.AbsoluteUri);
            return new HttpResponseMessage(statut) { Content = new StringContent(corps, Encoding.UTF8, "application/json") };
        }
    }

    private static string Reponse(string texteJson, string fin = "STOP") => JsonSerializer.Serialize(new
    {
        candidates = new[] { new { content = new { parts = new[] { new { text = texteJson } }, role = "model" }, finishReason = fin } },
    });

    private static (WouriGemini Ia, FauxGoogle Google) Creer(HttpStatusCode statut, string corps) => Creer((statut, corps));

    private static (WouriGemini Ia, FauxGoogle Google) Creer(params (HttpStatusCode, string)[] reponses)
    {
        var google = new FauxGoogle(reponses);
        var options = Options.Create(new OptionsWouri
        {
            Gemini = new OptionsGemini { CleApi = "cle-de-test", Modele = "gemini-3.5-flash-lite", ModeleSecours = "gemini-3.1-flash-lite", PauseAvantNouvelEssaiMs = 0 },
        });
        return (new WouriGemini(options, NullLogger<WouriGemini>.Instance, google), google);
    }

    private static DemandeIa Demande(params EchangeWouriDto[] historique) =>
        new("fr", "TITRES ...\nDERNIÈRE SÉANCE : 2026-12-15", historique, "C'est quoi une obligation ?");

    [Fact]
    public async Task La_reponse_de_Gemini_donne_le_texte_et_les_liens()
    {
        var (ia, google) = Creer(HttpStatusCode.OK, Reponse("""{"texte":"Une obligation est un prêt.","liens":[{"libelle":"Je débute","chemin":"/debuter"}]}"""));

        var r = await ia.RepondreAsync(Demande(), CancellationToken.None);

        Assert.True(r.Reussi);
        Assert.Equal("Une obligation est un prêt.", r.Valeur!.Texte);
        Assert.Equal("/debuter", Assert.Single(r.Valeur.Liens).Chemin);
        Assert.EndsWith("models/gemini-3.5-flash-lite:generateContent", google.Requete!.RequestUri!.AbsoluteUri);
        Assert.Equal("cle-de-test", google.Requete.Headers.GetValues("x-goog-api-key").Single());
        Assert.DoesNotContain("cle-de-test", google.Requete.RequestUri.AbsoluteUri); // la clé n'est jamais dans l'adresse
        var consignes = JsonDocument.Parse(google.CorpsEnvoye!).RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString();
        Assert.Contains("Tu expliques, tu ne conseilles jamais", consignes);
        Assert.Contains("DERNIÈRE SÉANCE : 2026-12-15", consignes);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, 3)] // surchargé : encore une fois, puis le secours
    [InlineData(HttpStatusCode.TooManyRequests, 2)] // quota épuisé : directement le secours
    [InlineData(HttpStatusCode.Forbidden, 1)] // clé refusée : inutile d'insister
    public async Task Une_erreur_de_Google_rend_un_echec_apres_les_essais_utiles(HttpStatusCode statut, int appels)
    {
        var (ia, google) = Creer(statut, """{"error":{"message":"x"}}""");
        Assert.False((await ia.RepondreAsync(Demande(), CancellationToken.None)).Reussi);
        Assert.Equal(appels, google.Adresses.Count);
    }

    [Fact]
    public async Task Le_modele_de_secours_repond_quand_le_premier_est_surcharge()
    {
        var bonne = Reponse("""{"texte":"Réponse du secours.","liens":[]}""");
        var (ia, google) = Creer((HttpStatusCode.ServiceUnavailable, "{}"), (HttpStatusCode.ServiceUnavailable, "{}"), (HttpStatusCode.OK, bonne));

        var r = await ia.RepondreAsync(Demande(), CancellationToken.None);

        Assert.Equal("Réponse du secours.", r.Valeur!.Texte);
        Assert.Contains("gemini-3.5-flash-lite", google.Adresses[0]);
        Assert.Contains("gemini-3.5-flash-lite", google.Adresses[1]);
        Assert.Contains("gemini-3.1-flash-lite", google.Adresses[2]);
    }

    [Fact]
    public async Task Une_reponse_bloquee_n_est_pas_redemandee()
    {
        var (ia, google) = Creer(HttpStatusCode.OK, Reponse("""{"texte":"x","liens":[]}""", "SAFETY"));
        Assert.False((await ia.RepondreAsync(Demande(), CancellationToken.None)).Reussi);
        Assert.Single(google.Adresses);
    }

    [Theory]
    [InlineData("SAFETY", """{"texte":"x","liens":[]}""")]
    [InlineData("MAX_TOKENS", """{"texte":"coup""")]
    [InlineData("STOP", "pas du json")]
    [InlineData("STOP", """{"texte":"","liens":[]}""")]
    public async Task Une_reponse_bloquee_coupee_ou_illisible_rend_un_echec(string fin, string texte)
    {
        var (ia, _) = Creer(HttpStatusCode.OK, Reponse(texte, fin));
        Assert.False((await ia.RepondreAsync(Demande(), CancellationToken.None)).Reussi);
    }

    [Fact]
    public void Une_reponse_sans_candidat_est_illisible() =>
        Assert.Null(WouriGemini.Lire("""{"promptFeedback":{"blockReason":"SAFETY"}}"""));

    [Fact]
    public void Le_fil_alterne_et_commence_par_le_visiteur()
    {
        var demande = Demande(
            new EchangeWouriDto(LimitesWouri.RoleWouri, "orpheline"),
            new EchangeWouriDto(LimitesWouri.RoleVisiteur, "q1"),
            new EchangeWouriDto(LimitesWouri.RoleVisiteur, "q2"),
            new EchangeWouriDto(LimitesWouri.RoleWouri, "r2"));

        var fil = JsonSerializer.Serialize(WouriGemini.Fil(demande));

        Assert.Equal(
            """[{"role":"user","parts":[{"text":"q1\n\nq2"}]},{"role":"model","parts":[{"text":"r2"}]},{"role":"user","parts":[{"text":"C\u0027est quoi une obligation ?"}]}]""",
            fil);
    }

    [Fact]
    public void Les_consignes_suivent_la_langue_du_site()
    {
        Assert.Contains("Réponds en anglais simple", ConsignesWouri.Construire("en", "DONNÉES"));
        Assert.StartsWith("LANGUE : le visiteur lit le site en anglais", ConsignesWouri.Construire("en", "DONNÉES"));
        Assert.Contains("Réponds en français simple", ConsignesWouri.Construire("fr", "DONNÉES"));
    }
}
