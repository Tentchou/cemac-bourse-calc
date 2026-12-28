using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Annonces;

/// <summary>Une annonce automatique que l'administrateur a cachée, repérée par sa clé (« seance:2026-12-24 »).</summary>
public sealed class AnnonceMasquee
{
    public const int CleMaximum = 60;

    public string Cle { get; private set; } = null!;
    public Guid MasqueeParId { get; private set; }
    public DateTimeOffset MasqueeLe { get; private set; }

    private AnnonceMasquee() { } // EF Core

    public AnnonceMasquee(string cle, Guid auteurId, DateTimeOffset maintenant)
    {
        if (string.IsNullOrWhiteSpace(cle) || cle.Length > CleMaximum) throw new DomainException("La clé de l'annonce n'est pas valable.");
        if (auteurId == Guid.Empty) throw new DomainException("L'auteur est obligatoire.");
        Cle = cle;
        MasqueeParId = auteurId;
        MasqueeLe = Horodatage.EnUtc(maintenant);
    }
}
