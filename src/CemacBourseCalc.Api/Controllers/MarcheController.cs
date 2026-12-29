using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Marche.Queries.ObtenirAffiche;
using CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>Contrôleur fin : il transmet la requête à MediatR et rend le résultat.</summary>
[ApiController]
[Route("api/marche")]
public sealed class MarcheController(ISender mediator) : ControllerBase
{
    /// <summary>GET api/marche/seance?date=AAAA-MM-JJ : le résumé d'une séance ; sans date, la dernière.</summary>
    [HttpGet("seance")]
    public async Task<ActionResult<ResumeSeanceDto>> Seance([FromQuery] DateOnly? date, CancellationToken ct) =>
        await mediator.Send(new ObtenirResumeSeanceQuery(date), ct) is { } resume
            ? Ok(resume)
            : Problem(title: "Aucune séance à cette date.", statusCode: StatusCodes.Status404NotFound);

    /// <summary>GET api/marche/affiche : les titres qui défilent sur l'accueil, calculés au dernier cours.</summary>
    [HttpGet("affiche")]
    public async Task<ActionResult<IReadOnlyList<AfficheTitreDto>>> Affiche(CancellationToken ct) =>
        Ok(await mediator.Send(new ObtenirAfficheQuery(), ct));
}
