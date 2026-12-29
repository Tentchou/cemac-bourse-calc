using CemacBourseCalc.Application.Marche.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Marche.Queries.ObtenirAffiche;

/// <summary>Les titres qui défilent sur l'accueil, calculés au dernier cours.</summary>
public sealed record ObtenirAfficheQuery : IRequest<IReadOnlyList<AfficheTitreDto>>;
