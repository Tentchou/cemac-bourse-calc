using FluentValidation;

namespace CemacBourseCalc.Application.Place.Commands.ModifierFraisBourse;

public sealed class ModifierFraisBourseCommandValidator : AbstractValidator<ModifierFraisBourseCommand>
{
    /// <summary>Bornes de saisie : une commission de bourse ne dépasse jamais quelques %, une TVA 50 %.</summary>
    public const decimal CommissionMaximum = 5m;
    public const decimal TvaMaximum = 50m;
    public const int Decimales = 4;

    public ModifierFraisBourseCommandValidator()
    {
        Commission(c => c.CommissionSdb, "La commission SDB");
        Commission(c => c.CommissionSdbMaximum, "Le plafond de la commission SDB");
        Commission(c => c.CommissionBvmac, "La commission BVMAC");
        Commission(c => c.CommissionBrVente, "La commission BR");
        RuleFor(c => c.TvaSurSdb).InclusiveBetween(0m, TvaMaximum).PrecisionScale(8, Decimales, true)
            .WithMessage($"La TVA doit être comprise entre 0 et {TvaMaximum} %, avec {Decimales} décimales au plus.");
        RuleFor(c => c.PartCosumaf).InclusiveBetween(0m, 100m).PrecisionScale(8, Decimales, true)
            .WithMessage("La part COSUMAF doit être comprise entre 0 et 100 % de la commission BVMAC.");
        RuleFor(c => c.CommissionSdb).LessThanOrEqualTo(c => c.CommissionSdbMaximum)
            .WithMessage("La commission SDB proposée ne peut pas dépasser son plafond.");
    }

    private void Commission(System.Linq.Expressions.Expression<Func<ModifierFraisBourseCommand, decimal>> champ, string nom) =>
        RuleFor(champ).InclusiveBetween(0m, CommissionMaximum).PrecisionScale(8, Decimales, true)
            .WithMessage($"{nom} doit être comprise entre 0 et {CommissionMaximum} %, avec {Decimales} décimales au plus.");
}
