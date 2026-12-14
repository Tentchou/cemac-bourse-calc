using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;
using CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletinPublie;
using CemacBourseCalc.Application.Bulletins.Queries.ObtenirEtatImportAutomatique;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers.Admin;

/// <summary>Le bulletin officiel de la cote : lecture du PDF et aperçu, avant l'import des cours.</summary>
[Route("api/admin/bulletins")]
[Authorize(Policy = SecuriteAdmin.PolitiqueSaisie)]
public sealed class BulletinsAdminController(ISender mediator) : ControleurAdmin
{
    /// <summary>Marge pour l'enveloppe multipart autour du fichier.</summary>
    private const long TailleRequeteMaximum = AnalyserBulletinQuery.TailleMaximum + 64 * 1024;

    /// <summary>
    /// POST api/admin/bulletins/analyse (multipart, champ « fichier ») — lit le PDF et rend l'aperçu.
    /// Rien n'est enregistré : l'import se fait ensuite par api/admin/bulletins/enregistrer.
    /// </summary>
    [HttpPost("analyse")]
    [RequestSizeLimit(TailleRequeteMaximum)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMaximum)]
    public async Task<ActionResult<BulletinAnalyseDto>> Analyser(IFormFile? fichier, CancellationToken ct)
    {
        if (fichier is null || fichier.Length == 0)
            return Problem(title: "Choisissez le fichier PDF du bulletin.", statusCode: StatusCodes.Status400BadRequest);
        if (fichier.Length > AnalyserBulletinQuery.TailleMaximum)
            return Problem(title: "Le fichier dépasse 10 Mo : ce n'est pas un bulletin de la cote.", statusCode: StatusCodes.Status400BadRequest);

        // En mémoire seulement (10 Mo au plus) : le fichier n'est jamais écrit sur le disque du serveur.
        using var memoire = new MemoryStream((int)fichier.Length);
        await fichier.CopyToAsync(memoire, ct);

        var resultat = await mediator.Send(new AnalyserBulletinQuery(memoire.ToArray()), ct);
        return resultat.Reussi
            ? Ok(resultat.Valeur)
            : Problem(title: resultat.Message, statusCode: StatusCodes.Status400BadRequest);
    }

    /// <summary>GET api/admin/bulletins/automatique — le compte rendu du dernier passage automatique (204 : aucun).</summary>
    [HttpGet("automatique")]
    public async Task<ActionResult<RapportImportAutomatiqueDto>> EtatAutomatique(CancellationToken ct) =>
        await mediator.Send(new ObtenirEtatImportAutomatiqueQuery(), ct) is { } rapport ? Ok(rapport) : NoContent();

    /// <summary>
    /// POST api/admin/bulletins/automatique/lancer — un passage tout de suite, sans attendre l'heure : les séances
    /// publiées après la dernière en base, importées au nom de l'administrateur connecté (mêmes règles).
    /// </summary>
    /// <summary>
    /// POST api/admin/bulletins/enregistrer — enregistre un aperçu validé : les actions nouvellement cotées
    /// (et leur émetteur s'il manque), puis tous les cours de la séance. Tout ou rien : 200, ou 422 avec les lignes à corriger.
    /// </summary>
    [HttpPost("enregistrer")]
    public async Task<ActionResult> Enregistrer(EnregistrerSeanceCommand commande, CancellationToken ct) =>
        Masse(await mediator.Send(commande, ct));

    [HttpPost("automatique/lancer")]
    public async Task<ActionResult<RapportImportAutomatiqueDto>> LancerAutomatique(CancellationToken ct)
    {
        var rapport = await mediator.Send(new ImporterBulletinsPubliesCommand(), ct);
        return rapport.Erreur == ImporterBulletinsPubliesCommandHandler.MessageDejaEnCours
            ? Problem(title: rapport.Erreur, statusCode: StatusCodes.Status409Conflict)
            : Ok(rapport);
    }

    /// <summary>
    /// POST api/admin/bulletins/publies/{date}/analyse — récupère sur le site de la BVMAC le bulletin de cette
    /// séance et rend le même aperçu qu'un dépôt de PDF. Rien n'est enregistré.
    /// </summary>
    [HttpPost("publies/{date}/analyse")]
    public async Task<ActionResult<BulletinAnalyseDto>> AnalyserPublie(DateOnly date, CancellationToken ct)
    {
        var resultat = await mediator.Send(new AnalyserBulletinPublieQuery(date), ct);
        return resultat.Reussi
            ? Ok(resultat.Valeur)
            : Problem(title: resultat.Message, statusCode: StatusCodes.Status400BadRequest);
    }
}
