using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.ModifierAnnonce;

public sealed class ModifierAnnonceCommandHandler(
    IAnnoncesEcriture annonces, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire, TimeProvider horloge) : IRequestHandler<ModifierAnnonceCommand, Result<Guid>>
{
    public const string MessageIntrouvable = "Cette annonce n'existe plus.";

    public async Task<Result<Guid>> Handle(ModifierAnnonceCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<Guid>.Echec(Journal.MessageSessionRequise);
        if (await annonces.TrouverAsync(c.Id, cancellationToken) is not { } annonce) return Result<Guid>.Echec(MessageIntrouvable);
        if (c.TitreId is { } titre && !await annonces.TitreExisteAsync(titre, cancellationToken)) return Result<Guid>.Echec(SaisieAnnonce.MessageTitreIntrouvable);

        var avant = annonce.PourJournal();
        annonce.Modifier(c.Contenu(), c.Publier, auteur, horloge.GetUtcNow());
        if (c.Images is { } saisies)
        {
            if (saisies.Assembler(annonce) is not { } images) return Result<Guid>.Echec(SaisieAnnonce.MessageImageIntrouvable);
            annonce.DefinirImages(images);
        }

        journal.Noter(auteur, Journal.Modification, Journal.EntiteAnnonce, annonce.Id.ToString(), avant, annonce.PourJournal());
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        memoire.Vider();
        return Result<Guid>.Succes(annonce.Id, c.Publier ? "Annonce publiée." : "Brouillon enregistré : l'annonce n'est pas sur le site.");
    }
}
