using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application.Assistant.Commands.ModifierReglagesWouri;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Queries.LireReglagesWouriAdmin;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers.Admin;

/// <summary>L'interrupteur de Wouri et ses limites par jour : Admin seulement.</summary>
[Route("api/admin/wouri")]
[Authorize(Policy = SecuriteAdmin.PolitiqueAdmin)]
public sealed class WouriAdminController(ISender mediator) : ControleurAdmin
{
    /// <summary>GET api/admin/wouri — les réglages (valeurs par défaut si jamais enregistrés : Wouri éteint).</summary>
    [HttpGet]
    public async Task<ActionResult<ReglagesWouriAdminDto>> Lire(CancellationToken ct) =>
        Ok(await mediator.Send(new LireReglagesWouriAdminQuery(), ct));

    /// <summary>PUT api/admin/wouri { actif, questionsParVisiteur, questionsParAdresse, questionsTotal }</summary>
    [HttpPut]
    public async Task<ActionResult> Modifier(ModifierReglagesWouriCommand commande, CancellationToken ct) =>
        Fait(await mediator.Send(commande, ct));
}
