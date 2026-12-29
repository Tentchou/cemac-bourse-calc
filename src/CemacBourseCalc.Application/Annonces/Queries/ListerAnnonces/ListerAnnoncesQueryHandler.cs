using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.ListerAnnonces;

/// <summary>
/// Les annonces écrites et automatiques, la plus récente d'abord. Une seule est à la une, en tête : la dernière
/// publiée avec cette option. Le résultat est gardé en mémoire quelques minutes.
/// </summary>
public sealed class ListerAnnoncesQueryHandler(
    IAnnoncesLecture lecture, AnnoncesAutomatiques automatiques, IMemoireAnnonces memoire, TimeProvider horloge)
    : IRequestHandler<ListerAnnoncesQuery, AnnoncesDto>
{
    public const int RedigeesMaximum = 60;

    public async Task<AnnoncesDto> Handle(ListerAnnoncesQuery q, CancellationToken cancellationToken)
    {
        var jour = HeureMarche.Jour(horloge.GetUtcNow());
        if (memoire.Lire(jour) is { } gardees) return gardees;
        var version = memoire.Version;

        var reglages = ReglagesAnnoncesParametres.Lire(await lecture.ReglagesAsync(ReglagesAnnoncesParametres.Cles, cancellationToken));
        var masquees = await lecture.ClesMasqueesAsync(cancellationToken);
        var redigees = await lecture.PublieesAsync(RedigeesMaximum, cancellationToken);
        var calculees = await automatiques.ListerAsync(jour, reglages, cancellationToken);

        var aLaUne = redigees.Where(a => a.ALaUne).MaxBy(a => a.PublieeLe)?.Id;
        var annonces = redigees
            .OrderByDescending(a => a.PublieeLe)
            .Select(a => new AnnonceDto(
                $"annonce:{a.Id}", a.Categorie, HeureMarche.Jour(a.PublieeLe),
                Redigee: new AnnonceRedigeeDto(a.Titre, a.Texte, a.TitreEn, a.TexteEn, a.Source, a.LienSource, a.Id == aLaUne, a.ImageId, a.NombreImages, a.Suite)))
            .Concat(calculees.Where(a => !masquees.Contains(a.Cle)))
            .OrderByDescending(a => a.Redigee?.ALaUne ?? false)
            .ThenByDescending(a => a.Date)
            .ToList();

        var resultat = new AnnoncesDto(reglages.ImageSeance, annonces);
        memoire.Garder(jour, resultat, version);
        return resultat;
    }
}
