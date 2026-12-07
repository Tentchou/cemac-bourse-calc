namespace CemacBourseCalc.Application.Bulletins.Dtos;

/// <summary>Un bulletin de la cote publié sur le site de la BVMAC : la séance et l'adresse du PDF.</summary>
public sealed record BulletinPublie(DateOnly DateSeance, Uri Adresse);
