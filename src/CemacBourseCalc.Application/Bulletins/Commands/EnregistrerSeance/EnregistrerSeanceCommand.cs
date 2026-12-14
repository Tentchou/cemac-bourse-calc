using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Masse;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;

/// <summary>Le cours d'un titre pour la séance. TitreId null : une action créée par la même commande (retrouvée par son ISIN).</summary>
public sealed record CoursSeanceDto(Guid? TitreId, string Isin, decimal? CoursCloture, long? Volume, decimal? CouponCouruPublie);

/// <summary>
/// L'enregistrement d'un bulletin validé : les actions nouvellement cotées d'abord (et leur émetteur s'il manque),
/// puis tous les cours de la séance, et la synthèse du bulletin (numéro, indice…) si elle est donnée. Le tout dans
/// une seule transaction : tout est enregistré, ou rien.
/// </summary>
public sealed record EnregistrerSeanceCommand(
    DateOnly DateSeance,
    IReadOnlyList<NouvelleActionDto> NouvellesActions,
    IReadOnlyList<CoursSeanceDto> Cours,
    int? NumeroBulletin = null,
    SyntheseSeanceDto? Synthese = null) : IRequest<Result<ResultatMasseDto>>;

/// <summary>La commande d'enregistrement d'un aperçu importable : ses nouvelles actions et tous ses cours.</summary>
public static class SeanceAEnregistrer
{
    public static EnregistrerSeanceCommand Depuis(BulletinAnalyseDto analyse) => new(
        analyse.DateSeance,
        analyse.Lignes.Where(l => l.TitreId is null && l.NouvelleAction is not null).Select(l => l.NouvelleAction!).ToList(),
        analyse.Lignes.Select(l => new CoursSeanceDto(l.TitreId, l.Isin, l.CoursCloture, l.Volume, l.CouponCouruPublie)).ToList(),
        analyse.Numero,
        analyse.Synthese);
}
