using CemacBourseCalc.Application.Common.Masse;
using CemacBourseCalc.Domain.Communs;
using FluentValidation;

namespace CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;

public sealed class EnregistrerSeanceCommandValidator : AbstractValidator<EnregistrerSeanceCommand>
{
    /// <summary>Quelques actions nouvelles par séance au plus : la BVMAC en admet une ou deux par an.</summary>
    public const int NouvellesActionsMaximum = 20;

    public EnregistrerSeanceCommandValidator()
    {
        RuleFor(c => c.Cours).BornesMasse();
        RuleFor(c => c.NouvellesActions).NotNull()
            .Must(n => n is null || n.Count <= NouvellesActionsMaximum)
            .WithMessage($"{NouvellesActionsMaximum} actions nouvelles au plus par séance.");
        RuleForEach(c => c.NouvellesActions).ChildRules(n =>
        {
            n.RuleFor(a => a.Isin).NotEmpty().MaximumLength(12);
            n.RuleFor(a => a.Nom).NotEmpty().MaximumLength(200).WithMessage("Le nom de la nouvelle action est obligatoire.");
            n.RuleFor(a => a.Emetteur).NotEmpty().MaximumLength(200).WithMessage("L'émetteur de la nouvelle action est obligatoire.");
            n.RuleFor(a => a.PaysCode).IsEnumName(typeof(PaysCemac), caseSensitive: true).WithMessage("Le pays de l'émetteur n'est pas un pays de la CEMAC.");
            n.RuleFor(a => a.NombreTitres).GreaterThan(0).WithMessage("Le nombre de titres de la nouvelle action doit être supérieur à 0.");
        });
        RuleForEach(c => c.Cours).ChildRules(l => l.RuleFor(x => x.Isin).NotEmpty().MaximumLength(12));
        RuleFor(c => c.NumeroBulletin).InclusiveBetween(1, 1_000_000).When(c => c.NumeroBulletin.HasValue)
            .WithMessage("Le numéro du bulletin est invalide.");
        RuleFor(c => c.Synthese).Null().When(c => !c.NumeroBulletin.HasValue)
            .WithMessage("La synthèse d'une séance accompagne le numéro de son bulletin.");
        RuleFor(c => c.Synthese!).ChildRules(s =>
        {
            s.RuleFor(x => x.Indice).InclusiveBetween(0.01m, 1_000_000m).When(x => x.Indice.HasValue);
            s.RuleFor(x => x.VariationIndice).ExclusiveBetween(-100m, 1_000m).When(x => x.VariationIndice.HasValue);
            s.RuleFor(x => x.NombreTransactions).InclusiveBetween(0, 10_000_000).When(x => x.NombreTransactions.HasValue);
            s.RuleFor(x => x.ValeurActions).InclusiveBetween(0m, 1e15m).When(x => x.ValeurActions.HasValue);
            s.RuleFor(x => x.ValeurObligations).InclusiveBetween(0m, 1e15m).When(x => x.ValeurObligations.HasValue);
        }).When(c => c.Synthese is not null);
    }
}
