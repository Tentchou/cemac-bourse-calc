using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Common;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Application.Titres.Interfaces;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Titres;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Commands.AjouterFractionnement;

public sealed class AjouterFractionnementCommandHandler(
    IFractionnementsEcriture ecriture, ITitresEcriture titres, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail) : IRequestHandler<AjouterFractionnementCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AjouterFractionnementCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);
        if (await titres.TypeDuTitreAsync(c.TitreId, cancellationToken) != TypeTitre.Action)
            return Result<Guid>.Echec("Seule une action se divise : choisissez-la dans la liste.");
        if (await ecriture.EnAttenteAsync(c.TitreId, cancellationToken) is not null)
            return Result<Guid>.Echec("Une division de cette action attend déjà son bulletin : modifiez-la.");
        if (await SaisieFractionnement.RefusDateAsync(ecriture, c.TitreId, c.DateEffet, cancellationToken) is { } refus)
            return Result<Guid>.Echec(refus);

        Fractionnement division;
        try
        {
            division = new Fractionnement(c.TitreId, c.Facteur, c.DateEffet, c.LienAvis!);
        }
        catch (DomainException e)
        {
            return Result<Guid>.Echec(e.Message);
        }

        ecriture.Ajouter(division);
        journal.Noter(auteur, Journal.Creation, Journal.EntiteFractionnement, division.Id.ToString(), apres: division.PourJournal());
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<Guid>.Succes(division.Id,
            $"Division enregistrée : elle prendra effet avec le premier bulletin à partir du {c.DateEffet:dd/MM/yyyy}.");
    }
}
