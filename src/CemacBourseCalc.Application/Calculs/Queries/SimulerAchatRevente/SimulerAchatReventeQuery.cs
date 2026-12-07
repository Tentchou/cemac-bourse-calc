using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.SimulerAchatRevente;

/// <summary>
/// Simulation pédagogique d'un achat puis d'une revente d'obligation. Sans date de revente : titre gardé
/// jusqu'à l'échéance. Les taux SDB, TVA et BR sont facultatifs : sans eux, ceux paramétrés s'appliquent.
/// </summary>
public sealed record SimulerAchatReventeQuery(
    Guid TitreId,
    int Quantite,
    DateOnly DateNegociationAchat,
    decimal CoursAchat,
    DateOnly? DateNegociationVente,
    decimal? CoursVente,
    decimal? TauxSdb,
    decimal? TauxTva,
    decimal? TauxBr) : IRequest<Result<SimulationDto>>;
