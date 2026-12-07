using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;
using CemacBourseCalc.Infrastructure.Bulletins;
using MediatR;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Api.Hebergement;

/// <summary>
/// Tâche programmée : aux heures de <c>ImportAutomatique:Horaires</c> (heure de Douala), un passage de
/// <see cref="ImporterBulletinsPubliesCommand"/>. Désactivée tant que <c>ImportAutomatique:Actif</c> est faux
/// ou que <c>ImportAutomatique:AuteurEmail</c> ne désigne pas un compte actif de l'administration.
/// Une seule instance de l'API (hébergement actuel) : pas de verrou entre serveurs.
/// </summary>
public sealed class ImportAutomatiqueBulletins(
    IServiceScopeFactory portees,
    IOptions<OptionsImportAutomatique> options,
    TimeProvider horloge,
    ILogger<ImportAutomatiqueBulletins> journal) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken arret)
    {
        var o = options.Value;
        if (!o.Actif)
        {
            journal.LogInformation("Récupération automatique du bulletin désactivée (ImportAutomatique:Actif).");
            return;
        }
        var horaires = HorairesPassage.Lire(o.Horaires);
        if (horaires.Count == 0 || !TimeZoneInfo.TryFindSystemTimeZoneById(o.FuseauHoraire, out var fuseau))
        {
            journal.LogWarning("Récupération automatique du bulletin : horaires ou fuseau horaire invalides.");
            return;
        }

        while (!arret.IsCancellationRequested)
        {
            var maintenant = horloge.GetUtcNow();
            var prochain = HorairesPassage.Prochain(maintenant, horaires, fuseau);
            journal.LogInformation("Prochaine recherche du bulletin : {Heure:yyyy-MM-dd HH:mm} UTC.", prochain);
            try
            {
                await Task.Delay(prochain - maintenant, horloge, arret);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            await PasserAsync(o, fuseau, arret);
        }
    }

    private async Task PasserAsync(OptionsImportAutomatique o, TimeZoneInfo fuseau, CancellationToken arret)
    {
        try
        {
            await using var portee = portees.CreateAsyncScope();
            var services = portee.ServiceProvider;
            var auteur = await services.GetRequiredService<IAdministrateursEcriture>()
                .ParEmailAsync(o.AuteurEmail.Trim().ToLowerInvariant(), arret);
            if (auteur is not { Actif: true })
            {
                journal.LogWarning("Récupération automatique du bulletin : ImportAutomatique:AuteurEmail ne désigne aucun compte actif.");
                return;
            }
            services.GetRequiredService<AuteurSysteme>().Id = auteur.Id;

            var aujourdhui = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(horloge.GetUtcNow(), fuseau).DateTime);
            var rapport = await services.GetRequiredService<ISender>()
                .Send(new ImporterBulletinsPubliesCommand(aujourdhui, Math.Max(1, o.MaximumParPassage)), arret);

            if (rapport.Erreur is not null) journal.LogWarning("Bulletin : {Erreur}", rapport.Erreur);
            foreach (var s in rapport.Seances)
                journal.LogInformation("Bulletin du {Seance:yyyy-MM-dd} : {Statut} — {Detail}", s.DateSeance, s.Statut, s.Detail);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            journal.LogError(e, "Récupération automatique du bulletin : erreur inattendue.");
        }
    }
}
