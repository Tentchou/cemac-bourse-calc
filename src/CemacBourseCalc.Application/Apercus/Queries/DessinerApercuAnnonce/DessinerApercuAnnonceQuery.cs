using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.DessinerApercuAnnonce;

/// <summary>L'image du lien d'une annonce (JPG) ; null si elle n'est pas publiée.</summary>
public sealed record DessinerApercuAnnonceQuery(Guid Id) : IRequest<byte[]?>;
