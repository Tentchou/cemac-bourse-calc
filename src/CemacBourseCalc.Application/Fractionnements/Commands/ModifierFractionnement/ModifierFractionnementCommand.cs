using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Fractionnements.Common;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.ModifierFractionnement;

/// <summary>Corrige une division encore en attente de son bulletin.</summary>
public sealed record ModifierFractionnementCommand(Guid Id, int Facteur, DateOnly DateEffet, string? LienAvis)
    : IRequest<Result<Guid>>, ISaisieFractionnement;
