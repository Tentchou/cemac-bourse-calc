using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Domain.Titres;
using FluentValidation;

namespace CemacBourseCalc.Application.Fractionnements.Common;

/// <summary>Ce que l'administration saisit, à la création comme à la correction : mêmes champs, mêmes règles.</summary>
public interface ISaisieFractionnement
{
    int Facteur { get; }
    DateOnly DateEffet { get; }
    string? LienAvis { get; }
}

public static class SaisieFractionnement
{
    public const string MessageIntrouvable = "Cette division n'existe plus : rechargez la liste.";

    /// <summary>Le changement se fait avec le premier bulletin : un cours déjà enregistré après la date serait faux.</summary>
    public static async Task<string?> RefusDateAsync(IFractionnementsEcriture ecriture, Guid titreId, DateOnly date, CancellationToken ct) =>
        await ecriture.CoursDepuisAsync(titreId, date, ct)
            ? $"Un cours est déjà enregistré le {date:dd/MM/yyyy} ou après : choisissez une date plus récente que la dernière séance."
            : null;

    public static object PourJournal(this Fractionnement f) => new { f.TitreId, f.Facteur, f.DateEffet, f.LienAvis, f.AppliqueLe };
}

public sealed class SaisieFractionnementValidator : AbstractValidator<ISaisieFractionnement>
{
    public SaisieFractionnementValidator()
    {
        RuleFor(c => c.Facteur).InclusiveBetween(Fractionnement.FacteurMinimum, Fractionnement.FacteurMaximum)
            .WithMessage($"Une ancienne action devient entre {Fractionnement.FacteurMinimum} et {Fractionnement.FacteurMaximum} nouvelles actions.");
        RuleFor(c => c.DateEffet).NotEmpty().WithMessage("La date d'effet est obligatoire.");
        RuleFor(c => c.LienAvis).Must(Annonce.LienValide).WithMessage("Le lien vers l'avis doit être une adresse complète (https://…).");
    }
}
