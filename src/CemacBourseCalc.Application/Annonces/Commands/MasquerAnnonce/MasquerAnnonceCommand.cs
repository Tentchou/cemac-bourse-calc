using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.MasquerAnnonce;

/// <summary>Cache une annonce automatique sur le site. Rend sa clé.</summary>
public sealed record MasquerAnnonceCommand(string Cle) : IRequest<Result<string>>;
