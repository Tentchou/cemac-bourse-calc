using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.MasquerAnnonce;

public sealed class MasquerAnnonceCommandHandler(
    IAnnoncesEcriture annonces, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire, TimeProvider horloge) : IRequestHandler<MasquerAnnonceCommand, Result<string>>
{
    public async Task<Result<string>> Handle(MasquerAnnonceCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<string>.Echec(Journal.MessageSessionRequise);

        if (await annonces.TrouverMasqueeAsync(c.Cle, cancellationToken) is null)
        {
            annonces.Masquer(new AnnonceMasquee(c.Cle, auteur, horloge.GetUtcNow()));
            journal.Noter(auteur, Journal.Creation, Journal.EntiteAnnonce, c.Cle, null, new { Masquee = true });
            await uniteDeTravail.EnregistrerAsync(cancellationToken);
            memoire.Vider();
        }
        return Result<string>.Succes(c.Cle, "Annonce cachée.");
    }
}
