using CemacBourseCalc.Application.Administration.Common;
using FluentValidation;

namespace CemacBourseCalc.Application.Administration.Commands.ReinitialiserMotDePasse;

public sealed class ReinitialiserMotDePasseCommandValidator : AbstractValidator<ReinitialiserMotDePasseCommand>
{
    public ReinitialiserMotDePasseCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().MaximumLength(254).EmailAddress()
            .WithMessage("Saisissez une adresse e-mail valide.");
        RuleFor(c => c.MotDePasse)
            .Length(ReglesMotDePasse.LongueurMinimum, ReglesMotDePasse.LongueurMaximum)
            .WithMessage($"Le mot de passe doit faire entre {ReglesMotDePasse.LongueurMinimum} et {ReglesMotDePasse.LongueurMaximum} caractères.");
    }
}
