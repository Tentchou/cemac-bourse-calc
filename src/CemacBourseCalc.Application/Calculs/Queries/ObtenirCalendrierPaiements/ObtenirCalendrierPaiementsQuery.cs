using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;

/// <summary>Les coupons et remboursements de toutes les obligations cotées, payés entre deux dates incluses.</summary>
public sealed record ObtenirCalendrierPaiementsQuery(DateOnly Du, DateOnly Au) : IRequest<Result<CalendrierPaiementsDto>>;
