using CemacBourseCalc.Application.Place.Common;
using CemacBourseCalc.Application.Place.Dtos;
using CemacBourseCalc.Application.Place.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Place.Queries.LireFraisBourseAdmin;

public sealed class LireFraisBourseAdminQueryHandler(IFraisBourseLecture lecture)
    : IRequestHandler<LireFraisBourseAdminQuery, IReadOnlyList<TauxFraisAdminDto>>
{
    public async Task<IReadOnlyList<TauxFraisAdminDto>> Handle(LireFraisBourseAdminQuery q, CancellationToken cancellationToken)
    {
        var existants = (await lecture.LireAsync(TauxFraisParametres.Cles, cancellationToken)).ToDictionary(t => t.Cle);
        return TauxFraisParametres.Cles
            .Select(cle => existants.GetValueOrDefault(cle) ?? new TauxFraisAdminDto(cle, TauxFraisParametres.Libelle(cle), null, null, null))
            .ToList();
    }
}
