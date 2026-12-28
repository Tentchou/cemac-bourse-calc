using CemacBourseCalc.Application.Annonces.Common;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Domain.Annonces;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.ModifierAnnonce;

/// <summary>
/// Modifie une annonce, la publie ou la repasse en brouillon. Image null : celle en place reste, sauf si
/// RetirerImage. Rend son identifiant.
/// </summary>
public sealed record ModifierAnnonceCommand(
    Guid Id, CategorieAnnonce Categorie, string? Titre, string? Texte, string? TitreEn, string? TexteEn,
    string? Source, string? LienSource, bool ALaUne, bool Publier, byte[]? Image, bool DroitImage, bool RetirerImage)
    : IRequest<Result<Guid>>, ISaisieAnnonce;
