using CemacBourseCalc.Application.Calculs.Common;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;

/// <summary>
/// Calcule l'échéancier de chaque obligation (même règle que la fiche du titre) et garde les paiements de la période.
/// Deux lectures en base au total : les obligations, puis les jours non ouvrés de toute la plage utile.
/// </summary>
public sealed class ObtenirCalendrierPaiementsQueryHandler(ILectureCalendrier calendrier, ILectureCalculs lecture)
    : IRequestHandler<ObtenirCalendrierPaiementsQuery, Result<CalendrierPaiementsDto>>
{
    /// <summary>Marge de lecture du calendrier après la dernière échéance : un report ne dépasse jamais quelques jours.</summary>
    private const int MargeCalendrierJours = 30;

    public async Task<Result<CalendrierPaiementsDto>> Handle(ObtenirCalendrierPaiementsQuery q, CancellationToken cancellationToken)
    {
        if (!await ReglesPlace.ReportPrisEnChargeAsync(lecture, cancellationToken))
            return Result<CalendrierPaiementsDto>.Echec(ReglesPlace.MessageReportInconnu);

        var obligations = await calendrier.ObligationsAsync(cancellationToken);
        if (obligations.Count == 0)
            return Result<CalendrierPaiementsDto>.Succes(new CalendrierPaiementsDto(q.Du, q.Au, []));

        var debut = obligations.Min(o => o.Caracteristiques.DateJouissance);
        var fin = obligations.Max(o => o.Caracteristiques.DateEcheance).AddDays(MargeCalendrierJours);
        var nonOuvres = await lecture.JoursNonOuvresAsync(debut, fin, cancellationToken);

        var paiements = new List<PaiementCalendrierDto>();
        foreach (var o in obligations)
        {
            ResultatEcheancier r;
            try
            {
                r = Echeancier.Calculer(o.Caracteristiques, 1, nonOuvres, null);
            }
            catch (DomainException)
            {
                continue; // Une fiche incomplète n'empêche pas d'afficher les autres titres.
            }

            paiements.AddRange(r.Lignes
                .Where(l => l.DatePaiement >= q.Du && l.DatePaiement <= q.Au)
                .Select(l => new PaiementCalendrierDto(
                    o.TitreId, o.Caracteristiques.Nom, o.Pays, l.DatePaiement, l.NominalDebutParTitre,
                    l.CouponParTitre, l.CapitalParTitre, l.CouponParTitre + l.CapitalParTitre,
                    l.NominalRestantApresParTitre == 0m)));
        }

        return Result<CalendrierPaiementsDto>.Succes(new CalendrierPaiementsDto(
            q.Du, q.Au,
            paiements.OrderBy(p => p.DatePaiement).ThenBy(p => p.Titre, StringComparer.Ordinal).ToList()));
    }
}
