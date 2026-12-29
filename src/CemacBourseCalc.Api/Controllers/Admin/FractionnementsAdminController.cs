using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application.Fractionnements.Commands.AjouterFractionnement;
using CemacBourseCalc.Application.Fractionnements.Commands.ModifierFractionnement;
using CemacBourseCalc.Application.Fractionnements.Commands.SupprimerFractionnement;
using CemacBourseCalc.Application.Fractionnements.Dtos;
using CemacBourseCalc.Application.Fractionnements.Queries.ListerFractionnements;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers.Admin;

/// <summary>Les divisions d'actions : mêmes droits que la saisie des titres.</summary>
[Route("api/admin/fractionnements")]
[Authorize(Policy = SecuriteAdmin.PolitiqueSaisie)]
public sealed class FractionnementsAdminController(ISender mediator) : ControleurAdmin
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FractionnementAdminDto>>> Lister(CancellationToken ct) =>
        Ok(await mediator.Send(new ListerFractionnementsQuery(), ct));

    [HttpPost]
    public async Task<ActionResult> Ajouter(AjouterFractionnementCommand commande, CancellationToken ct) => Cree(await mediator.Send(commande, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Modifier(Guid id, ModifierFractionnementCommand commande, CancellationToken ct) =>
        Fait(await mediator.Send(commande with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Supprimer(Guid id, CancellationToken ct) => Fait(await mediator.Send(new SupprimerFractionnementCommand(id), ct));
}
