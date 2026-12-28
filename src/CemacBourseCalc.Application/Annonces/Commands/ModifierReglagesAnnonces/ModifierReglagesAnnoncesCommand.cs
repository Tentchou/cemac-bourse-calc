using CemacBourseCalc.Application.Common;
using MediatR;

namespace CemacBourseCalc.Application.Annonces.Commands.ModifierReglagesAnnonces;

/// <summary>Les interrupteurs des annonces automatiques, enregistrés ensemble. Rend le nombre de réglages changés.</summary>
public sealed record ModifierReglagesAnnoncesCommand(bool Seances, bool Paiements, bool NouveauxTitres, bool ImageSeance) : IRequest<Result<int>>;
