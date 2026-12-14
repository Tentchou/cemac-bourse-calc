using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;

public sealed class CompleterSyntheseSeanceCommandHandler(IBulletinsLecture lecture, ISeancesEcriture seances, IUniteDeTravail uniteDeTravail)
    : IRequestHandler<CompleterSyntheseSeanceCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(CompleterSyntheseSeanceCommand c, CancellationToken cancellationToken)
    {
        if (await lecture.CoursDeLaSeanceAsync(c.DateSeance, cancellationToken) == 0)
            return Result<bool>.Echec($"Aucun cours en base pour la séance du {c.DateSeance:dd/MM/yyyy}.");
        if (await seances.TrouverAsync(c.DateSeance, cancellationToken) is not null) return Result<bool>.Succes(false);

        var s = c.Synthese;
        seances.Ajouter(new Seance(c.DateSeance, c.NumeroBulletin, s?.Indice, s?.VariationIndice, s?.NombreTransactions, s?.ValeurActions, s?.ValeurObligations));
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<bool>.Succes(true);
    }
}
