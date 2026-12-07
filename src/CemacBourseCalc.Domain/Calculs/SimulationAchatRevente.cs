using CemacBourseCalc.Domain.Communs;

namespace CemacBourseCalc.Domain.Calculs;

/// <summary>Un achat ou une vente de la simulation : le titre, le coupon couru, les frais, et le total.</summary>
public sealed record OperationSimulee(
    SensOperation Sens,
    DateOnly DateReglement,
    decimal Cours,
    decimal MontantBrut,
    decimal CouponCouru,
    FraisOperation Frais,
    decimal Total);

/// <summary>Une échéance perçue pendant la détention (coupon et/ou capital remboursé).</summary>
public sealed record FluxPercu(DateOnly DateTheorique, DateOnly DatePaiement, decimal Coupon, decimal Capital, decimal Total);

public sealed record ResultatSimulation(
    int Quantite,
    OperationSimulee Achat,
    IReadOnlyList<FluxPercu> Flux,
    OperationSimulee? Vente,
    DateOnly DateFin,
    decimal Decaisse,
    decimal Encaisse,
    decimal Gain,
    int JoursDetention,
    decimal RendementNetAnnuel);

/// <summary>
/// Simulation pédagogique : acheter une obligation, toucher ses échéances, puis la revendre (ou la garder
/// jusqu'à l'échéance). Toutes les dates sont des dates de règlement.
///
///   payé à l'achat   = montant brut + coupon couru + frais d'achat
///   reçu à la vente  = montant brut + coupon couru − frais de vente
///   échéances reçues = celles postérieures au règlement de l'achat, jusqu'au règlement de la vente inclus
///                      (un coupon qui tombe le jour du règlement de la vente revient encore au vendeur)
///   gain             = tout ce qui est reçu − ce qui est payé
///   rendement net/an = gain / payé / (jours de détention / 365)
/// </summary>
public static class SimulationAchatRevente
{
    public const int JoursAnnee = 365;

    public static ResultatSimulation Calculer(
        CaracteristiquesObligation o,
        int quantite,
        DateOnly reglementAchat,
        decimal coursAchat,
        (DateOnly Reglement, decimal Cours)? vente,
        TauxFraisBourse taux,
        IReadOnlySet<DateOnly> nonOuvres)
    {
        if (reglementAchat < o.DateJouissance)
            throw new DomainException($"Le titre {o.Nom} ne porte intérêt qu'à partir du {o.DateJouissance:dd/MM/yyyy} : choisissez un achat après cette date.");
        if (vente is { } v)
        {
            if (v.Reglement <= reglementAchat)
                throw new DomainException("La revente doit être réglée après l'achat : choisissez une date de revente plus tardive.");
            if (v.Reglement >= o.DateEcheance)
                throw new DomainException($"Le titre {o.Nom} est remboursé le {o.DateEcheance:dd/MM/yyyy} : la revente doit être réglée avant.");
        }

        var achat = Operation(o, quantite, reglementAchat, coursAchat, taux, SensOperation.Achat);

        var lignes = Echeancier.Calculer(o, quantite, nonOuvres, reglementAchat).Lignes;
        var flux = lignes
            .Where(l => vente is not { } vv || l.DateTheorique <= vv.Reglement)
            .Select(l => new FluxPercu(l.DateTheorique, l.DatePaiement, l.Coupon, l.Capital, l.Total))
            .ToList();

        OperationSimulee? operationVente = vente is { } w
            ? Operation(o, quantite, w.Reglement, w.Cours, taux, SensOperation.Vente)
            : null;

        var fin = operationVente?.DateReglement ?? lignes[^1].DatePaiement;
        var encaisse = flux.Sum(f => f.Total) + (operationVente?.Total ?? 0m);
        var gain = encaisse - achat.Total;
        var jours = fin.DayNumber - reglementAchat.DayNumber;
        var rendement = jours > 0 && achat.Total > 0m
            ? decimal.Round(gain / achat.Total / (jours / (decimal)JoursAnnee) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new ResultatSimulation(quantite, achat, flux, operationVente, fin, achat.Total, encaisse, gain, jours, rendement);
    }

    private static OperationSimulee Operation(
        CaracteristiquesObligation o, int quantite, DateOnly reglement, decimal cours, TauxFraisBourse taux, SensOperation sens)
    {
        var prix = PrixPleinCoupon.Calculer(o, reglement, quantite, cours);
        var brut = prix.PrixPiedCouponTotal;
        var couponCouru = prix.CouponCouru.Total;
        var frais = FraisBourse.Calculer(brut, taux, sens);
        var total = sens == SensOperation.Achat ? brut + couponCouru + frais.Total : brut + couponCouru - frais.Total;
        return new OperationSimulee(sens, reglement, cours, brut, couponCouru, frais, total);
    }
}
