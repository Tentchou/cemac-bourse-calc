using CemacBourseCalc.Application.Calculs.Common;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.ObtenirFraisBourse;

public sealed class ObtenirFraisBourseQueryHandler(ILectureCalculs lecture)
    : IRequestHandler<ObtenirFraisBourseQuery, Result<FraisBourseDto>>
{
    public async Task<Result<FraisBourseDto>> Handle(ObtenirFraisBourseQuery q, CancellationToken cancellationToken) =>
        await FraisPlace.LireAsync(lecture, cancellationToken) is { } t
            ? Result<FraisBourseDto>.Succes(new FraisBourseDto(
                t.CommissionSdb, t.CommissionSdbMaximum, t.TvaSurSdb, t.CommissionBvmac, t.PartCosumaf, t.CommissionBrVente))
            : Result<FraisBourseDto>.Echec(FraisPlace.MessageTauxAbsents);
}
