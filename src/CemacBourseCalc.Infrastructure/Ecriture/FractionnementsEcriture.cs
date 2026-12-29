using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Domain.Titres;
using CemacBourseCalc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CemacBourseCalc.Infrastructure.Ecriture;

public sealed class FractionnementsEcriture(CalcDbContext db) : IFractionnementsEcriture
{
    public Task<Fractionnement?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Fractionnements.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<Fractionnement?> EnAttenteAsync(Guid titreId, CancellationToken ct) =>
        db.Fractionnements.FirstOrDefaultAsync(f => f.TitreId == titreId && f.AppliqueLe == null, ct);

    public Task<bool> DejaDiviseeAsync(Guid titreId, CancellationToken ct) =>
        db.Fractionnements.AnyAsync(f => f.TitreId == titreId && f.AppliqueLe != null, ct);

    public Task<bool> CoursDepuisAsync(Guid titreId, DateOnly date, CancellationToken ct) =>
        db.Cours.AnyAsync(c => c.TitreId == titreId && c.DateSeance >= date, ct);

    public void Ajouter(Fractionnement fractionnement) => db.Fractionnements.Add(fractionnement);
    public void Supprimer(Fractionnement fractionnement) => db.Fractionnements.Remove(fractionnement);
}
