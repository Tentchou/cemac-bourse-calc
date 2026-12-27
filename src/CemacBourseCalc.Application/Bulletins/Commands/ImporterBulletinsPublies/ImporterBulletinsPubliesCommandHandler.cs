using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;
using CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;
using CemacBourseCalc.Application.Titres.Commands.AjouterCoursEnMasse;
using CemacBourseCalc.Application.Titres.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;

/// <summary>
/// Pour chaque séance nouvelle : téléchargement, même analyse que le dépôt manuel du PDF, puis, si la règle
/// de <see cref="ControleBulletinAutomatique"/> est respectée, même import que le bouton « Valider »
/// (<see cref="AjouterCoursEnMasseCommand"/>, tout ou rien). À la première séance à vérifier ou en erreur,
/// le passage s'arrête : les séances restent importées dans l'ordre. Seule exception, un lien faux du site
/// (le PDF annoncé porte une autre séance, ou c'est le PDF d'une séance déjà en base) : la séance est signalée
/// et le passage continue, sinon un seul lien faux bloquerait toutes les séances suivantes. Une action nouvellement cotée est créée
/// avec la séance (<see cref="EnregistrerSeanceCommand"/>), comme quand l'administrateur valide l'aperçu.
/// Ensuite, les séances déjà en base sans la synthèse de leur bulletin (enregistrées avant qu'elle soit lue) la
/// reçoivent, quelques-unes par passage (<see cref="CompleterSyntheseSeanceCommand"/>) : aucun cours n'est touché.
/// </summary>
public sealed class ImporterBulletinsPubliesCommandHandler(
    ISourceBulletins source,
    IMarcheAdminLecture marche,
    IEtatImportAutomatique etat,
    IReglagesImportAutomatique reglages,
    ISender mediator,
    TimeProvider horloge,
    ISyntheseSeancesLecture syntheses) : IRequestHandler<ImporterBulletinsPubliesCommand, RapportImportAutomatiqueDto>
{
    public const string MessageDejaEnCours = "Une récupération est déjà en cours : réessayez dans une minute.";

    public async Task<RapportImportAutomatiqueDto> Handle(ImporterBulletinsPubliesCommand c, CancellationToken cancellationToken)
    {
        // Un seul passage à la fois : sans ce verrou, deux passages importeraient la même séance en parallèle.
        if (!etat.Commencer()) return new RapportImportAutomatiqueDto(horloge.GetUtcNow(), null, [], MessageDejaEnCours);
        try
        {
            return await PasserAsync(cancellationToken);
        }
        finally
        {
            etat.Terminer();
        }
    }

    private async Task<RapportImportAutomatiqueDto> PasserAsync(CancellationToken cancellationToken)
    {
        var aujourdhui = reglages.Aujourdhui();
        var debut = aujourdhui.AddDays(-reglages.JoursRattrapage);
        // Il y a au plus une séance par jour : JoursRattrapage + 1 dates couvrent toute la période.
        var enBase = (await marche.SeancesAsync(reglages.JoursRattrapage + 1, cancellationToken)).ToHashSet();
        DateOnly? derniere = enBase.Count == 0 ? null : enBase.Max();
        var liste = await source.ListerAsync(cancellationToken);
        if (!liste.Reussi) return Noter(derniere, [], liste.Message);

        var publies = liste.Valeur!.Where(b => b.DateSeance <= aujourdhui).ToList();
        // Les PDF des séances déjà en base : un autre intitulé qui pointe vers l'un d'eux est un lien faux du site.
        var pdfEnBase = new Dictionary<Uri, DateOnly>();
        foreach (var b in publies.Where(b => enBase.Contains(b.DateSeance))) pdfEnBase.TryAdd(b.Adresse, b.DateSeance);
        var aTraiter = publies
            .Where(b => b.DateSeance > debut && !enBase.Contains(b.DateSeance))
            .DistinctBy(b => b.DateSeance)
            .OrderBy(b => b.DateSeance)
            .Take(Math.Max(1, reglages.MaximumParPassage))
            .ToList();

        var seances = new List<SeanceImportAutomatiqueDto>();
        foreach (var publie in aTraiter)
        {
            if (pdfEnBase.TryGetValue(publie.Adresse, out var autre))
            {
                seances.Add(LienFaux(publie, autre));
                continue;
            }
            var (issue, continuer) = await TraiterAsync(publie, cancellationToken);
            seances.Add(issue);
            if (issue.Statut is SeanceImportAutomatiqueDto.Importee or SeanceImportAutomatiqueDto.ImporteeAvecEcart) pdfEnBase.TryAdd(publie.Adresse, publie.DateSeance);
            else if (!continuer) break;
        }
        seances.AddRange(await CompleterSynthesesAsync(publies, debut, cancellationToken));
        return Noter(derniere, seances, null);
    }

    /// <summary>
    /// Les séances en base sans synthèse reçoivent celle de leur bulletin, MaximumParPassage PDF au plus. Chaque PDF est
    /// téléchargé une seule fois, même s'il est annoncé pour plusieurs séances (lien faux du site) : la date écrite
    /// dans le PDF dit à quelle séance il appartient, et seule celle-là est complétée. Une séance non complétée sera
    /// retentée au passage suivant ; si le site ne répond plus, on s'arrête là.
    /// </summary>
    private async Task<List<SeanceImportAutomatiqueDto>> CompleterSynthesesAsync(List<BulletinPublie> publies, DateOnly debut, CancellationToken ct)
    {
        var completees = new List<SeanceImportAutomatiqueDto>();
        var sans = (await syntheses.SeancesSansSyntheseAsync(debut, ct)).ToHashSet();
        if (sans.Count == 0) return completees;

        // Un PDF par adresse : celle annoncée pour le 04/12 et le 08/12 n'est téléchargée qu'une fois.
        var aTelecharger = publies
            .GroupBy(b => b.Adresse)
            .Select(g => (Annonces: g.Select(b => b.DateSeance).ToHashSet(), Premier: g.Where(b => sans.Contains(b.DateSeance)).MinBy(b => b.DateSeance)))
            .Where(p => p.Premier is not null)
            .OrderBy(p => p.Premier!.DateSeance)
            .Take(Math.Max(1, reglages.MaximumParPassage));
        foreach (var (annonces, publie) in aTelecharger)
        {
            var pdf = await source.TelechargerAsync(publie!, ct);
            if (!pdf.Reussi) break;
            var analyse = await mediator.Send(new AnalyserBulletinQuery(pdf.Valeur!), ct);
            if (!analyse.Reussi) continue;

            // La date écrite dans le PDF décide : elle doit être l'une des séances annoncées et manquer de synthèse.
            var bulletin = analyse.Valeur!;
            if (!annonces.Contains(bulletin.DateSeance) || !sans.Contains(bulletin.DateSeance)) continue;
            var ajout = await mediator.Send(new CompleterSyntheseSeanceCommand(bulletin.DateSeance, bulletin.Numero, bulletin.Synthese), ct);
            if (ajout is { Reussi: true, Valeur: true })
                completees.Add(new(bulletin.DateSeance, SeanceImportAutomatiqueDto.SyntheseAjoutee,
                    $"Indice et synthèse ajoutés (bulletin n° {bulletin.Numero}).", publie!.Adresse.ToString()));
        }
        return completees;
    }

    private static SeanceImportAutomatiqueDto LienFaux(BulletinPublie publie, DateOnly seanceDuPdf) =>
        new(publie.DateSeance, SeanceImportAutomatiqueDto.LienFaux,
            $"Lien faux sur le site de la BVMAC : le PDF annoncé pour le {publie.DateSeance:dd/MM/yyyy} est celui du {seanceDuPdf:dd/MM/yyyy}. Déposez le bon PDF à la main.",
            publie.Adresse.ToString());

    /// <summary>L'issue de la séance, et vrai si le passage peut continuer malgré un échec (lien faux du site).</summary>
    private async Task<(SeanceImportAutomatiqueDto Issue, bool Continuer)> TraiterAsync(BulletinPublie publie, CancellationToken ct)
    {
        SeanceImportAutomatiqueDto Issue(string statut, string detail) => new(publie.DateSeance, statut, detail, publie.Adresse.ToString());

        var pdf = await source.TelechargerAsync(publie, ct);
        if (!pdf.Reussi) return (Issue(SeanceImportAutomatiqueDto.Erreur, pdf.Message!), false);

        var analyse = await mediator.Send(new AnalyserBulletinQuery(pdf.Valeur!), ct);
        if (!analyse.Reussi) return (Issue(SeanceImportAutomatiqueDto.Erreur, analyse.Message!), false);

        if (analyse.Valeur!.DateSeance != publie.DateSeance)
            return (LienFaux(publie, analyse.Valeur.DateSeance), true);

        if (ControleBulletinAutomatique.Raison(analyse.Valeur!, publie.DateSeance, reglages.MaximumCouponsDifferents) is { } raison)
            return (Issue(SeanceImportAutomatiqueDto.AVerifier, raison), false);

        var commande = SeanceAEnregistrer.Depuis(analyse.Valeur!);
        var import = await mediator.Send(commande, ct);
        // Tout ou rien : une ligne refusée annule l'import entier (le message dit combien).
        if (import is not { Reussi: true, Valeur.Complet: true })
            return (Issue(SeanceImportAutomatiqueDto.AVerifier, import.Message ?? "L'import a été refusé."), false);
        var creees = commande.NouvellesActions.Count == 0
            ? ""
            : $" ; nouvelle(s) action(s) créée(s) : {string.Join(", ", commande.NouvellesActions.Select(n => n.Nom))}";
        var detail = $"{commande.Cours.Count} cours importés (bulletin n° {analyse.Valeur!.Numero}){creees}.";
        return ControleBulletinAutomatique.DetailEcarts(analyse.Valeur!) is { } ecarts
            ? (Issue(SeanceImportAutomatiqueDto.ImporteeAvecEcart, $"{detail} {ecarts}"), false)
            : (Issue(SeanceImportAutomatiqueDto.Importee, detail), false);
    }

    private RapportImportAutomatiqueDto Noter(DateOnly? derniere, IReadOnlyList<SeanceImportAutomatiqueDto> seances, string? erreur)
    {
        var rapport = new RapportImportAutomatiqueDto(horloge.GetUtcNow(), derniere, seances, erreur);
        etat.Noter(rapport);
        return rapport;
    }
}
