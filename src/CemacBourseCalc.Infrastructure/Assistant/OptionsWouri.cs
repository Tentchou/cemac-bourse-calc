namespace CemacBourseCalc.Infrastructure.Assistant;

/// <summary>Réglages techniques de Wouri (section « Wouri » de la configuration). Les limites par jour sont dans la table parametre.</summary>
public sealed class OptionsWouri
{
    public const string Section = "Wouri";

    /// <summary>Le jour des quotas commence à minuit à Douala.</summary>
    public string FuseauHoraire { get; set; } = "Africa/Douala";
}
