using System.Collections.Concurrent;
using CemacBourseCalc.Application.Presence.Interfaces;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Infrastructure.Presence;

/// <summary>
/// Registre en mémoire (une seule instance de l'API) : rien n'est écrit en base, tout repart de zéro
/// au redémarrage. Les onglets silencieux depuis plus de la fenêtre sont oubliés à chaque signal.
/// </summary>
public sealed class RegistrePresenceMemoire(IOptions<OptionsPresence> options) : IRegistrePresence
{
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _vus = new();
    private readonly TimeSpan _fenetre = TimeSpan.FromSeconds(Math.Max(1, options.Value.FenetreSecondes));
    private readonly int _capacite = Math.Max(1, options.Value.Capacite);

    public int Signaler(Guid visiteur, DateTimeOffset maintenant)
    {
        var limite = maintenant - _fenetre;
        foreach (var (id, vu) in _vus)
            if (vu <= limite) _vus.TryRemove(id, out _);

        // Plein : un onglet déjà suivi garde sa place, un nouveau n'est pas ajouté.
        if (_vus.ContainsKey(visiteur) || _vus.Count < _capacite) _vus[visiteur] = maintenant;
        return _vus.Count;
    }
}
