using CemacBourseCalc.Application.Fractionnements.Dtos;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Queries.ListerFractionnements;

public sealed class ListerFractionnementsQueryHandler(IFractionnementsLecture lecture)
    : IRequestHandler<ListerFractionnementsQuery, IReadOnlyList<FractionnementAdminDto>>
{
    public Task<IReadOnlyList<FractionnementAdminDto>> Handle(ListerFractionnementsQuery request, CancellationToken cancellationToken) =>
        lecture.ToutesAsync(cancellationToken);
}
