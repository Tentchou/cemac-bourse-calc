using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.CreerAnnonce;

public sealed class CreerAnnonceCommandHandler(
    IAnnoncesEcriture annonces, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire, TimeProvider horloge) : IRequestHandler<CreerAnnonceCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreerAnnonceCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);

        if (c.TitreId is { } titre && !await annonces.TitreExisteAsync(titre, cancellationToken)) return Result<Guid>.Echec(SaisieAnnonce.MessageTitreIntrouvable);

        var annonce = new Annonce(c.Contenu(), c.Publier, auteur, horloge.GetUtcNow());
        if (c.Images is { } saisies)
        {
            if (saisies.Assembler(annonce) is not { } images) return Result<Guid>.Echec(SaisieAnnonce.MessageImageIntrouvable);
            annonce.DefinirImages(images);
        }

        annonces.Ajouter(annonce);
        journal.Noter(auteur, Journal.Creation, Journal.EntiteAnnonce, annonce.Id.ToString(), null, annonce.PourJournal());
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        memoire.Vider();
        return Result<Guid>.Succes(annonce.Id, c.Publier ? "Annonce publiée." : "Brouillon enregistré.");
    }
}
