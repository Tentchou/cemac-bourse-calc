using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.AfficherAnnonce;

/// <summary>Montre de nouveau une annonce automatique cachée. Rend sa clé.</summary>
public sealed record AfficherAnnonceCommand(string Cle) : IRequest<Result<string>>;
