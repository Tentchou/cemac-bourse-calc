using CemacBourseCalc.Application.Fractionnements.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Fractionnements.Queries.ListerFractionnements;

public sealed record ListerFractionnementsQuery : IRequest<IReadOnlyList<FractionnementAdminDto>>;
