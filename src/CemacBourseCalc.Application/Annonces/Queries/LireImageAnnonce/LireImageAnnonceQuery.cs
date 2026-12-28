using CemacBourseCalc.Application.Annonces.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.LireImageAnnonce;

/// <summary>L'image d'une annonce ; null si elle n'existe pas, ou si son annonce n'est pas publiée (pour le public).</summary>
public sealed record LireImageAnnonceQuery(Guid ImageId, bool PublieesSeulement) : IRequest<ImageAnnonceDto?>;
