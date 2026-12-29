using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CemacBourseCalc.Infrastructure.Ecriture;

public sealed class AnnoncesEcriture(CalcDbContext db) : IAnnoncesEcriture
{
    public Task<Annonce?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Annonces.Include(a => a.Images).SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> TitreExisteAsync(Guid titreId, CancellationToken ct) => db.Titres.AnyAsync(t => t.Id == titreId, ct);

    public void Ajouter(Annonce annonce) => db.Annonces.Add(annonce);
    public void Supprimer(Annonce annonce) => db.Annonces.Remove(annonce);

    public async Task<AnnonceMasquee?> TrouverMasqueeAsync(string cle, CancellationToken ct) => await db.AnnoncesMasquees.FindAsync([cle], ct);
    public void Masquer(AnnonceMasquee masquee) => db.AnnoncesMasquees.Add(masquee);
    public void Afficher(AnnonceMasquee masquee) => db.AnnoncesMasquees.Remove(masquee);
}
