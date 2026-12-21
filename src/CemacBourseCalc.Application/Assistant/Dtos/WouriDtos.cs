namespace CemacBourseCalc.Application.Assistant.Dtos;

/// <summary>Les réglages de Wouri (table parametre, valeurs par défaut si absentes).</summary>
public sealed record ReglagesWouri(bool Actif, int QuestionsParVisiteur, int QuestionsParAdresse, int QuestionsTotal);

/// <summary>Un message déjà échangé, renvoyé par le navigateur pour garder le fil (rien n'est gardé côté serveur).</summary>
public sealed record EchangeWouriDto(string Role, string Texte);

/// <summary>Un lien de réponse vers une page du site (Chemin : « /marche », « /titres/{id} »…).</summary>
public sealed record LienWouriDto(string Libelle, string Chemin);

/// <summary>
/// La réponse de Wouri. Statut : <see cref="Repondu"/>, ou pourquoi il n'y a pas de réponse ; Texte est alors le
/// message à afficher. QuestionsRestantes : celles qui restent aujourd'hui au visiteur.
/// </summary>
public sealed record ReponseWouriDto(string Statut, string Texte, IReadOnlyList<LienWouriDto> Liens, int QuestionsRestantes)
{
    public const string Repondu = "Repondu";
    public const string QuotaAtteint = "QuotaAtteint";
    public const string EnPause = "EnPause";
    public const string Indisponible = "Indisponible";
}

/// <summary>Ce que le panneau affiche à l'ouverture : Wouri allumé ou non, et le compteur du visiteur.</summary>
public sealed record EtatWouriDto(bool Actif, int QuestionsParJour, int QuestionsRestantes);

/// <summary>Les réglages pour l'administration, avec la dernière modification.</summary>
public sealed record ReglagesWouriAdminDto(
    bool Actif, int QuestionsParVisiteur, int QuestionsParAdresse, int QuestionsTotal,
    DateTimeOffset? ModifieLe, string? ModifiePar);
