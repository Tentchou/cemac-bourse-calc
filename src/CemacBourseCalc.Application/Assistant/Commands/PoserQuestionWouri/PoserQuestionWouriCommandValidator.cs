using CemacBourseCalc.Application.Assistant.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Assistant.Commands.PoserQuestionWouri;

public sealed class PoserQuestionWouriCommandValidator : AbstractValidator<PoserQuestionWouriCommand>
{
    public PoserQuestionWouriCommandValidator()
    {
        RuleFor(c => c.Visiteur).NotEmpty().WithMessage("L'identifiant du visiteur est obligatoire.");
        RuleFor(c => c.Adresse).NotEmpty().MaximumLength(64);
        RuleFor(c => c.Question).Must(q => !string.IsNullOrWhiteSpace(q)).WithMessage("Écrivez votre question.")
            .MaximumLength(LimitesWouri.QuestionMaximum)
            .WithMessage($"Votre question est trop longue : {LimitesWouri.QuestionMaximum} caractères au plus.");
        RuleFor(c => c.Langue).Must(l => LimitesWouri.Langues.Contains(l)).WithMessage("Langue inconnue : fr ou en.");
        RuleFor(c => c.Historique).NotNull()
            .Must(h => h is null || h.Count <= LimitesWouri.MessagesHistoriqueMaximum)
            .WithMessage($"{LimitesWouri.MessagesHistoriqueMaximum} messages précédents au plus.");
        RuleForEach(c => c.Historique).ChildRules(m =>
        {
            m.RuleFor(x => x.Role).Must(r => r is LimitesWouri.RoleVisiteur or LimitesWouri.RoleWouri).WithMessage("Rôle de message inconnu.");
            m.RuleFor(x => x.Texte).NotEmpty().MaximumLength(LimitesWouri.MessageHistoriqueMaximum);
        });
    }
}
