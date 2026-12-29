using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Titres.Common;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Titres;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;

/// <summary>
/// PDF → mots → cours de la séance → rapprochement par ISIN avec la base → contrôle du coupon couru publié.
/// Les règles validées : un titre inconnu (ou de type différent) bloque tout l'import, sauf une action
/// nouvellement cotée que le bulletin suffit à décrire (nom, émetteur, nombre de titres prouvé par la
/// capitalisation) : elle sera créée à l'enregistrement. Une obligation inconnue bloque toujours (sans son
/// échéancier, pas de coupon couru). Un nombre d'actions qui a changé d'un coup bloque aussi (division oubliée). Un écart de coupon couru est signalé sans bloquer (la valeur publiée
/// est enregistrée) ; une séance déjà saisie n'est pas réimportée.
/// </summary>
public sealed class AnalyserBulletinQueryHandler(ILecteurPdf pdf, IBulletinsLecture lecture, ILectureCalculs calculs)
    : IRequestHandler<AnalyserBulletinQuery, Result<BulletinAnalyseDto>>
{
    public async Task<Result<BulletinAnalyseDto>> Handle(AnalyserBulletinQuery q, CancellationToken cancellationToken)
    {
        var pages = pdf.Lire(q.Contenu, AnalyserBulletinQuery.PagesMaximum, AnalyseurBulletin.SeanceLue);
        if (!pages.Reussi) return Result<BulletinAnalyseDto>.Echec(pages.Message!);

        var lu = AnalyseurBulletin.Analyser(pages.Valeur!);
        if (!lu.Reussi) return Result<BulletinAnalyseDto>.Echec(lu.Message!);
        var bulletin = lu.Valeur!;

        var titres = (await lecture.TitresAsync(cancellationToken)).ToDictionary(t => t.Isin, StringComparer.Ordinal);
        var dejaEnregistres = await lecture.CoursDeLaSeanceAsync(bulletin.DateSeance, cancellationToken);

        var nouvelles = await NouvellesActionsAsync(bulletin, titres, cancellationToken);

        var nombres = bulletin.Capitalisations.ToDictionary(a => a.Isin, a => a.NombreTitres, StringComparer.Ordinal);
        var rapprochees = bulletin.Cours.Select(c =>
        {
            titres.TryGetValue(c.Isin, out var titre);
            nouvelles.TryGetValue(c.Isin, out var nouvelle);
            var division = titre is null ? new() : ControleNombreTitres.Verifier(titre, nombres.TryGetValue(c.Isin, out var n) ? n : null, bulletin.DateSeance);
            var probleme = titre is null
                ? nouvelle is null ? ProblemeInconnu(c) : null
                : titre.TypeTitre != c.Section
                    ? $"Le bulletin le cote comme {c.Section.ToLowerInvariant()}, la base comme {titre.TypeTitre.ToLowerInvariant()}."
                    : division.Probleme;
            return (Cours: c, Titre: titre, Probleme: probleme, Nouvelle: nouvelle, Division: division);
        }).ToList();

        var controles = await ControleCouponCouru.ControlerAsync(calculs, rapprochees
            .Select(r => r.Probleme is null && r.Titre?.Obligation is { } o && r.Cours.CouponCouruPublie is { } publie
                ? new ObligationAControler(o, bulletin.DateSeance, publie)
                : null)
            .ToList(), cancellationToken);

        var lignes = rapprochees.Select((r, i) => new LigneBulletinDto(
                r.Cours.Isin, r.Titre?.Nom ?? r.Cours.Libelle, r.Cours.Section, r.Titre?.Id,
                r.Cours.CoursCloture, r.Cours.Volume, r.Cours.CouponCouruPublie, controles[i], r.Probleme, r.Nouvelle, r.Division.Suspecte, r.Division.Appliquee))
            .ToList();

        var lus = bulletin.Cours.Select(c => c.Isin).ToHashSet(StringComparer.Ordinal);
        var absents = titres.Values
            .Where(t => !lus.Contains(t.Isin) && t.Statut == nameof(StatutTitre.Actif))
            .OrderBy(t => t.Nom, StringComparer.CurrentCulture)
            .Select(t => new TitreAbsentDto(t.Isin, t.Nom, t.TypeTitre))
            .ToList();

        var importable = bulletin.Anomalies.Count == 0 && lignes.Count > 0 && lignes.All(l => l.Probleme is null) && dejaEnregistres == 0;

        return Result<BulletinAnalyseDto>.Succes(new BulletinAnalyseDto(
            bulletin.Numero, bulletin.DateSeance, dejaEnregistres, lignes, bulletin.Anomalies, absents, importable,
            bulletin.Synthese is { } s ? new SyntheseSeanceDto(s.Indice, s.VariationIndice, s.Transactions, s.ValeurActions, s.ValeurObligations) : null));
    }

    private static string ProblemeInconnu(CoursLu c) => c.Section == AnalyseurBulletin.SectionAction
        ? "Action inconnue : le bulletin ne donne pas son nombre de titres, créez-la d'abord."
        : "Obligation inconnue : créez-la d'abord (son échéancier n'est pas dans le bulletin).";

    /// <summary>
    /// Les actions cotées absentes de la base que le bulletin suffit à créer (une seule lecture des émetteurs,
    /// et seulement s'il y en a). L'émetteur est reconnu à son nom, sans tenir compte des majuscules et des espaces.
    /// </summary>
    private async Task<Dictionary<string, NouvelleActionDto>> NouvellesActionsAsync(
        BulletinLu bulletin, Dictionary<string, TitreReference> titres, CancellationToken ct)
    {
        var capitalisations = bulletin.Capitalisations.ToDictionary(a => a.Isin, StringComparer.Ordinal);
        var candidates = bulletin.Cours
            .Where(c => c.Section == AnalyseurBulletin.SectionAction && !titres.ContainsKey(c.Isin) && capitalisations.ContainsKey(c.Isin))
            .ToList();
        if (candidates.Count == 0) return [];

        var emetteurs = (await lecture.EmetteursAsync(ct))
            .GroupBy(e => NomCompare(e.Nom))
            .ToDictionary(g => g.Key, g => g.First().Id);

        var nouvelles = new Dictionary<string, NouvelleActionDto>(StringComparer.Ordinal);
        foreach (var c in candidates)
        {
            Isin isin;
            try { isin = Isin.Creer(c.Isin); }
            catch (DomainException) { continue; }
            var capitalisation = capitalisations[c.Isin];
            var emetteur = string.IsNullOrWhiteSpace(c.Libelle) ? capitalisation.Nom : c.Libelle.Trim();
            nouvelles[c.Isin] = new NouvelleActionDto(c.Isin, capitalisation.Nom, emetteur,
                emetteurs.TryGetValue(NomCompare(emetteur), out var id) ? id : null, isin.Pays.ToString(), capitalisation.NombreTitres);
        }
        return nouvelles;
    }

    private static string NomCompare(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
