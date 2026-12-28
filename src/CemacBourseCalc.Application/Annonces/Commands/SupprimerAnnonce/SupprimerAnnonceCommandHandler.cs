using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.SupprimerAnnonce;

public sealed class SupprimerAnnonceCommandHandler(
    IAnnoncesEcriture annonces, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire) : IRequestHandler<SupprimerAnnonceCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SupprimerAnnonceCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);
        if (await annonces.TrouverAsync(c.Id, cancellationToken) is not { } annonce)
            return Result<Guid>.Echec(ModifierAnnonce.ModifierAnnonceCommandHandler.MessageIntrouvable);

        journal.Noter(auteur, Journal.Suppression, Journal.EntiteAnnonce, annonce.Id.ToString(), annonce.PourJournal());
        annonces.Supprimer(annonce);
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        memoire.Vider();
        return Result<Guid>.Succes(c.Id, "Annonce supprimée.");
    }
}
