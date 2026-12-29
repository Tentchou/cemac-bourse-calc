using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Domain.Communs;
using MediatR;

namespace CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;

/// <summary>Trois lectures courtes (séances voisines, synthèse, cours du jour), puis le résumé calculé ici.</summary>
public sealed class ObtenirResumeSeanceQueryHandler(IResumeSeanceLecture lecture) : IRequestHandler<ObtenirResumeSeanceQuery, ResumeSeanceDto?>
{
    public async Task<ResumeSeanceDto?> Handle(ObtenirResumeSeanceQuery q, CancellationToken cancellationToken)
    {
        if (await lecture.VoisinesAsync(q.Date, cancellationToken) is not { } voisines) return null;
        var synthese = await lecture.SyntheseAsync(voisines.Seance, cancellationToken);
        var cours = await lecture.CoursAsync(voisines.Seance, cancellationToken);
        return Resumer(voisines, synthese, cours);
    }

    /// <summary>Le calcul du résumé, sans base : testé seul.</summary>
    public static ResumeSeanceDto Resumer(SeancesVoisines voisines, SyntheseSeanceLue? synthese, IReadOnlyList<CoursDuJour> cours)
    {
        var divisions = cours
            .Where(c => c.Division > 1)
            .OrderBy(c => c.Nom, StringComparer.CurrentCulture)
            .Select(c => new DivisionSeanceDto(c.TitreId, c.Nom, c.Division, c.CoursPrecedent, c.Cours))
            .ToList();

        var mouvements = cours
            .Where(c => c is { Division: 1, Cours: > 0m, CoursPrecedent: > 0m } && c.Cours != c.CoursPrecedent)
            .Select(c => new MouvementSeanceDto(c.TitreId, c.Nom, c.TypeTitre, c.CoursPrecedent!.Value, c.Cours!.Value,
                Math.Round((c.Cours.Value / c.CoursPrecedent.Value - 1m) * 100m, 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(m => Math.Abs(m.Apres / m.Avant - 1m))
            .ThenBy(m => m.Nom, StringComparer.CurrentCulture)
            .ToList();

        var echanges = cours
            .Where(c => c.Volume > 0)
            .Select(c => new EchangeSeanceDto(c.TitreId, c.Nom, c.TypeTitre, c.Volume!.Value, Montant(c)))
            .OrderByDescending(e => e.Montant ?? -1m)
            .ThenByDescending(e => e.Volume)
            .ToList();

        var bouge = mouvements.Select(m => m.TitreId).Concat(divisions.Select(d => d.TitreId)).ToHashSet();
        var stables = cours
            .Where(c => !bouge.Contains(c.TitreId))
            .OrderBy(c => c.TypeTitre == nameof(TypeTitre.Action) ? 0 : 1)
            .ThenBy(c => c.Nom, StringComparer.CurrentCulture)
            .Select(c => new TitreStableDto(c.TitreId, c.Nom, c.TypeTitre))
            .ToList();

        return new ResumeSeanceDto(
            voisines.Seance, voisines.Precedente, voisines.Suivante, voisines.Seance == voisines.Derniere,
            synthese?.NumeroBulletin, synthese?.Indice, synthese?.VariationIndice, synthese?.NombreTransactions,
            echanges.Sum(e => e.Volume),
            synthese?.ValeurActions ?? Somme(echanges, nameof(TypeTitre.Action)),
            synthese?.ValeurObligations ?? Somme(echanges, nameof(TypeTitre.Obligation)),
            mouvements.Count(m => m.Variation > 0m), mouvements.Count(m => m.Variation < 0m),
            mouvements, echanges, stables, divisions);
    }

    private static decimal? Montant(CoursDuJour c)
    {
        if (c is not { Cours: { } prix, Volume: { } volume }) return null;
        if (c.TypeTitre == nameof(TypeTitre.Action)) return prix * volume;
        if (!c.InFine || c.Nominal is not { } nominal) return null;
        return Math.Round(nominal * prix / 100m + (c.CouponCouruPublie ?? 0m), 2, MidpointRounding.AwayFromZero) * volume;
    }

    /// <summary>La somme des montants d'un type ; null si l'un d'eux n'est pas connu.</summary>
    private static decimal? Somme(IReadOnlyList<EchangeSeanceDto> echanges, string type)
    {
        var duType = echanges.Where(e => e.TypeTitre == type).ToList();
        return duType.Any(e => e.Montant is null) ? null : duType.Sum(e => e.Montant!.Value);
    }
}
