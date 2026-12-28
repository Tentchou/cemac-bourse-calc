using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.SupprimerAnnonce;

/// <summary>Supprime une annonce écrite et son image. Le journal garde son texte.</summary>
public sealed record SupprimerAnnonceCommand(Guid Id) : IRequest<Result<Guid>>;
