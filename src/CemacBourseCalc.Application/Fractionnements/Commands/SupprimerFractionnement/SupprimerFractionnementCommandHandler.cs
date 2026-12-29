using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Common;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Domain.Communs;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.SupprimerFractionnement;

public sealed class SupprimerFractionnementCommandHandler(
    IFractionnementsEcriture ecriture, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail) : IRequestHandler<SupprimerFractionnementCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SupprimerFractionnementCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);
        if (await ecriture.TrouverAsync(c.Id, cancellationToken) is not { } division)
            return Result<Guid>.Echec(SaisieFractionnement.MessageIntrouvable);
        try
        {
            division.VerifierEnAttente();
        }
        catch (DomainException e)
        {
            return Result<Guid>.Echec(e.Message);
        }

        journal.Noter(auteur, Journal.Suppression, Journal.EntiteFractionnement, division.Id.ToString(), division.PourJournal());
        ecriture.Supprimer(division);
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<Guid>.Succes(c.Id, "Division supprimée.");
    }
}
