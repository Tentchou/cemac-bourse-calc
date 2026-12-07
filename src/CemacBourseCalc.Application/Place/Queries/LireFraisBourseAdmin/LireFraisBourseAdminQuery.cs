using CemacBourseCalc.Application.Place.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Place.Queries.LireFraisBourseAdmin;

/// <summary>Les six taux de frais de bourse, dans l'ordre d'affichage, avec leur date de dernière modification.</summary>
public sealed record LireFraisBourseAdminQuery : IRequest<IReadOnlyList<TauxFraisAdminDto>>;
