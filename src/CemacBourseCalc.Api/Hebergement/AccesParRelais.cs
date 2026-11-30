using System.Security.Cryptography;
using System.Text;
using CemacBourseCalc.Api.Securite;

namespace CemacBourseCalc.Api.Hebergement;

/// <summary>
/// En ligne, le site est sur Cloudflare Pages et relaie /api vers l'API (front/relais/relais.js).
/// Quand <c>Relais:Secret</c> est configuré, l'API refuse toute requête qui ne porte pas ce secret :
/// on ne peut pas l'appeler directement à son adresse d'hébergement pour contourner la limitation
/// des requêtes ou inventer son adresse IP. Sans secret configuré (en local), rien n'est filtré.
///
/// L'administration a son propre site (projet Pages protégé par Cloudflare Access), dont le relais porte
/// un autre secret, <c>Relais:SecretAdmin</c>. Quand il est configuré, /api/admin n'accepte que lui : le
/// secret du site public n'ouvre jamais l'administration. Le site de l'administration lit aussi les
/// routes publiques, donc son secret y est accepté.
/// </summary>
public sealed class AccesParRelais(RequestDelegate suivant, IConfiguration configuration)
{
    public const string Section = "Relais";

    /// <summary>Même nom que EN_TETE_SECRET dans front/relais/relais.js.</summary>
    public const string EnTete = "X-CBC-Relais";

    /// <summary>
    /// Contrôle de santé de l'hébergeur (Render l'appelle sans le secret) : répond « ok » sans rien
    /// lire ni révéler, et reste ouvert pour que le déploiement puisse vérifier que l'API a démarré.
    /// </summary>
    public const string CheminSante = "/sante";

    private readonly byte[]? _secret = Lire(configuration, "Secret");
    private readonly byte[]? _secretAdmin = Lire(configuration, "SecretAdmin");

    public async Task InvokeAsync(HttpContext contexte)
    {
        var chemin = contexte.Request.Path;
        if (_secret is null || chemin.Equals(CheminSante, StringComparison.OrdinalIgnoreCase))
        {
            await suivant(contexte);
            return;
        }

        var recu = contexte.Request.Headers[EnTete].ToString();
        var parAdmin = Egal(recu, _secretAdmin);
        var parPublic = Egal(recu, _secret);

        if (!parAdmin && !parPublic)
        {
            await Refuser(contexte, StatusCodes.Status403Forbidden, "Accès direct refusé.");
            return;
        }

        // Le site public n'atteint pas l'administration : elle n'existe pas pour lui.
        if (_secretAdmin is not null && !parAdmin
            && chemin.StartsWithSegments(SecuriteAdmin.CheminAdmin, StringComparison.OrdinalIgnoreCase))
        {
            await Refuser(contexte, StatusCodes.Status404NotFound, "Introuvable.");
            return;
        }

        await suivant(contexte);
    }

    private static byte[]? Lire(IConfiguration configuration, string cle) =>
        configuration.GetValue<string>($"{Section}:{cle}") is { Length: > 0 } s ? Encoding.UTF8.GetBytes(s) : null;

    private static Task Refuser(HttpContext contexte, int statut, string titre)
    {
        contexte.Response.StatusCode = statut;
        return Results.Problem(title: titre, statusCode: statut).ExecuteAsync(contexte);
    }

    /// <summary>Comparaison en temps constant : la durée ne révèle rien du secret.</summary>
    private static bool Egal(string recu, byte[]? attendu) =>
        attendu is not null && recu.Length > 0 && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(recu), attendu);
}
