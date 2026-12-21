using CemacBourseCalc.Application.Assistant.Dtos;

namespace CemacBourseCalc.Application.Assistant.Interfaces;

public enum IssueQuota { Accepte, QuotaVisiteur, QuotaAdresse, PlafondTotal }

/// <summary>Le résultat d'une réservation : accepté, avec les questions qui restent au visiteur, ou la limite atteinte.</summary>
public sealed record ReservationQuota(IssueQuota Issue, int RestantesVisiteur);

/// <summary>
/// Le compte des questions du jour (fuseau de Douala) : par visiteur, par adresse internet et pour tout le site.
/// En mémoire seulement, oublié chaque jour. Réserver puis Rendre si l'IA n'a pas répondu.
/// </summary>
public interface IQuotaWouri
{
    int Restantes(Guid visiteur, string adresse, ReglagesWouri reglages);
    ReservationQuota Reserver(Guid visiteur, string adresse, ReglagesWouri reglages);
    void Rendre(Guid visiteur, string adresse);
}
