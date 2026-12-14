using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;

/// <summary>
/// Ajoute le numéro et la synthèse du bulletin (indice, transactions, montants) à une séance dont les cours sont
/// déjà en base, enregistrée avant que la synthèse soit lue. Ne touche à aucun cours ; sans effet si la séance a
/// déjà sa synthèse. Vrai si la synthèse a été ajoutée.
/// </summary>
public sealed record CompleterSyntheseSeanceCommand(DateOnly DateSeance, int NumeroBulletin, SyntheseSeanceDto? Synthese)
    : IRequest<Result<bool>>;
