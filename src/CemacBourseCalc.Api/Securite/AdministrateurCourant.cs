using System.Security.Claims;
using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Application.Administration.Interfaces;

namespace CemacBourseCalc.Api.Securite;

/// <summary>
/// L'administrateur authentifié par le cookie de session. Hors requête HTTP : le compte posé par une tâche
/// programmée (AuteurSysteme), sinon null (ligne de commande).
/// </summary>
public sealed class AdministrateurCourant(IHttpContextAccessor accesseur, AuteurSysteme systeme) : IAdministrateurCourant
{
    public Guid? Id =>
        accesseur.HttpContext?.User is { Identity.IsAuthenticated: true } utilisateur
        && Guid.TryParse(utilisateur.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : accesseur.HttpContext is null ? systeme.Id : null;
}
