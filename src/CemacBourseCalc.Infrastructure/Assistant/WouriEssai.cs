using CemacBourseCalc.Application.Assistant.Dtos;
using CemacBourseCalc.Application.Assistant.Interfaces;
using CemacBourseCalc.Application.Common;

namespace CemacBourseCalc.Infrastructure.Assistant;

/// <summary>
/// La fausse IA de l'essai : elle n'appelle aucun service et ne coûte rien. Elle répète la question et dit combien
/// de lignes de données elle aurait reçues, pour vérifier tout le parcours (quota, panneau, liens) sans dépenser.
/// </summary>
public sealed class WouriEssai : IAssistantIa
{
    public Task<Result<ReponseIa>> RepondreAsync(DemandeIa demande, CancellationToken ct)
    {
        var lignes = demande.Contexte.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
        var texte = demande.Langue == "en"
            ? $"(Test mode) I am Wouri. I don't call the AI yet: your question « {demande.Question} » arrived safely, with {lignes} lines of market data."
            : $"(Mode essai) Je suis Wouri. Je n'appelle pas encore l'IA : votre question « {demande.Question} » est bien arrivée, avec {lignes} lignes de données du marché.";
        var lien = new LienWouriDto(demande.Langue == "en" ? "Today's market" : "Le marché aujourd'hui", "/marche");
        return Task.FromResult(Result<ReponseIa>.Succes(new ReponseIa(texte, [lien])));
    }
}
