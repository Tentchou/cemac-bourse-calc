using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Apercus.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.LireApercuAnnonce;

public sealed class LireApercuAnnonceQueryHandler(IAnnoncesLecture annonces) : IRequestHandler<LireApercuAnnonceQuery, ApercuDto?>
{
    public async Task<ApercuDto?> Handle(LireApercuAnnonceQuery q, CancellationToken cancellationToken) =>
        await annonces.LireAsync(q.Id, cancellationToken) is { } annonce ? ComposerApercu.Annonce(annonce).Apercu : null;
}
