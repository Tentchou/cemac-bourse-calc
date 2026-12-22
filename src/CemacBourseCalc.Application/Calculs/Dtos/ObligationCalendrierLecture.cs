using CemacBourseCalc.Domain.Calculs;

namespace CemacBourseCalc.Application.Calculs.Dtos;

/// <summary>Une obligation lue pour le calendrier : son identifiant, le pays de l'émetteur et ses caractéristiques.</summary>
public sealed record ObligationCalendrierLecture(Guid TitreId, string Pays, CaracteristiquesObligation Caracteristiques);
