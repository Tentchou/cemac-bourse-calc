using CemacBourseCalc.Application.Marche.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Marche.Queries.ObtenirResumeSeance;

/// <summary>Le résumé d'une séance ; sans date, la dernière. Null : aucune séance à cette date (404).</summary>
public sealed record ObtenirResumeSeanceQuery(DateOnly? Date) : IRequest<ResumeSeanceDto?>;
