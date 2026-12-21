using CemacBourseCalc.Application.Assistant.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Assistant.Queries.LireReglagesWouriAdmin;

/// <summary>Les réglages de Wouri pour l'administration, avec la date et l'auteur de la dernière modification.</summary>
public sealed record LireReglagesWouriAdminQuery : IRequest<ReglagesWouriAdminDto>;
