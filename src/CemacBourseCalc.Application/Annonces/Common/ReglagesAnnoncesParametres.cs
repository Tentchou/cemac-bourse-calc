using CemacBourseCalc.Application.Annonces.Dtos;

namespace CemacBourseCalc.Application.Annonces.Common;

/// <summary>
/// Les réglages des annonces dans la table parametre, comme ceux de Wouri. Une clé absente prend sa valeur par défaut :
/// les trois annonces automatiques allumées, l'image des séances éteinte.
/// </summary>
public static class ReglagesAnnoncesParametres
{
    public const string Seances = "ANNONCES_SEANCES";
    public const string Paiements = "ANNONCES_PAIEMENTS";
    public const string NouveauxTitres = "ANNONCES_NOUVEAUX_TITRES";
    public const string ImageSeance = "ANNONCES_IMAGE_SEANCE";

    public static readonly string[] Cles = [Seances, Paiements, NouveauxTitres, ImageSeance];
    public static readonly ReglagesAnnonces ParDefaut = new(true, true, true, false);

    public static string Libelle(string cle) => cle switch
    {
        Seances => "Annonce automatique : résumé de chaque séance (1 = oui, 0 = non)",
        Paiements => "Annonce automatique : paiements des obligations (1 = oui, 0 = non)",
        NouveauxTitres => "Annonce automatique : nouveau titre à la cote (1 = oui, 0 = non)",
        ImageSeance => "Mettre en statut l'image d'une séance, avec les chiffres de la BVMAC (1 = oui, 0 = non)",
        _ => throw new ArgumentOutOfRangeException(nameof(cle), cle, "Clé inconnue.")
    };

    public static ReglagesAnnonces Lire(IReadOnlyDictionary<string, string> valeurs)
    {
        bool Oui(string cle, bool defaut) => valeurs.TryGetValue(cle, out var v) ? v == "1" : defaut;
        return new ReglagesAnnonces(
            Oui(Seances, ParDefaut.Seances), Oui(Paiements, ParDefaut.Paiements),
            Oui(NouveauxTitres, ParDefaut.NouveauxTitres), Oui(ImageSeance, ParDefaut.ImageSeance));
    }

    public static IReadOnlyDictionary<string, string> EnTexte(ReglagesAnnonces r) => new Dictionary<string, string>
    {
        [Seances] = r.Seances ? "1" : "0",
        [Paiements] = r.Paiements ? "1" : "0",
        [NouveauxTitres] = r.NouveauxTitres ? "1" : "0",
        [ImageSeance] = r.ImageSeance ? "1" : "0",
    };
}
