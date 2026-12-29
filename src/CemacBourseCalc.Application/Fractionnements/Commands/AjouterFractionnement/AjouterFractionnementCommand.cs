using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Fractionnements.Common;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.AjouterFractionnement;

/// <summary>Enregistre la division d'une action : elle prendra effet avec le premier bulletin à partir de la date d'effet.</summary>
public sealed record AjouterFractionnementCommand(Guid TitreId, int Facteur, DateOnly DateEffet, string? LienAvis)
    : IRequest<Result<Guid>>, ISaisieFractionnement;
