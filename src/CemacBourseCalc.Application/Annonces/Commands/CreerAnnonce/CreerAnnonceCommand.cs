using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.CreerAnnonce;

/// <summary>Écrit une annonce, publiée tout de suite ou gardée en brouillon. Rend son identifiant.</summary>
public sealed record CreerAnnonceCommand(
    CategorieAnnonce Categorie, string? Titre, string? Texte, string? Corps, string? TitreEn, string? TexteEn, string? CorpsEn,
    string? Source, string? LienSource, Guid? TitreId, bool ALaUne, bool Publier, IReadOnlyList<ImageSaisie>? Images, bool DroitImage)
    : IRequest<Result<Guid>>, ISaisieAnnonce;
