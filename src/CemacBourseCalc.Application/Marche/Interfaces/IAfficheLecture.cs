namespace CemacBourseCalc.Application.Marche.Interfaces;

/// <summary>Un titre choisi pour l'affiche, avec son dernier cours (null : jamais coté).</summary>
public sealed record TitreAfficheLu(
    Guid Id, string Isin, string Nom, string Emetteur, string Pays, string TypeTitre, decimal? Cours, DateOnly? DateSeance);

/// <summary>Les titres de l'affiche (choisis dans la configuration), dans leur ordre, titres radiés exclus.</summary>
public interface IAfficheLecture
{
    Task<IReadOnlyList<TitreAfficheLu>> TitresAsync(CancellationToken ct);
}
