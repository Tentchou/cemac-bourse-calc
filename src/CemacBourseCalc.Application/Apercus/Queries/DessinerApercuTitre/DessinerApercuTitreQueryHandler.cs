using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Apercus.Interfaces;
using CemacBourseCalc.Application.Titres.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.DessinerApercuTitre;

public sealed class DessinerApercuTitreQueryHandler(ITitresLecture titres, IDessinApercu dessin, IMemoireApercus memoire)
    : IRequestHandler<DessinerApercuTitreQuery, byte[]?>
{
    public async Task<byte[]?> Handle(DessinerApercuTitreQuery q, CancellationToken cancellationToken)
    {
        if (await titres.FicheAsync(q.Id, cancellationToken) is not { } fiche) return null;
        var (apercu, image) = ComposerApercu.Titre(fiche);
        return await memoire.LireOuDessinerAsync(apercu.Version, () => Task.FromResult(dessin.Dessiner(image, null)), cancellationToken);
    }
}
