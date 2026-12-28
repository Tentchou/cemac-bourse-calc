using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Domain.Place;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.ModifierReglagesAnnonces;

/// <summary>Comme les réglages de Wouri : les valeurs changées sont modifiées, les absentes créées, une ligne au journal.</summary>
public sealed class ModifierReglagesAnnoncesCommandHandler(
    IParametresEcriture parametres, IAdministrateurCourant courant, IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail, IMemoireAnnonces memoire, TimeProvider horloge) : IRequestHandler<ModifierReglagesAnnoncesCommand, Result<int>>
{
    public async Task<Result<int>> Handle(ModifierReglagesAnnoncesCommand c, CancellationToken cancellationToken)
    {
        if (courant.Id is not { } auteur) return Result<int>.Echec(Journal.MessageSessionRequise);

        var nouvelles = ReglagesAnnoncesParametres.EnTexte(new ReglagesAnnonces(c.Seances, c.Paiements, c.NouveauxTitres, c.ImageSeance));
        var existants = (await parametres.ListerAsync(ReglagesAnnoncesParametres.Cles, cancellationToken)).ToDictionary(p => p.Cle);
        var avant = new Dictionary<string, string?>();
        var apres = new Dictionary<string, string>();
        var maintenant = horloge.GetUtcNow();

        foreach (var (cle, texte) in nouvelles)
        {
            if (!existants.TryGetValue(cle, out var p))
                parametres.Ajouter(p = new Parametre(cle, texte, ReglagesAnnoncesParametres.Libelle(cle)));
            else if (p.Valeur == texte) continue;
            avant[cle] = existants.ContainsKey(cle) ? p.Valeur : null;
            p.Modifier(texte, auteur, maintenant);
            apres[cle] = texte;
        }

        if (apres.Count == 0) return Result<int>.Succes(0, "Aucun réglage n'a changé.");

        journal.Noter(auteur, Journal.Modification, Journal.EntiteReglagesAnnonces, "reglages", avant, apres);
        await uniteDeTravail.EnregistrerAsync(cancellationToken);
        memoire.Vider();
        return Result<int>.Succes(apres.Count, "Réglages enregistrés.");
    }
}
