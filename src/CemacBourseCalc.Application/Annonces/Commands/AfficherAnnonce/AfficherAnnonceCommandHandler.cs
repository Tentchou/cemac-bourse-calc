using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.AfficherAnnonce;

public sealed class AfficherAnnonceCommandHandler(
    IAnnoncesEcriture annonces, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire) : IRequestHandler<AfficherAnnonceCommand, Result<string>>
{
    public async Task<Result<string>> Handle(AfficherAnnonceCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<string>.Echec(Journal.MessageSessionRequise);

        if (await annonces.TrouverMasqueeAsync(c.Cle, cancellationToken) is { } masquee)
        {
            annonces.Afficher(masquee);
            journal.Noter(auteur, Journal.Suppression, Journal.EntiteAnnonce, c.Cle, new { Masquee = true });
            await uniteDeTravail.EnregistrerAsync(cancellationToken);
            memoire.Vider();
        }
        return Result<string>.Succes(c.Cle, "Annonce affichée.");
    }
}
