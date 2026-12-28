using CemacBourseCalc.Application.Annonces.Dtos;

namespace CemacBourseCalc.Application.Annonces.Interfaces;

/// <summary>
/// La page publique gardée quelques minutes en mémoire : la base n'est pas relue à chaque visiteur. Vidée à chaque
/// changement fait dans l'administration.
/// </summary>
public interface IMemoireAnnonces
{
    AnnoncesDto? Lire(DateOnly jour);

    /// <summary>À prendre avant de lire la base, à rendre à <see cref="Garder"/> : un calcul commencé avant un changement n'est pas gardé.</summary>
    long Version { get; }
    void Garder(DateOnly jour, AnnoncesDto annonces, long version);
    void Vider();
}
