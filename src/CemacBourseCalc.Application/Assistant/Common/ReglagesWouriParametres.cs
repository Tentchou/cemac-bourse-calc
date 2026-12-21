using System.Globalization;
using CemacBourseCalc.Application.Assistant.Dtos;

namespace CemacBourseCalc.Application.Assistant.Common;

/// <summary>
/// Les réglages de Wouri dans la table parametre. Une clé absente de la base prend sa valeur par défaut :
/// Wouri éteint, 5 questions par visiteur, 30 par adresse, 300 en tout par jour. L'administration les crée en
/// enregistrant ses réglages (aucune migration).
/// </summary>
public static class ReglagesWouriParametres
{
    public const string Actif = "WOURI_ACTIF";
    public const string QuestionsParVisiteur = "WOURI_QUESTIONS_PAR_VISITEUR";
    public const string QuestionsParAdresse = "WOURI_QUESTIONS_PAR_ADRESSE";
    public const string QuestionsTotal = "WOURI_QUESTIONS_TOTAL_PAR_JOUR";

    public static readonly string[] Cles = [Actif, QuestionsParVisiteur, QuestionsParAdresse, QuestionsTotal];

    public static readonly ReglagesWouri ParDefaut = new(false, 5, 30, 300);

    public static string Libelle(string cle) => cle switch
    {
        Actif => "Wouri répond aux visiteurs (1 = oui, 0 = non)",
        QuestionsParVisiteur => "Questions gratuites par visiteur et par jour",
        QuestionsParAdresse => "Questions par adresse internet et par jour (plusieurs visiteurs peuvent la partager)",
        QuestionsTotal => "Questions au plus par jour pour tout le site (plafond de dépense)",
        _ => throw new ArgumentOutOfRangeException(nameof(cle), cle, "Clé inconnue.")
    };

    /// <summary>Les réglages à partir des valeurs en base ; une valeur absente ou illisible prend sa valeur par défaut.</summary>
    public static ReglagesWouri Lire(IReadOnlyDictionary<string, string> valeurs)
    {
        int Entier(string cle, int defaut) =>
            valeurs.TryGetValue(cle, out var t) && int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : defaut;

        return new ReglagesWouri(
            valeurs.TryGetValue(Actif, out var actif) ? actif == "1" : ParDefaut.Actif,
            Entier(QuestionsParVisiteur, ParDefaut.QuestionsParVisiteur),
            Entier(QuestionsParAdresse, ParDefaut.QuestionsParAdresse),
            Entier(QuestionsTotal, ParDefaut.QuestionsTotal));
    }

    public static IReadOnlyDictionary<string, string> EnTexte(ReglagesWouri r) => new Dictionary<string, string>
    {
        [Actif] = r.Actif ? "1" : "0",
        [QuestionsParVisiteur] = r.QuestionsParVisiteur.ToString(CultureInfo.InvariantCulture),
        [QuestionsParAdresse] = r.QuestionsParAdresse.ToString(CultureInfo.InvariantCulture),
        [QuestionsTotal] = r.QuestionsTotal.ToString(CultureInfo.InvariantCulture),
    };
}
