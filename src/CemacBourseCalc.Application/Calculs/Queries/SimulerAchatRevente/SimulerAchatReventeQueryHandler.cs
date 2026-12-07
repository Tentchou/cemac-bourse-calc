using System.Globalization;
using CemacBourseCalc.Application.Calculs.Common;
using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Calculs.Queries.SimulerAchatRevente;

public sealed class SimulerAchatReventeQueryHandler(ILectureCalculs lecture)
    : IRequestHandler<SimulerAchatReventeQuery, Result<SimulationDto>>
{
    /// <summary>Marge de lecture du calendrier : un règlement ou un report ne dépasse jamais quelques semaines.</summary>
    private const int MargeCalendrierJours = 60;

    public async Task<Result<SimulationDto>> Handle(SimulerAchatReventeQuery q, CancellationToken cancellationToken)
    {
        var obligation = await lecture.ObligationAsync(q.TitreId, cancellationToken);
        if (obligation is null)
            return Result<SimulationDto>.Echec("Ce titre n'existe pas ou n'est pas une obligation.");

        if (await ReglesPlace.DelaiReglementAsync(lecture, cancellationToken) is not { } delai)
            return Result<SimulationDto>.Echec(ReglesPlace.MessageDelaiAbsent);
        if (!await ReglesPlace.ReportPrisEnChargeAsync(lecture, cancellationToken))
            return Result<SimulationDto>.Echec(ReglesPlace.MessageReportInconnu);
        if (await FraisPlace.LireAsync(lecture, cancellationToken) is not { } place)
            return Result<SimulationDto>.Echec(FraisPlace.MessageTauxAbsents);

        var tauxSdb = q.TauxSdb ?? place.CommissionSdb;
        if (tauxSdb > place.CommissionSdbMaximum)
            return Result<SimulationDto>.Echec(
                $"La commission SDB ne peut pas dépasser {place.CommissionSdbMaximum.ToString(CultureInfo.GetCultureInfo("fr-FR"))} % du montant brut.");

        var taux = new TauxFraisBourse(tauxSdb, q.TauxTva ?? place.TvaSurSdb, place.CommissionBvmac, place.PartCosumaf, q.TauxBr ?? place.CommissionBrVente);

        // Une seule lecture du calendrier : de l'achat jusqu'à l'échéance du titre (reports compris).
        var debut = q.DateNegociationAchat < obligation.DateJouissance ? q.DateNegociationAchat : obligation.DateJouissance;
        var finCalendrier = obligation.DateEcheance.AddDays(MargeCalendrierJours);
        if (q.DateNegociationVente is { } dv && dv.AddDays(MargeCalendrierJours) > finCalendrier) finCalendrier = dv.AddDays(MargeCalendrierJours);
        var nonOuvres = await lecture.JoursNonOuvresAsync(debut, finCalendrier, cancellationToken);

        var reglementAchat = JoursOuvres.DateReglement(q.DateNegociationAchat, delai, nonOuvres);
        (DateOnly, decimal)? vente = q.DateNegociationVente is { } dateVente
            ? (JoursOuvres.DateReglement(dateVente, delai, nonOuvres), q.CoursVente!.Value)
            : null;

        try
        {
            var r = SimulationAchatRevente.Calculer(obligation, q.Quantite, reglementAchat, q.CoursAchat, vente, taux, nonOuvres);
            return Result<SimulationDto>.Succes(new SimulationDto(
                obligation.Nom, r.Quantite, delai,
                new FraisBourseDto(taux.CommissionSdb, place.CommissionSdbMaximum, taux.TvaSurSdb, taux.CommissionBvmac, taux.PartCosumaf, taux.CommissionBrVente),
                Operation(q.DateNegociationAchat, r.Achat),
                r.Flux.Select(f => new FluxPercuDto(f.DateTheorique, f.DatePaiement, f.Coupon, f.Capital, f.Total)).ToList(),
                r.Vente is { } v ? Operation(q.DateNegociationVente!.Value, v) : null,
                r.DateFin, r.Decaisse, r.Encaisse, r.Gain, r.JoursDetention, r.RendementNetAnnuel));
        }
        catch (DomainException e)
        {
            return Result<SimulationDto>.Echec(e.Message);
        }
    }

    private static OperationSimuleeDto Operation(DateOnly negociation, OperationSimulee o) => new(
        negociation, o.DateReglement, o.Cours, o.MontantBrut, o.CouponCouru,
        new FraisOperationDto(o.Frais.CommissionSdb, o.Frais.TvaSurSdb, o.Frais.CommissionBvmac, o.Frais.DontCosumaf, o.Frais.CommissionBr, o.Frais.Total),
        o.Total);
}
