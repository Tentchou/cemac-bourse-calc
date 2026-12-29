using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.LireContexteFiche;

/// <summary>
/// Les chiffres de la fiche que le visiteur regarde, pour Wouri : relus ici, jamais reçus du navigateur. Vide si le titre
/// est inconnu.
/// </summary>
public sealed record LireContexteFicheQuery(Guid TitreId) : IRequest<string>;
