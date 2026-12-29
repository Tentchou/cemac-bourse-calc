using CemacBourseCalc.Application.Marche.Dtos;

namespace CemacBourseCalc.Application.Marche.Interfaces;

/// <summary>L'affiche gardée quelques minutes en mémoire : la base n'est pas relue à chaque visiteur de l'accueil.</summary>
public interface IMemoireAffiche
{
    IReadOnlyList<AfficheTitreDto>? Lire();
    void Garder(IReadOnlyList<AfficheTitreDto> titres);
}
