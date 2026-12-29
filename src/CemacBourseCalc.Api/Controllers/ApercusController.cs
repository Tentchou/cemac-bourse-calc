using CemacBourseCalc.Application.Apercus.Dtos;
using CemacBourseCalc.Application.Apercus.Queries.DessinerApercuAnnonce;
using CemacBourseCalc.Application.Apercus.Queries.DessinerApercuTitre;
using CemacBourseCalc.Application.Apercus.Queries.LireApercuAnnonce;
using CemacBourseCalc.Application.Apercus.Queries.LireApercuTitre;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>
/// L'aperçu d'un lien partagé (WhatsApp, LinkedIn…) : ses textes, lus par le relais du site (front/relais/apercus.js), et son
/// image. L'adresse de l'image porte une version : elle peut rester en cache.
/// </summary>
[ApiController]
[Route("api/apercus")]
public sealed class ApercusController(ISender mediator) : ControllerBase
{
    private const int UnJour = 86_400;

    [HttpGet("titres/{id:guid}")]
    public async Task<ActionResult<ApercuDto>> Titre(Guid id, CancellationToken ct) =>
        await mediator.Send(new LireApercuTitreQuery(id), ct) is { } apercu ? Ok(apercu) : NotFound();

    [HttpGet("annonces/{id:guid}")]
    public async Task<ActionResult<ApercuDto>> Annonce(Guid id, CancellationToken ct) =>
        await mediator.Send(new LireApercuAnnonceQuery(id), ct) is { } apercu ? Ok(apercu) : NotFound();

    [HttpGet("titres/{id:guid}.jpg")]
    [ResponseCache(Duration = UnJour, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult> ImageTitre(Guid id, CancellationToken ct) =>
        await mediator.Send(new DessinerApercuTitreQuery(id), ct) is { } image ? File(image, "image/jpeg") : NotFound();

    [HttpGet("annonces/{id:guid}.jpg")]
    [ResponseCache(Duration = UnJour, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult> ImageAnnonce(Guid id, CancellationToken ct) =>
        await mediator.Send(new DessinerApercuAnnonceQuery(id), ct) is { } image ? File(image, "image/jpeg") : NotFound();
}
