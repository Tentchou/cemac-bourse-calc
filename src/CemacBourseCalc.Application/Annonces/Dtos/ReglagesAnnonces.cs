namespace CemacBourseCalc.Application.Annonces.Dtos;

/// <summary>
/// Les annonces que le site fait seul, chacune avec son interrupteur. ImageSeance : le visiteur peut mettre en statut
/// l'image d'un résumé de séance (elle porte des chiffres de la BVMAC) ; éteint tant que la BVMAC n'a pas répondu.
/// </summary>
public sealed record ReglagesAnnonces(bool Seances, bool Paiements, bool NouveauxTitres, bool ImageSeance);
