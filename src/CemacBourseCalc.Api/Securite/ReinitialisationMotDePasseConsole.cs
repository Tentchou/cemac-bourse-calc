using CemacBourseCalc.Application.Administration.Commands.ReinitialiserMotDePasse;
using FluentValidation;
using MediatR;

namespace CemacBourseCalc.Api.Securite;

/// <summary>
/// Mot de passe oublié : <c>dotnet run --project src/CemacBourseCalc.Api -- reinitialiser-mdp</c>.
/// Seulement depuis le serveur (ou un poste qui a la chaîne de connexion) : aucune route publique.
/// Le nouveau mot de passe est tapé au clavier, masqué, et n'est écrit nulle part.
/// </summary>
public static class ReinitialisationMotDePasseConsole
{
    public const string Commande = "reinitialiser-mdp";

    public static async Task<int> ExecuterAsync(IServiceProvider services)
    {
        Console.WriteLine("Nouveau mot de passe pour un compte de l'administration CEMAC Bourse Calc.");
        var email = SaisieConsole.Demander("E-mail du compte : ");
        var motDePasse = SaisieConsole.DemanderMasque("Nouveau mot de passe (12 caractères au moins) : ");
        if (motDePasse != SaisieConsole.DemanderMasque("Confirmez le mot de passe : "))
        {
            Console.Error.WriteLine("Les deux mots de passe sont différents. Rien n'a été changé.");
            return 1;
        }

        await using var portee = services.CreateAsyncScope();
        var mediator = portee.ServiceProvider.GetRequiredService<ISender>();
        try
        {
            var resultat = await mediator.Send(new ReinitialiserMotDePasseCommand(email, motDePasse));
            if (!resultat.Reussi)
            {
                Console.Error.WriteLine(resultat.Message);
                return 1;
            }
            Console.WriteLine(resultat.Message);
            return 0;
        }
        catch (ValidationException v)
        {
            foreach (var erreur in v.Errors.Select(e => e.ErrorMessage).Distinct()) Console.Error.WriteLine(erreur);
            return 1;
        }
    }
}
