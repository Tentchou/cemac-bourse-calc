using CemacBourseCalc.Application.Apercus.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.LireApercuTitre;

/// <summary>Le titre et la description du lien d'une fiche ; null si le titre est inconnu.</summary>
public sealed record LireApercuTitreQuery(Guid Id) : IRequest<ApercuDto?>;
