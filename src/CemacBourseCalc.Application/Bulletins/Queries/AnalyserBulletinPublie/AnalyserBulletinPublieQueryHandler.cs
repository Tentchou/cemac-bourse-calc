using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletinPublie;

public sealed class AnalyserBulletinPublieQueryHandler(ISourceBulletins source, ISender mediator)
    : IRequestHandler<AnalyserBulletinPublieQuery, Result<BulletinAnalyseDto>>
{
    public async Task<Result<BulletinAnalyseDto>> Handle(AnalyserBulletinPublieQuery q, CancellationToken cancellationToken)
    {
        var liste = await source.ListerAsync(cancellationToken);
        if (!liste.Reussi) return Result<BulletinAnalyseDto>.Echec(liste.Message!);

        var publie = liste.Valeur!.FirstOrDefault(b => b.DateSeance == q.DateSeance);
        if (publie is null)
            return Result<BulletinAnalyseDto>.Echec($"Le site de la BVMAC ne liste pas de bulletin pour le {q.DateSeance:dd/MM/yyyy}.");

        var pdf = await source.TelechargerAsync(publie, cancellationToken);
        return pdf.Reussi
            ? await mediator.Send(new AnalyserBulletinQuery(pdf.Valeur!), cancellationToken)
            : Result<BulletinAnalyseDto>.Echec(pdf.Message!);
    }
}
