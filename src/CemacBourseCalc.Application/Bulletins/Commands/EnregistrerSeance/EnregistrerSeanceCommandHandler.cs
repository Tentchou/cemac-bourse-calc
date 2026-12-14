using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Common.Masse;
using CemacBourseCalc.Application.Referentiel.Commands.AjouterEmetteur;
using CemacBourseCalc.Application.Titres.Commands.AjouterAction;
using CemacBourseCalc.Application.Titres.Commands.AjouterCours;
using CemacBourseCalc.Application.Titres.Commands.AjouterCoursEnMasse;
using CemacBourseCalc.Domain.Communs;
using CemacBourseCalc.Domain.Place;
using FluentValidation;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;

/// <summary>
/// Aucune règle propre : chaque création passe par la commande de saisie manuelle (émetteur, action, cours),
/// avec ses contrôles et son journal, dans une seule transaction. Une nouvelle action est créée sans valeur
/// nominale (le bulletin ne la publie pas) ; son émetteur, s'il manque, est créé comme entreprise du pays de l'ISIN.
/// </summary>
public sealed class EnregistrerSeanceCommandHandler(ISender mediator, IUniteDeTravail uniteDeTravail, ISeancesEcriture seances)
    : IRequestHandler<EnregistrerSeanceCommand, Result<ResultatMasseDto>>
{
    public async Task<Result<ResultatMasseDto>> Handle(EnregistrerSeanceCommand c, CancellationToken cancellationToken)
    {
        await using var transaction = await uniteDeTravail.CommencerTransactionAsync(cancellationToken);

        var titres = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var emetteursCrees = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var nouvelle in c.NouvellesActions)
        {
            // L'émetteur : celui reconnu à l'analyse, ou celui déjà créé pour une autre action de la séance, sinon un nouveau.
            var emetteurId = nouvelle.EmetteurId ?? (emetteursCrees.TryGetValue(nouvelle.Emetteur.Trim(), out var dejaCree) ? dejaCree : null);
            if (emetteurId is null)
            {
                var emetteur = await EnvoyerAsync(new AjouterEmetteurCommand(
                    nouvelle.Emetteur, null, TypeEmetteur.Entreprise, Enum.Parse<PaysCemac>(nouvelle.PaysCode), null), cancellationToken);
                if (!emetteur.Reussi) return await EchecAsync(transaction, $"{nouvelle.Isin} : {emetteur.Message}", cancellationToken);
                emetteurId = emetteursCrees[nouvelle.Emetteur.Trim()] = emetteur.Valeur;
            }

            var action = await EnvoyerAsync(new AjouterActionCommand(
                nouvelle.Isin, nouvelle.Nom, emetteurId.Value, null, null, nouvelle.NombreTitres), cancellationToken);
            if (!action.Reussi) return await EchecAsync(transaction, $"{nouvelle.Isin} : {action.Message}", cancellationToken);
            titres[nouvelle.Isin] = action.Valeur;
        }

        var lignes = new List<AjouterCoursCommand>(c.Cours.Count);
        foreach (var l in c.Cours)
        {
            var titreId = l.TitreId ?? (titres.TryGetValue(l.Isin, out var cree) ? cree : (Guid?)null);
            if (titreId is null) return await EchecAsync(transaction, $"{l.Isin} : titre inconnu, rien n'a été enregistré.", cancellationToken);
            lignes.Add(new AjouterCoursCommand(titreId.Value, c.DateSeance, null, l.CoursCloture, l.Volume, l.CouponCouruPublie));
        }

        // Même import que la saisie en masse ; sa transaction se joint à celle-ci.
        var import = await mediator.Send(new AjouterCoursEnMasseCommand(lignes), cancellationToken);
        if (import is not { Reussi: true, Valeur.Complet: true })
        {
            await transaction.AnnulerAsync(cancellationToken);
            return import;
        }

        // La synthèse du bulletin (numéro, indice, transactions, montants) : une ligne par séance.
        if (c.NumeroBulletin is { } numero)
        {
            var s = c.Synthese;
            var existante = await seances.TrouverAsync(c.DateSeance, cancellationToken);
            if (existante is null)
                seances.Ajouter(new Seance(c.DateSeance, numero, s?.Indice, s?.VariationIndice, s?.NombreTransactions, s?.ValeurActions, s?.ValeurObligations));
            else
                existante.Remplacer(numero, s?.Indice, s?.VariationIndice, s?.NombreTransactions, s?.ValeurActions, s?.ValeurObligations);
            await uniteDeTravail.EnregistrerAsync(cancellationToken);
        }

        await transaction.ValiderAsync(cancellationToken);
        var message = titres.Count == 0
            ? $"{lignes.Count} cours enregistrés."
            : $"{lignes.Count} cours enregistrés ; {titres.Count} action(s) créée(s) : {string.Join(", ", c.NouvellesActions.Select(n => n.Nom))} (valeur nominale à compléter dans Actions).";
        return Result<ResultatMasseDto>.Succes(import.Valeur!, message);
    }

    /// <summary>Une commande de saisie manuelle ; une saisie refusée par son validateur devient un échec avec son message.</summary>
    private async Task<Result<Guid>> EnvoyerAsync(IRequest<Result<Guid>> commande, CancellationToken ct)
    {
        try
        {
            return await mediator.Send(commande, ct);
        }
        catch (ValidationException v)
        {
            return Result<Guid>.Echec(string.Join(" ", v.Errors.Select(e => e.ErrorMessage).Distinct()));
        }
    }

    private static async Task<Result<ResultatMasseDto>> EchecAsync(ITransactionEcriture transaction, string message, CancellationToken ct)
    {
        await transaction.AnnulerAsync(ct);
        return Result<ResultatMasseDto>.Echec($"Rien n'a été enregistré. {message}");
    }
}
