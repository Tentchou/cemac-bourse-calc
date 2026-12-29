using CemacBourseCalc.Application.Assistant.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Commands.PoserQuestionWouri;

/// <summary>
/// Une question à Wouri. Visiteur : l'identifiant tiré au hasard par le navigateur. Adresse : l'adresse internet,
/// fixée par l'API (jamais par le navigateur). Historique : les derniers messages, renvoyés par le navigateur.
/// TitreId : la fiche que le visiteur regarde, s'il y en a une.
/// </summary>
public sealed record PoserQuestionWouriCommand(
    Guid Visiteur,
    string Adresse,
    string Question,
    string Langue,
    IReadOnlyList<EchangeWouriDto> Historique,
    Guid? TitreId = null) : IRequest<ReponseWouriDto>;
