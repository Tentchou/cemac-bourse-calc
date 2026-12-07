using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application.Place.Commands.ModifierFraisBourse;
using CemacBourseCalc.Application.Place.Dtos;
using CemacBourseCalc.Application.Place.Queries.LireFraisBourseAdmin;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers.Admin;

/// <summary>Les taux de frais de bourse de la simulation (SDB, TVA, BVMAC dont COSUMAF, BR) : Admin seulement.</summary>
[Route("api/admin/frais-bourse")]
[Authorize(Policy = SecuriteAdmin.PolitiqueAdmin)]
public sealed class FraisBourseAdminController(ISender mediator) : ControleurAdmin
{
    /// <summary>GET api/admin/frais-bourse — les six taux, avec leur date de modification (valeur null : à saisir).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TauxFraisAdminDto>>> Lire(CancellationToken ct) =>
        Ok(await mediator.Send(new LireFraisBourseAdminQuery(), ct));

    /// <summary>PUT api/admin/frais-bourse { commissionSdb, commissionSdbMaximum, tvaSurSdb, commissionBvmac, partCosumaf, commissionBrVente }</summary>
    [HttpPut]
    public async Task<ActionResult> Modifier(ModifierFraisBourseCommand commande, CancellationToken ct) =>
        Fait(await mediator.Send(commande, ct));
}
