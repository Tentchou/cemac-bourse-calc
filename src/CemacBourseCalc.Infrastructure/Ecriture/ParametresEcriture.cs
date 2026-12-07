using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Domain.Place;
using CemacBourseCalc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CemacBourseCalc.Infrastructure.Ecriture;

public sealed class ParametresEcriture(CalcDbContext db) : IParametresEcriture
{
    public async Task<IReadOnlyList<Parametre>> ListerAsync(IReadOnlyCollection<string> cles, CancellationToken ct) =>
        await db.Parametres.Where(p => cles.Contains(p.Cle)).ToListAsync(ct);

    public void Ajouter(Parametre parametre) => db.Parametres.Add(parametre);
}
