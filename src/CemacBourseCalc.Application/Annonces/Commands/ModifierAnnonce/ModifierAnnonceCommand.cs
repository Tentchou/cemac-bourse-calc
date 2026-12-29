using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.ModifierAnnonce;

/// <summary>
/// Modifie une annonce, la publie ou la repasse en brouillon. Images : toutes celles
/// voulues, dans l'ordre ; null, celles en place restent. Rend son identifiant.
/// </summary>
public sealed record ModifierAnnonceCommand(
    Guid Id, CategorieAnnonce Categorie, string? Titre, string? Texte, string? Corps, string? TitreEn, string? TexteEn, string? CorpsEn,
    string? Source, string? LienSource, Guid? TitreId, bool ALaUne, bool Publier, IReadOnlyList<ImageSaisie>? Images, bool DroitImage)
    : IRequest<Result<Guid>>, ISaisieAnnonce;
