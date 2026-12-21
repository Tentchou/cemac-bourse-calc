using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Assistant;

/// <summary>
/// Les questions du jour, en mémoire (une seule instance de l'API) : rien en base, tout est oublié au changement
/// de jour ou au redémarrage. La mémoire reste bornée : une entrée n'est créée que pour une question acceptée,
/// et le plafond du site limite leur nombre. Un verrou rend « vérifier puis compter » d'un seul tenant.
/// </summary>
public sealed class QuotaWouriMemoire(IOptions<OptionsWouri> options, TimeProvider horloge) : IQuotaWouri
{
    private readonly object _verrou = new();
    private readonly TimeZoneInfo _fuseau =
        TimeZoneInfo.TryFindSystemTimeZoneById(options.Value.FuseauHoraire, out var f) ? f : TimeZoneInfo.Utc;
    private readonly Dictionary<Guid, int> _parVisiteur = [];
    private readonly Dictionary<string, int> _parAdresse = [];
    private int _total;
    private DateOnly _jour;

    public int Restantes(Guid visiteur, string adresse, ReglagesWouri reglages)
    {
        lock (_verrou)
        {
            Actualiser();
            return Math.Max(0, Math.Min(
                reglages.QuestionsParVisiteur - _parVisiteur.GetValueOrDefault(visiteur),
                reglages.QuestionsParAdresse - _parAdresse.GetValueOrDefault(adresse)));
        }
    }

    public ReservationQuota Reserver(Guid visiteur, string adresse, ReglagesWouri reglages)
    {
        lock (_verrou)
        {
            Actualiser();
            var duVisiteur = _parVisiteur.GetValueOrDefault(visiteur);
            var deLAdresse = _parAdresse.GetValueOrDefault(adresse);
            if (duVisiteur >= reglages.QuestionsParVisiteur) return new(IssueQuota.QuotaVisiteur, 0);
            if (deLAdresse >= reglages.QuestionsParAdresse) return new(IssueQuota.QuotaAdresse, 0);
            var restantes = Math.Min(reglages.QuestionsParVisiteur - duVisiteur, reglages.QuestionsParAdresse - deLAdresse);
            if (_total >= reglages.QuestionsTotal) return new(IssueQuota.PlafondTotal, restantes);

            _parVisiteur[visiteur] = duVisiteur + 1;
            _parAdresse[adresse] = deLAdresse + 1;
            _total++;
            return new(IssueQuota.Accepte, restantes - 1);
        }
    }

    public void Rendre(Guid visiteur, string adresse)
    {
        lock (_verrou)
        {
            Actualiser();
            if (_parVisiteur.TryGetValue(visiteur, out var v) && v > 0) _parVisiteur[visiteur] = v - 1;
            if (_parAdresse.TryGetValue(adresse, out var a) && a > 0) _parAdresse[adresse] = a - 1;
            if (_total > 0) _total--;
        }
    }

    /// <summary>Un nouveau jour à Douala : tous les compteurs repartent de zéro.</summary>
    private void Actualiser()
    {
        var aujourdhui = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(horloge.GetUtcNow(), _fuseau).DateTime);
        if (aujourdhui == _jour) return;
        _jour = aujourdhui;
        _parVisiteur.Clear();
        _parAdresse.Clear();
        _total = 0;
    }
}
