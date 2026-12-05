using CemacBourseCalc.Application.Presence.Commands.SignalerPresence;
using CemacBourseCalc.Application.Presence.Dtos;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>Le compteur « en ligne » de l'accueil.</summary>
[ApiController]
[Route("api/presence")]
public sealed class PresenceController(ISender mediator) : ControllerBase
{
    /// <summary>POST api/presence : un onglet signale sa présence et reçoit le nombre de personnes sur le site.</summary>
    [HttpPost]
    public async Task<ActionResult<PresenceDto>> Signaler(SignalerPresenceCommand commande, CancellationToken ct) =>
        Ok(await mediator.Send(commande, ct));
}
