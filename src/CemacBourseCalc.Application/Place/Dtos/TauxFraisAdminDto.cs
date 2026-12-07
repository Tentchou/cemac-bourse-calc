namespace CemacBourseCalc.Application.Place.Dtos;

/// <summary>
/// Un taux de frais pour l'administration. Valeur null : absent de la base (à saisir).
/// ModifieLe / ModifiePar : la dernière modification faite depuis l'administration (null : valeur d'origine).
/// </summary>
public sealed record TauxFraisAdminDto(string Cle, string Libelle, decimal? Valeur, DateTimeOffset? ModifieLe, string? ModifiePar);
