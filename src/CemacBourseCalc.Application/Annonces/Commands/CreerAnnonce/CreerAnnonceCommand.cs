using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.CreerAnnonce;

/// <summary>Écrit une annonce, publiée tout de suite ou gardée en brouillon. Rend son identifiant.</summary>
public sealed record CreerAnnonceCommand(
    CategorieAnnonce Categorie, string? Titre, string? Texte, string? TitreEn, string? TexteEn,
    string? Source, string? LienSource, bool ALaUne, bool Publier, byte[]? Image, bool DroitImage)
    : IRequest<Result<Guid>>, ISaisieAnnonce;
