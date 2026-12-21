namespace CemacBourseCalc.Application.Assistant.Interfaces;

/// <summary>Une ligne de la table parametre, avec le nom de l'administrateur qui l'a modifiée.</summary>
public sealed record ParametreLu(string Cle, string Valeur, DateTimeOffset? ModifieLe, string? ModifiePar);

/// <summary>Lecture des réglages de Wouri (Dapper, clé primaire : 4 lignes au plus).</summary>
public interface IReglagesWouriLecture
{
    Task<IReadOnlyList<ParametreLu>> LireAsync(IReadOnlyCollection<string> cles, CancellationToken ct);
}
