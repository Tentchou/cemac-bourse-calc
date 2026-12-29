namespace CemacBourseCalc.Infrastructure.Marche;

/// <summary>Réglages de l'affiche de l'accueil (section « Affiche » de la configuration).</summary>
public sealed class OptionsAffiche
{
    public const string Section = "Affiche";

    /// <summary>Les titres qui défilent, dans l'ordre (codes ISIN).</summary>
    public string[] Isins { get; set; } = [];

    /// <summary>Durée de garde en mémoire : une séance importée apparaît au plus tard après ce délai.</summary>
    public int MemoireMinutes { get; set; } = 10;
}
