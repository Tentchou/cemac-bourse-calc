using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirFraisBourse;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>Les taux de frais de bourse proposés par défaut (lecture seule, public).</summary>
[ApiController]
[Route("api/frais-bourse")]
public sealed class FraisBourseController(ISender mediator) : ControllerBase
{
    /// <summary>GET api/frais-bourse — commission SDB, TVA, BVMAC (dont COSUMAF) et BR à la vente, en %.</summary>
    [HttpGet]
    public async Task<ActionResult<FraisBourseDto>> Lire(CancellationToken ct)
    {
        var resultat = await mediator.Send(new ObtenirFraisBourseQuery(), ct);
        return resultat.Reussi
            ? Ok(resultat.Valeur)
            : Problem(title: resultat.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
