using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.SupprimerFractionnement;

/// <summary>Retire une division encore en attente (opération reportée ou saisie par erreur).</summary>
public sealed record SupprimerFractionnementCommand(Guid Id) : IRequest<Result<Guid>>;
