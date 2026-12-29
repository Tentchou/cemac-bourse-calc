using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.DessinerApercuTitre;

/// <summary>L'image du lien d'une fiche (JPG) ; null si le titre est inconnu.</summary>
public sealed record DessinerApercuTitreQuery(Guid Id) : IRequest<byte[]?>;
