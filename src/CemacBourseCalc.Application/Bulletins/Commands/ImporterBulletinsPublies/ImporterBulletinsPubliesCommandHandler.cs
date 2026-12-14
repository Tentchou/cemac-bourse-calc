using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;
using CemacBourseCalc.Application.Titres.Commands.AjouterCoursEnMasse;
using CemacBourseCalc.Application.Titres.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;

/// <summary>
/// Pour chaque séance nouvelle : téléchargement, même analyse que le dépôt manuel du PDF, puis, si la règle
/// de <see cref="ControleBulletinAutomatique"/> est respectée, même import que le bouton « Valider »
/// (<see cref="AjouterCoursEnMasseCommand"/>, tout ou rien). À la première séance à vérifier ou en erreur,
/// le passage s'arrête : les séances restent importées dans l'ordre. Une action nouvellement cotée est créée
/// avec la séance (<see cref="EnregistrerSeanceCommand"/>), comme quand l'administrateur valide l'aperçu.
/// </summary>
public sealed class ImporterBulletinsPubliesCommandHandler(
    ISourceBulletins source,
    IMarcheAdminLecture marche,
    IEtatImportAutomatique etat,
    IReglagesImportAutomatique reglages,
    ISender mediator,
    TimeProvider horloge) : IRequestHandler<ImporterBulletinsPubliesCommand, RapportImportAutomatiqueDto>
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
        var derniere = (await marche.SeancesAsync(1, cancellationToken)).Cast<DateOnly?>().FirstOrDefault();
        var liste = await source.ListerAsync(cancellationToken);
        if (!liste.Reussi) return Noter(derniere, [], liste.Message);

        var aTraiter = liste.Valeur!
            .Where(b => (derniere is null || b.DateSeance > derniere) && b.DateSeance <= aujourdhui)
            .Take(Math.Max(1, reglages.MaximumParPassage))
            .ToList();

        var seances = new List<SeanceImportAutomatiqueDto>();
        foreach (var publie in aTraiter)
        {
            var issue = await TraiterAsync(publie, cancellationToken);
            seances.Add(issue);
            if (issue.Statut != SeanceImportAutomatiqueDto.Importee) break;
        }
        return Noter(derniere, seances, null);
    }

    private async Task<SeanceImportAutomatiqueDto> TraiterAsync(BulletinPublie publie, CancellationToken ct)
    {
        SeanceImportAutomatiqueDto Issue(string statut, string detail) => new(publie.DateSeance, statut, detail, publie.Adresse.ToString());

        var pdf = await source.TelechargerAsync(publie, ct);
        if (!pdf.Reussi) return Issue(SeanceImportAutomatiqueDto.Erreur, pdf.Message!);

        var analyse = await mediator.Send(new AnalyserBulletinQuery(pdf.Valeur!), ct);
        if (!analyse.Reussi) return Issue(SeanceImportAutomatiqueDto.Erreur, analyse.Message!);

        if (ControleBulletinAutomatique.Raison(analyse.Valeur!, publie.DateSeance) is { } raison)
            return Issue(SeanceImportAutomatiqueDto.AVerifier, raison);

        var commande = SeanceAEnregistrer.Depuis(analyse.Valeur!);
        var import = await mediator.Send(commande, ct);
        // Tout ou rien : une ligne refusée annule l'import entier (le message dit combien).
        if (import is not { Reussi: true, Valeur.Complet: true })
            return Issue(SeanceImportAutomatiqueDto.AVerifier, import.Message ?? "L'import a été refusé.");
        var creees = commande.NouvellesActions.Count == 0
            ? ""
            : $" ; nouvelle(s) action(s) créée(s) : {string.Join(", ", commande.NouvellesActions.Select(n => n.Nom))}";
        return Issue(SeanceImportAutomatiqueDto.Importee, $"{commande.Cours.Count} cours importés (bulletin n° {analyse.Valeur!.Numero}){creees}.");
    }

    private RapportImportAutomatiqueDto Noter(DateOnly? derniere, IReadOnlyList<SeanceImportAutomatiqueDto> seances, string? erreur)
    {
        var rapport = new RapportImportAutomatiqueDto(horloge.GetUtcNow(), derniere, seances, erreur);
        etat.Noter(rapport);
        return rapport;
    }
}
