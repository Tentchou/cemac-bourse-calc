using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Domain.Place;
using CemacBourseCalc.Infrastructure.Persistence;

namespace CemacBourseCalc.Infrastructure.Ecriture;

public sealed class SeancesEcriture(CalcDbContext db) : ISeancesEcriture
{
    public async Task<Seance?> TrouverAsync(DateOnly dateSeance, CancellationToken ct) => await db.Seances.FindAsync([dateSeance], ct);

    public void Ajouter(Seance seance) => db.Seances.Add(seance);
}
