using FluentValidation;

namespace CemacBourseCalc.Application.Assistant.Commands.ModifierReglagesWouri;

public sealed class ModifierReglagesWouriCommandValidator : AbstractValidator<ModifierReglagesWouriCommand>
{
    public const int ParVisiteurMaximum = 100;
    public const int ParAdresseMaximum = 1_000;
    public const int TotalMaximum = 100_000;

    public ModifierReglagesWouriCommandValidator()
    {
        RuleFor(c => c.QuestionsParVisiteur).InclusiveBetween(1, ParVisiteurMaximum)
            .WithMessage($"Questions par visiteur : entre 1 et {ParVisiteurMaximum}.");
        RuleFor(c => c.QuestionsParAdresse).InclusiveBetween(1, ParAdresseMaximum)
            .WithMessage($"Questions par adresse : entre 1 et {ParAdresseMaximum}.")
            .GreaterThanOrEqualTo(c => c.QuestionsParVisiteur)
            .WithMessage("Une adresse doit avoir au moins autant de questions qu'un visiteur.");
        RuleFor(c => c.QuestionsTotal).InclusiveBetween(1, TotalMaximum)
            .WithMessage($"Questions par jour pour tout le site : entre 1 et {TotalMaximum}.");
    }
}
