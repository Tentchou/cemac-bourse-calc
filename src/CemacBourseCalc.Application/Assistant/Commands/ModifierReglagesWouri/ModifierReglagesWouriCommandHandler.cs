using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Commands.ModifierReglagesWouri;

/// <summary>
/// Comme les taux de frais : les réglages qui changent sont modifiés (date et auteur), ceux absents de la base sont
/// créés ; une seule ligne au journal avec les valeurs avant et après.
/// </summary>
public sealed class ModifierReglagesWouriCommandHandler(
    IParametresEcriture parametres,
    IAdministrateurCourant courant,
    IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge) : IRequestHandler<ModifierReglagesWouriCommand, Result<int>>
{
    public async Task<Result<int>> Handle(ModifierReglagesWouriCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<int>.Echec(Journal.MessageSessionRequise);

        var nouvelles = ReglagesWouriParametres.EnTexte(
            new ReglagesWouri(c.Actif, c.QuestionsParVisiteur, c.QuestionsParAdresse, c.QuestionsTotal));
        var existants = (await parametres.ListerAsync(ReglagesWouriParametres.Cles, cancellationToken)).ToDictionary(p => p.Cle);
        var avant = new Dictionary<string, string?>();
        var apres = new Dictionary<string, string>();
        var maintenant = horloge.GetUtcNow();

        foreach (var cle in ReglagesWouriParametres.Cles)
        {
            var texte = nouvelles[cle];
            if (existants.TryGetValue(cle, out var p))
            {
                if (p.Valeur == texte) continue;
                avant[cle] = p.Valeur;
                p.Modifier(texte, auteur, maintenant);
            }
            else
            {
                avant[cle] = null;
                var nouveau = new Parametre(cle, texte, ReglagesWouriParametres.Libelle(cle));
                nouveau.Modifier(texte, auteur, maintenant);
                parametres.Ajouter(nouveau);
            }
            apres[cle] = texte;
        }

        if (apres.Count == 0) return Result<int>.Succes(0, "Aucun réglage n'a changé.");

        journal.Noter(auteur, Journal.Modification, Journal.EntiteWouri, "reglages", avant, apres);
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<int>.Succes(apres.Count, c.Actif
            ? "Réglages enregistrés : Wouri répond aux visiteurs."
            : "Réglages enregistrés : Wouri est en pause.");
    }
}
