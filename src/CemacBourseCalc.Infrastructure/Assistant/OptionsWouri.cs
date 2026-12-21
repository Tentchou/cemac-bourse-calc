namespace CemacBourseCalc.Infrastructure.Assistant;

/// <summary>Réglages techniques de Wouri (section « Wouri » de la configuration). Les limites par jour sont dans la table parametre.</summary>
public sealed class OptionsWouri
{
    public const string Section = "Wouri";

    /// <summary>Le jour des quotas commence à minuit à Douala.</summary>
    public string FuseauHoraire { get; set; } = "Africa/Douala";

    /// <summary>L'IA de Google. Sans clé (Wouri:Gemini:CleApi, en secret), Wouri garde la fausse IA d'essai.</summary>
    public OptionsGemini Gemini { get; set; } = new();
}

public sealed class OptionsGemini
{
    /// <summary>La clé de l'API Gemini : jamais dans un fichier versionné (user-secrets en local, secret sur Render).</summary>
    public string? CleApi { get; set; }

    /// <summary>Le modèle : 500 questions par jour gratuites au 21/12/2026.</summary>
    public string Modele { get; set; } = "gemini-3.5-flash-lite";

    /// <summary>
    /// Le modèle de secours, essayé quand le premier est surchargé (503) ou a épuisé son quota gratuit (429) :
    /// il a ses propres 500 questions gratuites par jour. Vide : pas de secours.
    /// </summary>
    public string? ModeleSecours { get; set; } = "gemini-3.1-flash-lite";

    /// <summary>Pause avant de réessayer un modèle surchargé (503).</summary>
    public int PauseAvantNouvelEssaiMs { get; set; } = 1500;

    public string AdresseApi { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    /// <summary>Au-delà, la question est rendue au visiteur (« réessayez dans un instant »).</summary>
    public int DelaiSecondes { get; set; } = 25;

    /// <summary>Plafond de la réponse (texte et liens) ; 120 mots en demandent environ 300.</summary>
    public int JetonsMaximum { get; set; } = 1024;
}
