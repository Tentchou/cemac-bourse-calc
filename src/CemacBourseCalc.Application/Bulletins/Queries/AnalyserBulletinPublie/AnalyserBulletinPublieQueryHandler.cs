using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletinPublie;

public sealed class AnalyserBulletinPublieQueryHandler(ISourceBulletins source, ISender mediator)
    : IRequestHandler<AnalyserBulletinPublieQuery, Result<BulletinAnalyseDto>>
{
    public static string MessageLienFaux(DateOnly annoncee, DateOnly duPdf) =>
        $"Lien faux sur le site de la BVMAC : le PDF annoncé pour le {annoncee:dd/MM/yyyy} est celui du {duPdf:dd/MM/yyyy}. Téléchargez le bon PDF sur le site de la BVMAC, puis déposez-le ici.";

    public async Task<Result<BulletinAnalyseDto>> Handle(AnalyserBulletinPublieQuery q, CancellationToken cancellationToken)
    {
        var liste = await source.ListerAsync(cancellationToken);
        if (!liste.Reussi) return Result<BulletinAnalyseDto>.Echec(liste.Message!);

        var publie = liste.Valeur!.FirstOrDefault(b => b.DateSeance == q.DateSeance);
        if (publie is null)
            return Result<BulletinAnalyseDto>.Echec($"Le site de la BVMAC ne liste pas de bulletin pour le {q.DateSeance:dd/MM/yyyy}.");

        var pdf = await source.TelechargerAsync(publie, cancellationToken);
        if (!pdf.Reussi) return Result<BulletinAnalyseDto>.Echec(pdf.Message!);
        var analyse = await mediator.Send(new AnalyserBulletinQuery(pdf.Valeur!), cancellationToken);
        // Lien faux du site : le PDF annoncé porte une autre séance. Ne pas l'ouvrir sous cette date.
        return analyse.Reussi && analyse.Valeur!.DateSeance != q.DateSeance
            ? Result<BulletinAnalyseDto>.Echec(MessageLienFaux(q.DateSeance, analyse.Valeur.DateSeance))
            : analyse;
    }
}
