using FluentValidation;

namespace CemacBourseCalc.Application.Assistant.Queries.ObtenirEtatWouri;

public sealed class ObtenirEtatWouriQueryValidator : AbstractValidator<ObtenirEtatWouriQuery>
{
    public ObtenirEtatWouriQueryValidator()
    {
        RuleFor(q => q.Visiteur).NotEmpty().WithMessage("L'identifiant du visiteur est obligatoire.");
        RuleFor(q => q.Adresse).NotEmpty().MaximumLength(64);
    }
}
