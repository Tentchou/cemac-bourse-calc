using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Administration.Commands.ReinitialiserMotDePasse;

/// <summary>
/// Remplace l'empreinte du mot de passe et ferme toutes les sessions encore ouvertes du compte.
/// Le message peut dire qu'un e-mail est inconnu : la commande ne tourne que sur le serveur.
/// </summary>
public sealed class ReinitialiserMotDePasseCommandHandler(
    IAdministrateursEcriture administrateurs,
    IHacheurMotDePasse hacheur,
    IJournalAdmin journal,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge) : IRequestHandler<ReinitialiserMotDePasseCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ReinitialiserMotDePasseCommand c, CancellationToken cancellationToken)
    {
        var email = c.Email.Trim().ToLowerInvariant();
        var admin = await administrateurs.ParEmailAsync(email, cancellationToken);
        if (admin is null) return Result<bool>.Echec($"Aucun compte avec l'adresse {email}.");

        var maintenant = horloge.GetUtcNow();
        admin.ChangerMotDePasse(hacheur.Hacher(c.MotDePasse));
        var sessions = await administrateurs.SessionsOuvertesAsync(admin.Id, maintenant, cancellationToken);
        foreach (var session in sessions) session.Revoquer(maintenant);

        journal.Noter(admin.Id, Journal.ReinitialisationMotDePasse, Journal.EntiteAdministrateur, admin.Id.ToString());
        await uniteDeTravail.EnregistrerAsync(cancellationToken);

        var fermees = sessions.Count == 0 ? "aucune session n'était ouverte" : $"{sessions.Count} session(s) fermée(s)";
        return Result<bool>.Succes(true, $"Le mot de passe de {admin.Nom} est changé ; {fermees}.");
    }
}
