using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.ObtenirFraisBourse;

/// <summary>Les taux de frais de bourse proposés par défaut dans la simulation.</summary>
public sealed record ObtenirFraisBourseQuery : IRequest<Result<FraisBourseDto>>;
