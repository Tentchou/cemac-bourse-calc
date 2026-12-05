using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Administration.Commands.ReinitialiserMotDePasse;

/// <summary>
/// Nouveau mot de passe pour un compte, depuis la ligne de commande du serveur seulement
/// (<c>dotnet run -- reinitialiser-mdp</c>) : aucune route de l'API ne l'expose.
/// Les sessions ouvertes du compte sont fermées.
/// </summary>
public sealed record ReinitialiserMotDePasseCommand(string Email, string MotDePasse) : IRequest<Result<bool>>
{
    public override string ToString() => $"{nameof(ReinitialiserMotDePasseCommand)} {{ Email = {Email} }}";
}
