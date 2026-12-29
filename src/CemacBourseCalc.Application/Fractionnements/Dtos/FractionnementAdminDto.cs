namespace CemacBourseCalc.Application.Fractionnements.Dtos;

/// <summary>Une division dans l'administration. AppliqueLe null : en attente du bulletin, encore modifiable.</summary>
public sealed record FractionnementAdminDto(
    Guid Id, Guid TitreId, string Isin, string Nom, int Facteur, DateOnly DateEffet, string LienAvis, DateOnly? AppliqueLe);
