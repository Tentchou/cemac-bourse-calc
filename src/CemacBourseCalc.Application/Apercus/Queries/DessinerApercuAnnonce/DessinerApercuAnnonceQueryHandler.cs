using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Apercus.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.DessinerApercuAnnonce;

public sealed class DessinerApercuAnnonceQueryHandler(IAnnoncesLecture annonces, IDessinApercu dessin, IMemoireApercus memoire)
    : IRequestHandler<DessinerApercuAnnonceQuery, byte[]?>
{
    public async Task<byte[]?> Handle(DessinerApercuAnnonceQuery q, CancellationToken cancellationToken)
    {
        if (await annonces.LireAsync(q.Id, cancellationToken) is not { } annonce) return null;
        var (apercu, image) = ComposerApercu.Annonce(annonce);
        return await memoire.LireOuDessinerAsync(apercu.Version, async () =>
        {
            var photo = ComposerApercu.PhotoDe(annonce) is { } id ? await annonces.ImageAsync(id, true, cancellationToken) : null;
            return dessin.Dessiner(image, photo?.Contenu);
        }, cancellationToken);
    }
}
