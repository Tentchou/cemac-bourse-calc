using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.ObtenirEtatWouri;

public sealed class ObtenirEtatWouriQueryHandler(IReglagesWouriLecture lecture, IQuotaWouri quota)
    : IRequestHandler<ObtenirEtatWouriQuery, EtatWouriDto>
{
    public async Task<EtatWouriDto> Handle(ObtenirEtatWouriQuery q, CancellationToken cancellationToken)
    {
        var reglages = ReglagesWouriParametres.Lire(
            (await lecture.LireAsync(ReglagesWouriParametres.Cles, cancellationToken)).ToDictionary(p => p.Cle, p => p.Valeur));
        return reglages.Actif
            ? new EtatWouriDto(true, reglages.QuestionsParVisiteur, quota.Restantes(q.Visiteur, q.Adresse, reglages))
            : new EtatWouriDto(false, reglages.QuestionsParVisiteur, 0);
    }
}
