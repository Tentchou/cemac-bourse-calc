using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Common;

namespace CemacBourseCalc.Application.Assistant.Interfaces;

/// <summary>Ce qu'on envoie à l'IA : la langue du site, les données de l'appli, le fil et la question.</summary>
public sealed record DemandeIa(string Langue, string Contexte, IReadOnlyList<EchangeWouriDto> Historique, string Question);

/// <summary>Le texte de la réponse et les pages proposées (filtrées ensuite : seules les pages du site restent).</summary>
public sealed record ReponseIa(string Texte, IReadOnlyList<LienWouriDto> Liens);

/// <summary>
/// L'IA qui répond pour Wouri. En essai : une fausse IA, sans appel ni coût. Plus tard : Claude Haiku.
/// Un échec (service injoignable, refus) rend un Result en échec : la question est alors rendue au visiteur.
/// </summary>
public interface IAssistantIa
{
    Task<Result<ReponseIa>> RepondreAsync(DemandeIa demande, CancellationToken ct);
}
