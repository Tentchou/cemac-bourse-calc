using CemacBourseCalc.Application.Fractionnements.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Fractionnements.Commands.ModifierFractionnement;

public sealed class ModifierFractionnementCommandValidator : AbstractValidator<ModifierFractionnementCommand>
{
    public ModifierFractionnementCommandValidator() => Include(new SaisieFractionnementValidator());
}
