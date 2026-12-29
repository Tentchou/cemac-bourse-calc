using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Apercus.Dtos;
using CemacBourseCalc.Application.Titres.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.LireApercuTitre;

public sealed class LireApercuTitreQueryHandler(ITitresLecture titres) : IRequestHandler<LireApercuTitreQuery, ApercuDto?>
{
    public async Task<ApercuDto?> Handle(LireApercuTitreQuery q, CancellationToken cancellationToken) =>
        await titres.FicheAsync(q.Id, cancellationToken) is { } fiche ? ComposerApercu.Titre(fiche).Apercu : null;
}
