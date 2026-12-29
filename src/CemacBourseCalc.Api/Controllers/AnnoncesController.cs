using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Queries.LireAnnonce;
using CemacBourseCalc.Application.Annonces.Queries.LireImageAnnonce;
using CemacBourseCalc.Application.Annonces.Queries.ListerAnnonces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>La page publique des annonces (lecture seule).</summary>
[ApiController]
[Route("api/annonces")]
public sealed class AnnoncesController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AnnoncesDto>> Lister(CancellationToken ct) => Ok(await mediator.Send(new ListerAnnoncesQuery(), ct));

    /// <summary>GET api/annonces/{id} — la page d'une annonce écrite et publiée.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AnnonceEntiereDto>> Lire(Guid id, CancellationToken ct) =>
        await mediator.Send(new LireAnnonceQuery(id), ct) is { } annonce ? Ok(annonce) : NotFound();

    /// <summary>GET api/annonces/images/{id} — l'image d'une annonce publiée. Une image remplacée change d'adresse : elle peut rester en cache.</summary>
    [HttpGet("images/{id:guid}")]
    [ResponseCache(Duration = 86_400, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult> Image(Guid id, CancellationToken ct) =>
        await mediator.Send(new LireImageAnnonceQuery(id, PublieesSeulement: true), ct) is { } image ? File(image.Contenu, image.TypeMime) : NotFound();
}
