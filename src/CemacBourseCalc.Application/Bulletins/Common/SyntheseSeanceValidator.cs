using CemacBourseCalc.Application.Bulletins.Dtos;
using FluentValidation;

namespace CemacBourseCalc.Application.Bulletins.Common;

/// <summary>Les bornes de la synthèse d'une séance (indice, variation, transactions, montants), où qu'elle arrive.</summary>
public sealed class SyntheseSeanceValidator : AbstractValidator<SyntheseSeanceDto>
{
    public SyntheseSeanceValidator()
    {
        RuleFor(x => x.Indice).InclusiveBetween(0.01m, 1_000_000m).When(x => x.Indice.HasValue);
        RuleFor(x => x.VariationIndice).ExclusiveBetween(-100m, 1_000m).When(x => x.VariationIndice.HasValue);
        RuleFor(x => x.NombreTransactions).InclusiveBetween(0, 10_000_000).When(x => x.NombreTransactions.HasValue);
        RuleFor(x => x.ValeurActions).InclusiveBetween(0m, 1e15m).When(x => x.ValeurActions.HasValue);
        RuleFor(x => x.ValeurObligations).InclusiveBetween(0m, 1e15m).When(x => x.ValeurObligations.HasValue);
    }
}
