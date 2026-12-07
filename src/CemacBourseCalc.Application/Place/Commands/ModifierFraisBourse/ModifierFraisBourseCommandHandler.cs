using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Place.Common;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Place.Commands.ModifierFraisBourse;

/// <summary>
/// Enregistre les six taux ensemble : ceux qui changent sont modifiés (date et auteur notés), ceux qui manquent
/// sont créés. Une seule ligne au journal, avec les valeurs avant et après. Rend le nombre de taux changés.
/// </summary>
public sealed class ModifierFraisBourseCommandHandler(
    IParametresEcriture parametres,
    IAdministrateurCourant courant,
    IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge) : IRequestHandler<ModifierFraisBourseCommand, Result<int>>
{
    public async Task<Result<int>> Handle(ModifierFraisBourseCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<int>.Echec(Journal.MessageSessionRequise);

        var nouvelles = new Dictionary<string, decimal>
        {
            [ClesParametres.TauxCommissionSdb] = c.CommissionSdb,
            [ClesParametres.TauxCommissionSdbMaximum] = c.CommissionSdbMaximum,
            [ClesParametres.TauxTvaCommissionSdb] = c.TvaSurSdb,
            [ClesParametres.TauxCommissionBvmac] = c.CommissionBvmac,
            [ClesParametres.PartRetrocessionCosumaf] = c.PartCosumaf,
            [ClesParametres.TauxCommissionBrVente] = c.CommissionBrVente,
        };

        var existants = (await parametres.ListerAsync(TauxFraisParametres.Cles, cancellationToken)).ToDictionary(p => p.Cle);
        var avant = new Dictionary<string, string?>();
        var apres = new Dictionary<string, string>();
        var maintenant = horloge.GetUtcNow();

        foreach (var cle in TauxFraisParametres.Cles)
        {
            var texte = TauxFraisParametres.EnTexte(nouvelles[cle]);
            if (existants.TryGetValue(cle, out var p))
            {
                if (TauxFraisParametres.Lire(p.Valeur) == nouvelles[cle]) continue;
                avant[cle] = p.Valeur;
                p.Modifier(texte, auteur, maintenant);
            }
            else
            {
                avant[cle] = null;
                var nouveau = new Parametre(cle, texte, TauxFraisParametres.Libelle(cle));
                nouveau.Modifier(texte, auteur, maintenant);
                parametres.Ajouter(nouveau);
            }
            apres[cle] = texte;
        }

        if (apres.Count == 0) return Result<int>.Succes(0, "Aucun taux n'a changé.");

        journal.Noter(auteur, Journal.Modification, Journal.EntiteFraisBourse, "taux", avant, apres);
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        return Result<int>.Succes(apres.Count, apres.Count == 1
            ? "1 taux enregistré : la simulation l'applique dès maintenant."
            : $"{apres.Count} taux enregistrés : la simulation les applique dès maintenant.");
    }
}
