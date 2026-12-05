namespace CemacBourseCalc.Application.Presence.Interfaces;

/// <summary>
/// Les onglets ouverts sur le site public, en mémoire seulement : un identifiant tiré au hasard par
/// l'onglet et l'heure de son dernier signal. Ni base de données, ni cookie, ni adresse IP.
/// </summary>
public interface IRegistrePresence
{
    /// <summary>Note le signal d'un onglet et rend le nombre d'onglets actifs (le sien compris).</summary>
    int Signaler(Guid visiteur, DateTimeOffset maintenant);
}
