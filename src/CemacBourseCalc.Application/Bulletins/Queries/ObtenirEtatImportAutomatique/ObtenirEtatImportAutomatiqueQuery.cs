using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Queries.ObtenirEtatImportAutomatique;

/// <summary>Le compte rendu du dernier passage automatique (null : aucun passage depuis le démarrage de l'API).</summary>
public sealed record ObtenirEtatImportAutomatiqueQuery : IRequest<RapportImportAutomatiqueDto?>;

public sealed class ObtenirEtatImportAutomatiqueQueryHandler(IEtatImportAutomatique etat)
    : IRequestHandler<ObtenirEtatImportAutomatiqueQuery, RapportImportAutomatiqueDto?>
{
    public Task<RapportImportAutomatiqueDto?> Handle(ObtenirEtatImportAutomatiqueQuery q, CancellationToken cancellationToken) =>
        Task.FromResult(etat.Dernier);
}
