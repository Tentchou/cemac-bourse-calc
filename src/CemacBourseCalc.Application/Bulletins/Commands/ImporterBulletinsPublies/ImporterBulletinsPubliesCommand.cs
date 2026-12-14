using CemacBourseCalc.Application.Bulletins.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;

/// <summary>
/// Un passage de la récupération automatique : les séances publiées sur le site de la BVMAC et absentes de la
/// base, des ImportAutomatique:JoursRattrapage derniers jours jusqu'à aujourd'hui à Douala (au plus
/// ImportAutomatique:MaximumParPassage), de la plus ancienne à la plus récente. Une séance manquée plus tôt
/// (par exemple parce que le site donnait un lien faux) est donc rattrapée, pas seulement celles après la dernière. Lancé par la tâche programmée (au nom d'AuteurSysteme) ou par
/// le bouton « Lancer maintenant » de l'administration (au nom de l'administrateur connecté).
/// </summary>
public sealed record ImporterBulletinsPubliesCommand : IRequest<RapportImportAutomatiqueDto>;
