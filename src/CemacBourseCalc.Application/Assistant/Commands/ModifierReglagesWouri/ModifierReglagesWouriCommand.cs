using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Commands.ModifierReglagesWouri;

/// <summary>L'interrupteur de Wouri et ses trois limites par jour, enregistrés ensemble. Rend le nombre de réglages changés.</summary>
public sealed record ModifierReglagesWouriCommand(
    bool Actif,
    int QuestionsParVisiteur,
    int QuestionsParAdresse,
    int QuestionsTotal) : IRequest<Result<int>>;
