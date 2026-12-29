using CemacBourseCalc.Application.Titres.Dtos;

namespace CemacBourseCalc.Application.Bulletins.Dtos;

/// <summary>
/// Une action cotée pour la première fois, créée à l'enregistrement à partir du bulletin seul :
/// nom court et nombre de titres du tableau de capitalisation, émetteur du tableau de la séance, pays
/// tiré de l'ISIN. EmetteurId : l'émetteur de même nom déjà en base, sinon null (il sera créé).
/// La valeur nominale n'est pas publiée au bulletin : elle reste vide, à compléter dans Actions.
/// </summary>
public sealed record NouvelleActionDto(string Isin, string Nom, string Emetteur, Guid? EmetteurId, string PaysCode, long NombreTitres);

/// <summary>
/// Une ligne du bulletin rapprochée de la base. TitreId null : titre inconnu. Probleme : la raison qui
/// empêche d'enregistrer cette ligne (titre inconnu, type différent). Controle : coupon couru publié face
/// à notre calcul (obligations). NouvelleAction : action inconnue que le bulletin suffit à créer.
/// DivisionSuspecte : le nombre d'actions a été multiplié d'autant sans division enregistrée. DivisionAppliquee : la
/// division enregistrée qui prendra effet avec ce bulletin.
/// </summary>
public sealed record LigneBulletinDto(
    string Isin,
    string Nom,
    string TypeTitre,
    Guid? TitreId,
    decimal? CoursCloture,
    long? Volume,
    decimal? CouponCouruPublie,
    ControleCouponCouruDto? Controle,
    string? Probleme,
    NouvelleActionDto? NouvelleAction = null,
    int? DivisionSuspecte = null,
    int? DivisionAppliquee = null);

/// <summary>Un titre de la base absent des tableaux de la séance (information, ne bloque pas).</summary>
public sealed record TitreAbsentDto(string Isin, string Nom, string TypeTitre);

/// <summary>
/// L'aperçu d'un bulletin, avant tout enregistrement. Importable seulement si aucune ligne n'est
/// illisible ou inconnue (une nouvelle action complète n'est pas inconnue : elle sera créée) et si la
/// séance n'a pas déjà été saisie.
/// </summary>
public sealed record BulletinAnalyseDto(
    int Numero,
    DateOnly DateSeance,
    int CoursDejaEnregistres,
    IReadOnlyList<LigneBulletinDto> Lignes,
    IReadOnlyList<string> Anomalies,
    IReadOnlyList<TitreAbsentDto> Absents,
    bool Importable,
    SyntheseSeanceDto? Synthese = null);

/// <summary>
/// La synthèse imprimée en tête du bulletin (indice BVMAC-AS, variation du jour en %, transactions, montants échangés
/// en FCFA), gardée avec la séance. Chaque chiffre illisible reste vide.
/// </summary>
public sealed record SyntheseSeanceDto(decimal? Indice, decimal? VariationIndice, int? NombreTransactions, decimal? ValeurActions, decimal? ValeurObligations);
