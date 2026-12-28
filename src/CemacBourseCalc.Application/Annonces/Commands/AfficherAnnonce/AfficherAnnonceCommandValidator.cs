using CemacBourseCalc.Domain.Annonces;
using FluentValidation;

namespace CemacBourseCalc.Application.Annonces.Commands.AfficherAnnonce;

public sealed class AfficherAnnonceCommandValidator : AbstractValidator<AfficherAnnonceCommand>
{
    public AfficherAnnonceCommandValidator() =>
        RuleFor(c => c.Cle).NotEmpty().MaximumLength(AnnonceMasquee.CleMaximum)
            .Matches("^(seance|paiement|titre):[0-9a-f-]+$").WithMessage("Cette annonce n'est pas une annonce automatique.");
}
