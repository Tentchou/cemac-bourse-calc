using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Place.Commands.ModifierFraisBourse;

/// <summary>
/// Les six taux de frais de bourse, en %, enregistrés ensemble (tout ou rien). Un taux absent de la base est créé.
/// PartCosumaf est la part de la commission BVMAC reversée à la COSUMAF (comprise dedans).
/// </summary>
public sealed record ModifierFraisBourseCommand(
    decimal CommissionSdb,
    decimal CommissionSdbMaximum,
    decimal TvaSurSdb,
    decimal CommissionBvmac,
    decimal PartCosumaf,
    decimal CommissionBrVente) : IRequest<Result<int>>;
