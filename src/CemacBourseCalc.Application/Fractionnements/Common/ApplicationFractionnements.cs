using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Application.Titres.Interfaces;

namespace CemacBourseCalc.Application.Fractionnements.Common;

/// <summary>
/// Une division prend effet avec le premier cours enregistré à sa date ou après, que ce cours vienne d'un bulletin
/// ou d'une saisie à la main : même règle partout. Appelé par l'ajout d'un cours, dans son unité de travail.
/// </summary>
public sealed class ApplicationFractionnements(IFractionnementsEcriture fractionnements, ITitresEcriture titres, IJournalAdmin journal)
{
    public async Task AppliquerAsync(Guid titreId, DateOnly seance, Guid auteur, CancellationToken ct)
    {
        if (await fractionnements.EnAttenteAsync(titreId, ct) is not { } division || seance < division.DateEffet) return;
        if (await titres.ActionAsync(titreId, ct) is not { } action) return;

        var avant = new { action.Nominal, action.NombreTitres };
        division.Appliquer(action, seance);
        journal.Noter(auteur, Journal.Modification, Journal.EntiteFractionnement, division.Id.ToString(),
            avant, new { action.Nominal, action.NombreTitres, division.Facteur, division.AppliqueLe });
    }
}
