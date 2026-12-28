using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.ListerAnnoncesAdmin;

public sealed class ListerAnnoncesAdminQueryHandler(IAnnoncesLecture lecture, AnnoncesAutomatiques automatiques, TimeProvider horloge)
    : IRequestHandler<ListerAnnoncesAdminQuery, AnnoncesAdminDto>
{
    public async Task<AnnoncesAdminDto> Handle(ListerAnnoncesAdminQuery q, CancellationToken cancellationToken)
    {
        var reglages = ReglagesAnnoncesParametres.Lire(await lecture.ReglagesAsync(ReglagesAnnoncesParametres.Cles, cancellationToken));
        var masquees = await lecture.ClesMasqueesAsync(cancellationToken);
        var calculees = await automatiques.ListerAsync(HeureMarche.Jour(horloge.GetUtcNow()), reglages, cancellationToken);
        return new AnnoncesAdminDto(
            reglages,
            await lecture.ToutesAsync(cancellationToken),
            calculees.OrderByDescending(a => a.Date).Select(a => new AnnonceAutomatiqueAdminDto(a, masquees.Contains(a.Cle))).ToList());
    }
}
