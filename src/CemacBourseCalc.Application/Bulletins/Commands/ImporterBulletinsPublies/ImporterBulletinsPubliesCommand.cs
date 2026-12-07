using CemacBourseCalc.Application.Bulletins.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;

/// <summary>
/// Un passage de la récupération automatique : les séances publiées sur le site de la BVMAC après la
/// dernière séance en base (jusqu'à <paramref name="Aujourdhui"/>, au plus <paramref name="Maximum"/>),
/// de la plus ancienne à la plus récente. Lancé par la tâche programmée, au nom d'un compte (AuteurSysteme).
/// </summary>
public sealed record ImporterBulletinsPubliesCommand(DateOnly Aujourdhui, int Maximum) : IRequest<RapportImportAutomatiqueDto>;
