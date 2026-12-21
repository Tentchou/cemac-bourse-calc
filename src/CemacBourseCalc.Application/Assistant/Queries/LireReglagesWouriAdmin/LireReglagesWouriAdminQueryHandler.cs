using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.LireReglagesWouriAdmin;

public sealed class LireReglagesWouriAdminQueryHandler(IReglagesWouriLecture lecture)
    : IRequestHandler<LireReglagesWouriAdminQuery, ReglagesWouriAdminDto>
{
    public async Task<ReglagesWouriAdminDto> Handle(LireReglagesWouriAdminQuery q, CancellationToken cancellationToken)
    {
        var lus = await lecture.LireAsync(ReglagesWouriParametres.Cles, cancellationToken);
        var r = ReglagesWouriParametres.Lire(lus.ToDictionary(p => p.Cle, p => p.Valeur));
        var derniere = lus.Where(p => p.ModifieLe is not null).MaxBy(p => p.ModifieLe);
        return new ReglagesWouriAdminDto(r.Actif, r.QuestionsParVisiteur, r.QuestionsParAdresse, r.QuestionsTotal,
            derniere?.ModifieLe, derniere?.ModifiePar);
    }
}
