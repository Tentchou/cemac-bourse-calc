using CemacBourseCalc.Application.Bulletins.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;

public sealed class CompleterSyntheseSeanceCommandValidator : AbstractValidator<CompleterSyntheseSeanceCommand>
{
    public CompleterSyntheseSeanceCommandValidator()
    {
        RuleFor(c => c.NumeroBulletin).InclusiveBetween(1, 1_000_000).WithMessage("Le numéro du bulletin est invalide.");
        RuleFor(c => c.Synthese!).SetValidator(new SyntheseSeanceValidator()).When(c => c.Synthese is not null);
    }
}
