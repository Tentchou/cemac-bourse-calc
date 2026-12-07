using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Domain.Calculs;

namespace CemacBourseCalc.Application.Calculs.Interfaces;

/// <summary>Ce que les calculs lisent en base (Dapper). Aucune écriture.</summary>
public interface ILectureCalculs
{
    /// <summary>Les caractéristiques de l'obligation, ou null si l'identifiant n'est pas celui d'une obligation.</summary>
    Task<CaracteristiquesObligation?> ObligationAsync(Guid titreId, CancellationToken ct);

    /// <summary>L'action et son dernier exercice de dividende, ou null si l'identifiant n'est pas celui d'une action.</summary>
    Task<DernierDividendeLecture?> DernierDividendeAsync(Guid titreId, CancellationToken ct);

    /// <summary>La valeur brute d'un paramètre de la place, ou null s'il est absent.</summary>
    Task<string?> ParametreAsync(string cle, CancellationToken ct);

    /// <summary>Plusieurs paramètres en une seule requête : clé → valeur brute (les clés absentes manquent).</summary>
    Task<IReadOnlyDictionary<string, string>> ParametresAsync(IReadOnlyCollection<string> cles, CancellationToken ct);

    /// <summary>Les jours non ouvrés de la place entre deux dates incluses.</summary>
    Task<IReadOnlySet<DateOnly>> JoursNonOuvresAsync(DateOnly du, DateOnly au, CancellationToken ct);
}
