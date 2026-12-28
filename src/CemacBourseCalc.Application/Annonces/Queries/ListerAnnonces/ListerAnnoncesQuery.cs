using CemacBourseCalc.Application.Annonces.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.ListerAnnonces;

/// <summary>La page publique des annonces.</summary>
public sealed record ListerAnnoncesQuery : IRequest<AnnoncesDto>;
