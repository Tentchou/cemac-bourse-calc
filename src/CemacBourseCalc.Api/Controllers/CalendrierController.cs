using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>Le calendrier des paiements des obligations (lecture publique).</summary>
[ApiController]
[Route("api/calendrier")]
public sealed class CalendrierController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// GET api/calendrier?du=2026-12-01&amp;au=2027-06-30
    /// Les coupons et remboursements de toutes les obligations cotées, pour un titre, entre deux dates incluses.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<CalendrierPaiementsDto>> Paiements([FromQuery] DateOnly du, [FromQuery] DateOnly au, CancellationToken ct)
    {
        var resultat = await mediator.Send(new ObtenirCalendrierPaiementsQuery(du, au), ct);
        return resultat.Reussi
            ? Ok(resultat.Valeur)
            : Problem(title: resultat.Message, statusCode: StatusCodes.Status400BadRequest);
    }
}
