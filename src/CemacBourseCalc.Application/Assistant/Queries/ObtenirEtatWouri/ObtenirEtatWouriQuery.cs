using CemacBourseCalc.Application.Assistant.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.ObtenirEtatWouri;

/// <summary>À l'ouverture du panneau : Wouri est-il allumé, et combien de questions reste-t-il au visiteur aujourd'hui ?</summary>
public sealed record ObtenirEtatWouriQuery(Guid Visiteur, string Adresse) : IRequest<EtatWouriDto>;
