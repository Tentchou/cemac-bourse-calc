using CemacBourseCalc.Application.Calculs.Common;
using CemacBourseCalc.Domain.Calculs;
using FluentValidation;

namespace CemacBourseCalc.Application.Calculs.Queries.SimulerAchatRevente;

/// <summary>Bornes de saisie de l'API publique : elles protègent le serveur, les règles métier restent au Domain.</summary>
public sealed class SimulerAchatReventeQueryValidator : AbstractValidator<SimulerAchatReventeQuery>
{
    /// <summary>Bornes larges des taux saisis : le plafond SDB réel est un paramètre, contrôlé par le handler.</summary>
    public const decimal TvaMaximum = 50m;
    public const decimal BrMaximum = 5m;

    public SimulerAchatReventeQueryValidator()
    {
        RuleFor(q => q.TitreId).NotEmpty().WithMessage("Choisissez un titre.");
        RuleFor(q => q.Quantite)
            .InclusiveBetween(1, BornesSaisie.QuantiteMaximum)
            .WithMessage($"La quantité doit être comprise entre 1 et {BornesSaisie.QuantiteMaximum:N0} titres.");
        RuleFor(q => q.DateNegociationAchat)
            .InclusiveBetween(BornesSaisie.DateMinimum, BornesSaisie.DateMaximum)
            .WithMessage("La date d'achat doit être comprise entre 1990 et 2100.");
        RuleFor(q => q.CoursAchat)
            .GreaterThan(0m).LessThanOrEqualTo(PrixPleinCoupon.CoursMaximum)
            .WithMessage("Le cours d'achat s'exprime en pourcentage du nominal (ex. 98,50).");
        RuleFor(q => q.DateNegociationVente)
            .InclusiveBetween(BornesSaisie.DateMinimum, BornesSaisie.DateMaximum)
            .When(q => q.DateNegociationVente.HasValue)
            .WithMessage("La date de revente doit être comprise entre 1990 et 2100.");
        RuleFor(q => q.CoursVente)
            .NotNull().When(q => q.DateNegociationVente.HasValue)
            .WithMessage("Indiquez le cours de revente.");
        RuleFor(q => q.CoursVente)
            .GreaterThan(0m).LessThanOrEqualTo(PrixPleinCoupon.CoursMaximum)
            .When(q => q.CoursVente.HasValue)
            .WithMessage("Le cours de revente s'exprime en pourcentage du nominal (ex. 101,50).");
        RuleFor(q => q.TauxSdb).GreaterThanOrEqualTo(0m).When(q => q.TauxSdb.HasValue)
            .WithMessage("La commission SDB ne peut pas être négative.");
        RuleFor(q => q.TauxTva).InclusiveBetween(0m, TvaMaximum).When(q => q.TauxTva.HasValue)
            .WithMessage($"La TVA doit être comprise entre 0 et {TvaMaximum} %.");
        RuleFor(q => q.TauxBr).InclusiveBetween(0m, BrMaximum).When(q => q.TauxBr.HasValue)
            .WithMessage($"La commission BR doit être comprise entre 0 et {BrMaximum} %.");
    }
}
