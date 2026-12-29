using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Titres;

/// <summary>
/// La division d'une action : 1 ancienne action devient <see cref="Facteur"/> nouvelles, à partir de <see cref="DateEffet"/>.
/// Elle prend effet avec le premier cours enregistré à cette date ou après (<see cref="AppliqueLe"/>). Avant, elle se
/// corrige librement ; après, elle ne change plus. Les cours publiés ne sont jamais modifiés : ils sont ramenés à la
/// nouvelle action au moment de la lecture.
/// </summary>
public sealed class Fractionnement
{
    public const int FacteurMinimum = 2;
    public const int FacteurMaximum = 1_000;

    public Guid Id { get; private set; }
    public Guid TitreId { get; private set; }
    public int Facteur { get; private set; }
    public DateOnly DateEffet { get; private set; }
    public string LienAvis { get; private set; } = null!;

    /// <summary>La séance qui a fait prendre effet à la division ; null tant qu'elle est en attente.</summary>
    public DateOnly? AppliqueLe { get; private set; }

    private Fractionnement() { } // EF Core

    public Fractionnement(Guid titreId, int facteur, DateOnly dateEffet, string lienAvis)
    {
        if (titreId == Guid.Empty) throw new DomainException("Choisissez l'action à diviser.");
        Remplir(facteur, dateEffet, lienAvis);
        Id = Identifiant.Nouveau();
        TitreId = titreId;
    }

    public void Modifier(int facteur, DateOnly dateEffet, string lienAvis)
    {
        VerifierEnAttente();
        Remplir(facteur, dateEffet, lienAvis);
    }

    public void VerifierEnAttente()
    {
        if (AppliqueLe is { } date)
            throw new DomainException($"Cette division a pris effet avec la séance du {date:dd/MM/yyyy} : elle ne change plus.");
    }

    /// <summary>La division prend effet : la valeur nominale est divisée, le nombre de titres multiplié.</summary>
    public void Appliquer(Action action, DateOnly seance)
    {
        VerifierEnAttente();
        if (action.Id != TitreId) throw new DomainException("Cette division concerne une autre action.");
        if (seance < DateEffet) throw new DomainException("La division n'a pas encore pris effet à cette séance.");
        action.Diviser(Facteur);
        AppliqueLe = seance;
    }

    private void Remplir(int facteur, DateOnly dateEffet, string lienAvis)
    {
        if (facteur is < FacteurMinimum or > FacteurMaximum)
            throw new DomainException($"Une ancienne action devient entre {FacteurMinimum} et {FacteurMaximum} nouvelles actions.");
        if (dateEffet == default) throw new DomainException("La date d'effet est obligatoire.");
        if (!Annonce.LienValide(lienAvis)) throw new DomainException("Le lien vers l'avis doit être une adresse complète (https://…).");
        Facteur = facteur;
        DateEffet = dateEffet;
        LienAvis = lienAvis.Trim();
    }
}
