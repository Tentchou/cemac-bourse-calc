using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Calculs.Queries.ObtenirCalendrierPaiements;
using CemacBourseCalc.Application.Marche.Dtos;
using CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Common;

/// <summary>
/// Les annonces que le site fait seul, à partir des mêmes requêtes que ses pages (Le marché aujourd'hui, le
/// calendrier) : une annonce ne peut pas dire autre chose que la page où elle mène. Rien n'est enregistré.
/// </summary>
public sealed class AnnoncesAutomatiques(ISender mediator, IAnnoncesLecture lecture)
{
    /// <summary>Les dernières séances résumées : au-delà, la page du marché les montre.</summary>
    public const int SeancesMaximum = 3;

    /// <summary>Un paiement est annoncé deux jours avant, puis reste une semaine.</summary>
    public const int JoursAvantPaiement = 2;
    public const int JoursApresPaiement = 7;

    public const int JoursNouveauTitre = 30;

    public async Task<IReadOnlyList<AnnonceDto>> ListerAsync(DateOnly aujourdHui, ReglagesAnnonces reglages, CancellationToken ct)
    {
        var annonces = new List<AnnonceDto>();
        if (reglages.Seances) annonces.AddRange(await SeancesAsync(ct));
        if (reglages.Paiements) annonces.AddRange(await PaiementsAsync(aujourdHui, ct));
        if (reglages.NouveauxTitres) annonces.AddRange(await NouveauxTitresAsync(aujourdHui, ct));
        return annonces;
    }

    private async Task<List<AnnonceDto>> SeancesAsync(CancellationToken ct)
    {
        var annonces = new List<AnnonceDto>();
        DateOnly? date = null;
        while (annonces.Count < SeancesMaximum && await mediator.Send(new ObtenirResumeSeanceQuery(date), ct) is { } r)
        {
            annonces.Add(DeSeance(r));
            if (r.Precedente is null) break;
            date = r.Precedente;
        }
        return annonces;
    }

    public static AnnonceDto DeSeance(ResumeSeanceDto r) => new(
        $"seance:{r.DateSeance:yyyy-MM-dd}", nameof(CategorieAnnonce.Marche), r.DateSeance,
        Seance: new AnnonceSeanceDto(
            r.DateSeance, r.NumeroBulletin, r.NombreTransactions,
            r.MontantActions is { } actions && r.MontantObligations is { } obligations ? actions + obligations : null,
            r.Hausses, r.Baisses, r.Echanges.Select(e => e.Nom).ToList()));

    private async Task<IEnumerable<AnnonceDto>> PaiementsAsync(DateOnly aujourdHui, CancellationToken ct)
    {
        var r = await mediator.Send(new ObtenirCalendrierPaiementsQuery(
            aujourdHui.AddDays(-JoursApresPaiement), aujourdHui.AddDays(JoursAvantPaiement)), ct);
        if (!r.Reussi) return [];
        return r.Valeur!.Paiements.GroupBy(p => p.DatePaiement).Select(jour => new AnnonceDto(
            $"paiement:{jour.Key:yyyy-MM-dd}", nameof(CategorieAnnonce.Paiement), jour.Key.AddDays(-JoursAvantPaiement),
            Paiements: new AnnoncePaiementsDto(jour.Key, jour.Select(p => p.Titre).ToList(), jour.Any(p => p.CapitalParTitre > 0m))));
    }

    private async Task<IEnumerable<AnnonceDto>> NouveauxTitresAsync(DateOnly aujourdHui, CancellationToken ct) =>
        (await lecture.NouveauxTitresAsync(aujourdHui.AddDays(-JoursNouveauTitre), ct)).Select(t => new AnnonceDto(
            $"titre:{t.TitreId}", nameof(CategorieAnnonce.Societe), t.DateSeance,
            NouveauTitre: new AnnonceNouveauTitreDto(t.TitreId, t.Nom, t.TypeTitre, t.Emetteur, t.NumeroBulletin)));
}
