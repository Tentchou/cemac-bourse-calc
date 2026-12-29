using CemacBourseCalc.Application.Annonces.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.LireAnnonce;

/// <summary>La page d'une annonce écrite ; null si elle n'est pas publiée.</summary>
public sealed record LireAnnonceQuery(Guid Id) : IRequest<AnnonceEntiereDto?>;
