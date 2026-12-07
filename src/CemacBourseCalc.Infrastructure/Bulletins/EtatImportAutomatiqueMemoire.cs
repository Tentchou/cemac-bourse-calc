using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;

namespace CemacBourseCalc.Infrastructure.Bulletins;

/// <summary>Le dernier compte rendu, en mémoire : perdu au redémarrage, refait au passage suivant.</summary>
public sealed class EtatImportAutomatiqueMemoire : IEtatImportAutomatique
{
    private volatile RapportImportAutomatiqueDto? _dernier;
    public RapportImportAutomatiqueDto? Dernier => _dernier;
    public void Noter(RapportImportAutomatiqueDto rapport) => _dernier = rapport;
}
