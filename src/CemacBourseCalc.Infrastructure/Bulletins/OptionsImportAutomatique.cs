namespace CemacBourseCalc.Infrastructure.Bulletins;

/// <summary>Réglages de la récupération automatique du bulletin de la cote (section « ImportAutomatique »).</summary>
public sealed class OptionsImportAutomatique
{
    public const string Section = "ImportAutomatique";

    /// <summary>Vrai en production (appsettings.json), faux en développement : l'API locale ne va pas sur le site de la BVMAC.</summary>
    public bool Actif { get; set; }

    /// <summary>La page qui liste les bulletins.</summary>
    public string PageListe { get; set; } = "";

    /// <summary>Le seul hôte d'où un PDF peut être téléchargé.</summary>
    public string HoteAutorise { get; set; } = "";

    /// <summary>Heures de passage, heure locale de <see cref="FuseauHoraire"/> (« HH:mm »).</summary>
    public string[] Horaires { get; set; } = [];

    /// <summary>Fuseau des horaires et de la date du jour (IANA, par ex. « Africa/Douala »).</summary>
    public string FuseauHoraire { get; set; } = "Africa/Douala";

    /// <summary>Le compte de l'administration au nom duquel les cours sont importés et journalisés.</summary>
    public string AuteurEmail { get; set; } = "";

    /// <summary>Séances traitées au plus par passage (rattrapage après une absence).</summary>
    public int MaximumParPassage { get; set; } = 5;

    /// <summary>
    /// Une séance publiée mais absente de la base (lien faux sur le site, panne) est rattrapée pendant ce nombre
    /// de jours. Au-delà, elle n'est plus cherchée : l'administrateur dépose le PDF lui-même.
    /// </summary>
    public int JoursRattrapage { get; set; } = 31;

    /// <summary>
    /// Coupons courus publiés pouvant différer de notre calcul sans bloquer la séance : elle est importée et l'écart
    /// signalé. Au-delà, elle reste à vérifier. 0 : tout écart bloque.
    /// </summary>
    public int MaximumCouponsDifferents { get; set; } = 2;

    /// <summary>Délai d'attente d'une réponse du site de la BVMAC.</summary>
    public int DelaiSecondes { get; set; } = 60;

    /// <summary>Nom annoncé au site de la BVMAC (en-tête User-Agent).</summary>
    public string AgentUtilisateur { get; set; } = "CEMAC-Bourse-Calc/1.0 (outil educatif)";
}
