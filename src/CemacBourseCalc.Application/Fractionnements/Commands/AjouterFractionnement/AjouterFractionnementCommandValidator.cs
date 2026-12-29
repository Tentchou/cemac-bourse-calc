using CemacBourseCalc.Application.Fractionnements.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Fractionnements.Commands.AjouterFractionnement;

public sealed class AjouterFractionnementCommandValidator : AbstractValidator<AjouterFractionnementCommand>
{
    public AjouterFractionnementCommandValidator()
    {
        RuleFor(c => c.TitreId).NotEmpty().WithMessage("Choisissez l'action à diviser.");
        Include(new SaisieFractionnementValidator());
    }
}
