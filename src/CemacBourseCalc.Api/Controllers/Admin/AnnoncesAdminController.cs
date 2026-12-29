using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application.Annonces.Commands.AfficherAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.CreerAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.MasquerAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.ModifierAnnonce;
using CemacBourseCalc.Application.Annonces.Commands.ModifierReglagesAnnonces;
using CemacBourseCalc.Application.Annonces.Commands.SupprimerAnnonce;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Queries.LireImageAnnonce;
using CemacBourseCalc.Application.Annonces.Queries.ListerAnnoncesAdmin;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers.Admin;

/// <summary>Écrire, publier et cacher les annonces : Admin seulement.</summary>
[Route("api/admin/annonces")]
[Authorize(Policy = SecuriteAdmin.PolitiqueAdmin)]
public sealed class AnnoncesAdminController(ISender mediator) : ControleurAdmin
{
    /// <summary>Cinq images (1 Mo au plus chacune) voyagent en base64 dans le JSON : un tiers de plus, et le texte.</summary>
    private const long TailleRequeteMaximum = 7_000_000;

    [HttpGet]
    public async Task<ActionResult<AnnoncesAdminDto>> Lister(CancellationToken ct) => Ok(await mediator.Send(new ListerAnnoncesAdminQuery(), ct));

    [HttpGet("images/{id:guid}")]
    public async Task<ActionResult> Image(Guid id, CancellationToken ct) =>
        await mediator.Send(new LireImageAnnonceQuery(id, PublieesSeulement: false), ct) is { } image ? File(image.Contenu, image.TypeMime) : NotFound();

    [HttpPost]
    [RequestSizeLimit(TailleRequeteMaximum)]
    public async Task<ActionResult> Creer(CreerAnnonceCommand commande, CancellationToken ct) => Cree(await mediator.Send(commande, ct));

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(TailleRequeteMaximum)]
    public async Task<ActionResult> Modifier(Guid id, ModifierAnnonceCommand commande, CancellationToken ct) =>
        Fait(await mediator.Send(commande with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Supprimer(Guid id, CancellationToken ct) => Fait(await mediator.Send(new SupprimerAnnonceCommand(id), ct));

    /// <summary>PUT / DELETE api/admin/annonces/masquees/seance:2026-12-24 — cache, ou montre de nouveau, une annonce automatique.</summary>
    [HttpPut("masquees/{cle}")]
    public async Task<ActionResult> Masquer(string cle, CancellationToken ct) => Fait(await mediator.Send(new MasquerAnnonceCommand(cle), ct));

    [HttpDelete("masquees/{cle}")]
    public async Task<ActionResult> Afficher(string cle, CancellationToken ct) => Fait(await mediator.Send(new AfficherAnnonceCommand(cle), ct));

    [HttpPut("reglages")]
    public async Task<ActionResult> Reglages(ModifierReglagesAnnoncesCommand commande, CancellationToken ct) => Fait(await mediator.Send(commande, ct));
}
