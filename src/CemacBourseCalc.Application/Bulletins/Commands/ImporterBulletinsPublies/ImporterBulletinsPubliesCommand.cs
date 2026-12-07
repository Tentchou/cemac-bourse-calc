using CemacBourseCalc.Application.Bulletins.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;

/// <summary>
/// Un passage de la récupération automatique : les séances publiées sur le site de la BVMAC après la
/// dernière séance en base (jusqu'à aujourd'hui à Douala, au plus ImportAutomatique:MaximumParPassage),
/// de la plus ancienne à la plus récente. Lancé par la tâche programmée (au nom d'AuteurSysteme) ou par
/// le bouton « Lancer maintenant » de l'administration (au nom de l'administrateur connecté).
/// </summary>
public sealed record ImporterBulletinsPubliesCommand : IRequest<RapportImportAutomatiqueDto>;
