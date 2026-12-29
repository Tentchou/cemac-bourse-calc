using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Calculs.Queries.CalculerCouponCouru;
using CemacBourseCalc.Application.Calculs.Queries.CalculerRendementDividende;
using CemacBourseCalc.Application.Calculs.Queries.CalculerRendementObligation;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirEcheancier;
using CemacBourseCalc.Application.Titres.Queries.ObtenirFicheTitre;
using CemacBourseCalc.Application.Titres.Queries.ObtenirHistoriqueCours;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.LireContexteFiche;

/// <summary>Les mêmes calculs que la fiche à son ouverture : un titre, au dernier cours, négocié aujourd'hui.</summary>
public sealed class LireContexteFicheQueryHandler(ISender mediator, TimeProvider horloge) : IRequestHandler<LireContexteFicheQuery, string>
{
    public async Task<string> Handle(LireContexteFicheQuery q, CancellationToken cancellationToken)
    {
        if (await mediator.Send(new ObtenirFicheTitreQuery(q.TitreId), cancellationToken) is not { } fiche) return string.Empty;
        var historique = await mediator.Send(new ObtenirHistoriqueCoursQuery(q.TitreId), cancellationToken) ?? [];
        var chiffres = new ChiffresFiche(fiche, historique);

        if (fiche.DernierCours is not > 0) return ContexteFiche.Construire(chiffres);
        var cours = fiche.DernierCours.Value;

        if (fiche.Obligation is not { } o)
        {
            var dividende = await mediator.Send(new CalculerRendementDividendeQuery(q.TitreId, cours), cancellationToken);
            return ContexteFiche.Construire(chiffres with { Dividende = dividende.Valeur });
        }

        var jour = JourDeSeance(HeureMarche.Jour(horloge.GetUtcNow()));
        if (jour < o.DateJouissance || jour >= o.DateEcheance) return ContexteFiche.Construire(chiffres);
        var couru = await mediator.Send(new CalculerCouponCouruQuery(q.TitreId, jour, 1, cours), cancellationToken);
        var rendement = await mediator.Send(new CalculerRendementObligationQuery(q.TitreId, jour, cours), cancellationToken);
        var echeancier = await mediator.Send(new ObtenirEcheancierQuery(q.TitreId, 1, jour), cancellationToken);
        return ContexteFiche.Construire(chiffres with { Couru = couru.Valeur, Rendement = rendement.Valeur, Echeancier = echeancier.Valeur });
    }

    /// <summary>Un week-end recule au vendredi, comme sur la fiche.</summary>
    private static DateOnly JourDeSeance(DateOnly jour) => jour.DayOfWeek switch
    {
        DayOfWeek.Saturday => jour.AddDays(-1),
        DayOfWeek.Sunday => jour.AddDays(-2),
        _ => jour,
    };
}
