using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.LireAnnonce;

public sealed class LireAnnonceQueryHandler(IAnnoncesLecture lecture) : IRequestHandler<LireAnnonceQuery, AnnonceEntiereDto?>
{
    public Task<AnnonceEntiereDto?> Handle(LireAnnonceQuery q, CancellationToken cancellationToken) => lecture.LireAsync(q.Id, cancellationToken);
}
