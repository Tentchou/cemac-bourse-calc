using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.LireImageAnnonce;

public sealed class LireImageAnnonceQueryHandler(IAnnoncesLecture lecture) : IRequestHandler<LireImageAnnonceQuery, ImageAnnonceDto?>
{
    public Task<ImageAnnonceDto?> Handle(LireImageAnnonceQuery q, CancellationToken cancellationToken) =>
        lecture.ImageAsync(q.ImageId, q.PublieesSeulement, cancellationToken);
}
