using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletinPublie;

/// <summary>
/// « À vérifier » : l'administrateur récupère le bulletin d'une séance depuis le site de la BVMAC et voit
/// le même aperçu qu'après un dépôt de PDF. Rien n'est enregistré ; il valide ensuite comme d'habitude.
/// </summary>
public sealed record AnalyserBulletinPublieQuery(DateOnly DateSeance) : IRequest<Result<BulletinAnalyseDto>>;
