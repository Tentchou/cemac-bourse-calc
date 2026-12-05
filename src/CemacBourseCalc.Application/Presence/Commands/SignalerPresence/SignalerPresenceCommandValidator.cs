using FluentValidation;

namespace CemacBourseCalc.Application.Presence.Commands.SignalerPresence;

public sealed class SignalerPresenceCommandValidator : AbstractValidator<SignalerPresenceCommand>
{
    public SignalerPresenceCommandValidator()
    {
        RuleFor(c => c.Visiteur).NotEmpty().WithMessage("L'identifiant de l'onglet est obligatoire.");
    }
}
