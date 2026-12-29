using CemacBourseCalc.Application.Assistant.Common;
using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using CemacBourseCalc.Application.Assistant.Queries.LireContexteFiche;
using CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;
using CemacBourseCalc.Application.Titres.Queries.ListerTitres;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Commands.PoserQuestionWouri;

/// <summary>
/// Dans l'ordre : Wouri allumé ? une question réservée dans le quota du jour ? puis les données de l'appli
/// (mêmes lectures que la liste des titres et « Le marché aujourd'hui ») et la réponse de l'IA. Si l'IA ne répond
/// pas, la question est rendue au visiteur. Seuls les liens vers une page du site sont gardés. Rien n'est enregistré.
/// </summary>
public sealed class PoserQuestionWouriCommandHandler(
    IReglagesWouriLecture lecture,
    IQuotaWouri quota,
    IAssistantIa ia,
    ISender mediator) : IRequestHandler<PoserQuestionWouriCommand, ReponseWouriDto>
{
    public const string MessagePause = "Wouri est en pause pour le moment. Revenez un peu plus tard.";
    public const string MessageQuota = "Vous avez utilisé vos questions gratuites du jour. Revenez demain : vous en aurez de nouvelles.";
    public const string MessagePlafond = "Wouri a reçu beaucoup de questions aujourd'hui. Revenez demain.";
    public const string MessageIndisponible = "Wouri ne peut pas répondre pour le moment. Réessayez dans quelques minutes : cette question ne vous a pas été comptée.";

    public async Task<ReponseWouriDto> Handle(PoserQuestionWouriCommand c, CancellationToken cancellationToken)
    {
        var reglages = ReglagesWouriParametres.Lire(
            (await lecture.LireAsync(ReglagesWouriParametres.Cles, cancellationToken)).ToDictionary(p => p.Cle, p => p.Valeur));
        if (!reglages.Actif) return Sans(ReponseWouriDto.EnPause, MessagePause, 0);

        var reservation = quota.Reserver(c.Visiteur, c.Adresse, reglages);
        switch (reservation.Issue)
        {
            case IssueQuota.QuotaVisiteur:
            case IssueQuota.QuotaAdresse:
                return Sans(ReponseWouriDto.QuotaAtteint, MessageQuota, 0);
            case IssueQuota.PlafondTotal:
                return Sans(ReponseWouriDto.QuotaAtteint, MessagePlafond, reservation.RestantesVisiteur);
        }

        try
        {
            var titres = await mediator.Send(new ListerTitresQuery(), cancellationToken);
            var seance = await mediator.Send(new ObtenirResumeSeanceQuery(null), cancellationToken);
            var fiche = c.TitreId is { } id ? await mediator.Send(new LireContexteFicheQuery(id), cancellationToken) : string.Empty;
            var demande = new DemandeIa(c.Langue, fiche + ContexteWouri.Construire(titres, seance), c.Historique, c.Question.Trim());

            var reponse = await ia.RepondreAsync(demande, cancellationToken);
            if (!reponse.Reussi || string.IsNullOrWhiteSpace(reponse.Valeur?.Texte))
            {
                quota.Rendre(c.Visiteur, c.Adresse);
                return Sans(ReponseWouriDto.Indisponible, MessageIndisponible, reservation.RestantesVisiteur + 1);
            }

            var liens = reponse.Valeur.Liens
                .Where(l => LimitesWouri.LienPermis(l.Chemin) && !string.IsNullOrWhiteSpace(l.Libelle))
                .Select(l => l with { Libelle = Couper(l.Libelle.Trim(), LimitesWouri.LibelleLienMaximum) })
                .DistinctBy(l => l.Chemin.ToLowerInvariant())
                .Take(LimitesWouri.LiensMaximum)
                .ToList();
            return new ReponseWouriDto(ReponseWouriDto.Repondu, reponse.Valeur.Texte.Trim(), liens, reservation.RestantesVisiteur);
        }
        catch
        {
            // Lecture ou IA en erreur : la question n'est pas comptée.
            quota.Rendre(c.Visiteur, c.Adresse);
            throw;
        }
    }

    private static ReponseWouriDto Sans(string statut, string texte, int restantes) => new(statut, texte, [], restantes);

    private static string Couper(string texte, int maximum) => texte.Length <= maximum ? texte : texte[..maximum].TrimEnd();
}
