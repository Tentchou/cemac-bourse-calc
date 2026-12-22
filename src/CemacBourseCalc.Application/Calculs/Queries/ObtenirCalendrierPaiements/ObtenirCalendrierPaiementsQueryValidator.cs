using CemacBourseCalc.Application.Calculs.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;

public sealed class ObtenirCalendrierPaiementsQueryValidator : AbstractValidator<ObtenirCalendrierPaiementsQuery>
{
    /// <summary>Une période de deux ans au plus : assez pour voir loin, sans réponse démesurée.</summary>
    public const int JoursMaximum = 731;

    public ObtenirCalendrierPaiementsQueryValidator()
    {
        RuleFor(q => q.Du)
            .InclusiveBetween(BornesSaisie.DateMinimum, BornesSaisie.DateMaximum)
            .WithMessage("La date de début doit être comprise entre 1990 et 2100.");
        RuleFor(q => q.Au)
            .GreaterThanOrEqualTo(q => q.Du)
            .WithMessage("La date de fin doit suivre la date de début.");
        RuleFor(q => q.Au)
            .Must((q, au) => au.DayNumber - q.Du.DayNumber <= JoursMaximum)
            .WithMessage("La période ne peut pas dépasser deux ans.");
    }
}
