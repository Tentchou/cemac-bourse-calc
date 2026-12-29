using CemacBourseCalc.Domain.Calculs;

namespace CemacBourseCalc.Application.Bulletins.Interfaces;

/// <summary>
/// Un titre de la base, pour rapprocher les lignes du bulletin (par ISIN), contrôler le coupon couru et, pour une
/// action, son nombre de titres. Division : celle qui attend son bulletin, s'il y en a une.
/// </summary>
public sealed record TitreReference(
    Guid Id, string Isin, string Nom, string TypeTitre, string Statut, CaracteristiquesObligation? Obligation,
    long? NombreTitres = null, DivisionEnAttente? Division = null);

public sealed record DivisionEnAttente(int Facteur, DateOnly DateEffet);

/// <summary>Un émetteur de la base, pour reconnaître celui d'une action nouvellement cotée (par son nom).</summary>
public sealed record EmetteurReference(Guid Id, string Nom);

/// <summary>Ce que l'analyse d'un bulletin lit en base (Dapper, lecture seule).</summary>
public interface IBulletinsLecture
{
    /// <summary>Tous les titres (quelques dizaines sur la BVMAC), avec les caractéristiques des obligations.</summary>
    Task<IReadOnlyList<TitreReference>> TitresAsync(CancellationToken ct);

    /// <summary>Les émetteurs (quelques dizaines), lus seulement si le bulletin cote une action inconnue.</summary>
    Task<IReadOnlyList<EmetteurReference>> EmetteursAsync(CancellationToken ct);

    /// <summary>Le nombre de cours déjà enregistrés pour une séance.</summary>
    Task<int> CoursDeLaSeanceAsync(DateOnly dateSeance, CancellationToken ct);
}
