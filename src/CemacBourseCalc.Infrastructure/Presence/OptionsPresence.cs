namespace CemacBourseCalc.Infrastructure.Presence;

/// <summary>Réglages du compteur de présence (section « Presence » de la configuration).</summary>
public sealed class OptionsPresence
{
    public const string Section = "Presence";

    /// <summary>Un onglet est compté s'il a donné signe de vie depuis moins de ce délai (il signale toutes les 60 s).</summary>
    public int FenetreSecondes { get; set; } = 120;

    /// <summary>Onglets suivis au plus : la mémoire reste bornée même si quelqu'un invente des identifiants.</summary>
    public int Capacite { get; set; } = 10_000;
}
