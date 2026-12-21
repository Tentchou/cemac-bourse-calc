// Rubrique « Wouri » : l'interrupteur et les trois limites par jour. Logique pure, testée dans
// reglagesWouri.test.js. Mêmes bornes que le validateur de l'API (ModifierReglagesWouriCommandValidator).

export const CHAMPS_WOURI = [
  { champ: 'questionsParVisiteur', min: 1, max: 100 },
  { champ: 'questionsParAdresse', min: 1, max: 1000 },
  { champ: 'questionsTotal', min: 1, max: 100000 },
]

/**
 * Questions gratuites par jour chez Google (offre gratuite, au 21/12/2026) : 500 pour gemini-3.5-flash-lite et
 * 500 pour le modèle de secours gemini-3.1-flash-lite. Au-delà, Google refuse : Wouri répond « indisponible ».
 */
export const QUESTIONS_GRATUITES_GOOGLE = 1000

/** La saisie de départ, depuis la réponse de l'API. */
export function saisieWouri(reglages) {
  return {
    actif: Boolean(reglages.actif),
    ...Object.fromEntries(CHAMPS_WOURI.map(({ champ }) => [champ, String(reglages[champ] ?? '')])),
  }
}

/**
 * Vérifie la saisie ; rend { commande } (corps du PUT) ou { erreurs } par champ :
 * 'vide', 'borne' (pas un entier entre min et max) ou 'adresse' (moins par adresse que par visiteur).
 */
export function verifierWouri(saisie) {
  const erreurs = {}
  const commande = { actif: Boolean(saisie.actif) }
  for (const { champ, min, max } of CHAMPS_WOURI) {
    const texte = String(saisie[champ] ?? '').replace(/[\s  ]/g, '')
    if (texte === '') erreurs[champ] = 'vide'
    else if (!/^\d+$/.test(texte) || Number(texte) < min || Number(texte) > max) erreurs[champ] = 'borne'
    else commande[champ] = Number(texte)
  }
  if (!erreurs.questionsParVisiteur && !erreurs.questionsParAdresse && commande.questionsParAdresse < commande.questionsParVisiteur)
    erreurs.questionsParAdresse = 'adresse'
  return Object.keys(erreurs).length ? { erreurs } : { commande }
}

/** Le plafond du site dépasse-t-il ce que Google donne gratuitement par jour ? null si le plafond n'est pas lisible. */
export function depasseGratuit(saisie) {
  const total = Number(String(saisie.questionsTotal ?? '').replace(/[\s  ]/g, ''))
  if (!Number.isInteger(total) || total <= 0) return null
  return total > QUESTIONS_GRATUITES_GOOGLE
}
