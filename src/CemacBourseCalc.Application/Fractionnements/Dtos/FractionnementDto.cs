namespace CemacBourseCalc.Application.Fractionnements.Dtos;

/// <summary>Une division qui a pris effet, montrée au public : 1 ancienne action = Facteur nouvelles.</summary>
public sealed record FractionnementDto(int Facteur, DateOnly DateEffet, string LienAvis);
