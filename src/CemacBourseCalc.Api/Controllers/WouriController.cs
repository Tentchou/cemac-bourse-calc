using CemacBourseCalc.Application.Assistant.Commands.PoserQuestionWouri;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Queries.ObtenirEtatWouri;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemacBourseCalc.Api.Controllers;

/// <summary>Wouri, l'assistante du site public. L'adresse internet vient de la connexion, jamais du navigateur.</summary>
[ApiController]
[Route("api/wouri")]
public sealed class WouriController(ISender mediator) : ControllerBase
{
    /// <summary>Ce que le navigateur envoie : son identifiant, la question, la langue du site, les derniers messages et la fiche ouverte.</summary>
    public sealed record QuestionRequete(Guid Visiteur, string Question, string Langue, IReadOnlyList<EchangeWouriDto>? Historique, Guid? TitreId = null);

    /// <summary>Une question fait au plus 500 caractères et l'historique 6 messages : 32 ko suffisent largement.</summary>
    private const long TailleRequeteMaximum = 32_000;

    /// <summary>GET api/wouri/etat?visiteur={guid} : Wouri allumé ou non, et les questions qui restent aujourd'hui.</summary>
    [HttpGet("etat")]
    public async Task<ActionResult<EtatWouriDto>> Etat([FromQuery] Guid visiteur, CancellationToken ct) =>
        Ok(await mediator.Send(new ObtenirEtatWouriQuery(visiteur, Adresse()), ct));

    /// <summary>POST api/wouri/questions : la réponse de Wouri, ou le statut qui explique son absence (quota, pause…).</summary>
    [HttpPost("questions")]
    [RequestSizeLimit(TailleRequeteMaximum)]
    public async Task<ActionResult<ReponseWouriDto>> Poser(QuestionRequete requete, CancellationToken ct) =>
        Ok(await mediator.Send(new PoserQuestionWouriCommand(
            requete.Visiteur, Adresse(), requete.Question ?? string.Empty, requete.Langue ?? string.Empty, requete.Historique ?? [], requete.TitreId), ct));

    private string Adresse() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnue";
}
