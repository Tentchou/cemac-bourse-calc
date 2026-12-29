using CemacBourseCalc.Application.Apercus.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Apercus.Queries.LireApercuAnnonce;

/// <summary>Le titre et la description du lien d'une annonce ; null si elle n'est pas publiée.</summary>
public sealed record LireApercuAnnonceQuery(Guid Id) : IRequest<ApercuDto?>;
