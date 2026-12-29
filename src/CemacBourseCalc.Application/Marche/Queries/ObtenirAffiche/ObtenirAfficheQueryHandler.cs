using CemacBourseCalc.Application.Calculs.Common;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Marche.Queries.ObtenirAffiche;

/// <summary>
/// Les mêmes calculs que la fiche d'un titre, faits une fois puis gardés en mémoire. Un titre qu'on ne sait pas
/// calculer (jamais coté, arrivé à échéance, sans dividende) n'est pas montré ; les autres le restent.
/// </summary>
public sealed class ObtenirAfficheQueryHandler(IAfficheLecture affiche, ILectureCalculs calculs, IMemoireAffiche memoire)
    : IRequestHandler<ObtenirAfficheQuery, IReadOnlyList<AfficheTitreDto>>
{
    /// <summary>La quantité de l'exemple : 100 titres, comme sur le reste du site.</summary>
    public const int Quantite = 100;

    /// <summary>Borne de lecture du calendrier : un délai de règlement ne dépasse jamais quelques semaines.</summary>
    private const int FenetreCalendrierJours = 60;

    public async Task<IReadOnlyList<AfficheTitreDto>> Handle(ObtenirAfficheQuery q, CancellationToken cancellationToken)
    {
        if (memoire.Lire() is { } gardes) return gardes;

        var titres = await affiche.TitresAsync(cancellationToken);
        var delai = await ReglesPlace.DelaiReglementAsync(calculs, cancellationToken);
        var resultat = new List<AfficheTitreDto>(titres.Count);
        foreach (var titre in titres)
        {
            if (titre is not { Cours: { } cours, DateSeance: { } seance }) continue;
            try
            {
                var obligation = titre.TypeTitre == nameof(TypeTitre.Obligation) && delai is { } d
                    ? await ObligationAsync(titre.Id, cours, seance, d, cancellationToken) : null;
                var action = titre.TypeTitre == nameof(TypeTitre.Action) ? await ActionAsync(titre.Id, cours, cancellationToken) : null;
                if (obligation is null && action is null) continue;
                resultat.Add(new AfficheTitreDto(titre.Id, titre.Isin, titre.Nom, titre.Emetteur, titre.Pays, cours, seance, obligation, action));
            }
            catch (DomainException)
            {
                // Titre arrivé à échéance ou caractéristiques incomplètes : il quitte l'affiche.
            }
        }

        memoire.Garder(resultat);
        return resultat;
    }

    private async Task<AfficheObligationDto?> ObligationAsync(Guid id, decimal cours, DateOnly seance, int delai, CancellationToken ct)
    {
        if (await calculs.ObligationAsync(id, ct) is not { } o) return null;
        var nonOuvres = await calculs.JoursNonOuvresAsync(seance, seance.AddDays(FenetreCalendrierJours), ct);
        var reglement = JoursOuvres.DateReglement(seance, delai, nonOuvres);

        var prix = PrixPleinCoupon.Calculer(o, reglement, Quantite, cours);
        var rendement = RendementObligation.Calculer(o, reglement, cours);
        // Par année d'échéance prévue : un report au jour ouvré suivant ne change pas l'année montrée.
        var paiements = Echeancier.Calculer(o, Quantite, nonOuvres, reglement).Lignes
            .GroupBy(l => l.DateTheorique.Year)
            .OrderBy(g => g.Key)
            .Select(g => new PaiementsAnneeDto(g.Key, g.Sum(l => l.Coupon), g.Sum(l => l.Capital)))
            .ToList();

        return new AfficheObligationDto(Quantite, prix.PrixPiedCouponTotal, prix.CouponCouru.Total, prix.PrixPleinCouponTotal,
            rendement.RendementActuariel, paiements);
    }

    private async Task<AfficheActionDto?> ActionAsync(Guid id, decimal cours, CancellationToken ct)
    {
        if (await calculs.DernierDividendeAsync(id, ct) is not { Exercice: { } exercice, Brut: { } brut } lu) return null;
        var r = RendementDividende.Calculer(cours, exercice, brut, lu.Net);
        return new AfficheActionDto(r.Exercice, r.DividendeBrut, r.RendementBrut);
    }
}
