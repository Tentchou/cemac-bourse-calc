using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Common;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Domain.Communs;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.ModifierFractionnement;

public sealed class ModifierFractionnementCommandHandler(
    IFractionnementsEcriture ecriture, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail) : IRequestHandler<ModifierFractionnementCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(ModifierFractionnementCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);
        if (await ecriture.TrouverAsync(c.Id, cancellationToken) is not { } division)
            return Result<Guid>.Echec(SaisieFractionnement.MessageIntrouvable);

        var avant = division.PourJournal();
        try
        {
            division.VerifierEnAttente();
            if (await SaisieFractionnement.RefusDateAsync(ecriture, division.TitreId, c.DateEffet, cancellationToken) is { } refus)
                return Result<Guid>.Echec(refus);
            division.Modifier(c.Facteur, c.DateEffet, c.LienAvis!);
        }
        catch (DomainException e)
        {
            return Result<Guid>.Echec(e.Message);
        }

        journal.Noter(auteur, Journal.Modification, Journal.EntiteFractionnement, division.Id.ToString(), avant, division.PourJournal());
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<Guid>.Succes(division.Id, "Division modifiée.");
    }
}
