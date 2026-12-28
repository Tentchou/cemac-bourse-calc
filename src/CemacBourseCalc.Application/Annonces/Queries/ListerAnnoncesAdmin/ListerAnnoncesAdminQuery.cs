using CemacBourseCalc.Application.Annonces.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Queries.ListerAnnoncesAdmin;

/// <summary>Tout pour l'administration : réglages, annonces écrites (brouillons compris) et automatiques (cachées comprises).</summary>
public sealed record ListerAnnoncesAdminQuery : IRequest<AnnoncesAdminDto>;
