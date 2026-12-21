// Rubrique « Wouri » : l'interrupteur et les trois limites par jour. Logique pure, testée dans
// reglagesWouri.test.js. Mêmes bornes que le validateur de l'API (ModifierReglagesWouriCommandValidator).

export const CHAMPS_WOURI = [
  { champ: 'questionsParVisiteur', min: 1, max: 100 },
  { champ: 'questionsParAdresse', min: 1, max: 1000 },
  { champ: 'questionsTotal', min: 1, max: 100000 },
]

/** Coût estimé d'une question avec Claude Haiku 5.5 (environ 1 000 mots lus, 150 écrits), en FCFA, arrondi au-dessus. */
export const COUT_QUESTION_FCFA = 1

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

/** Dépense maximale par jour et par mois (30 jours) si le plafond du site est atteint chaque jour. */
export function depenseMaximale(saisie) {
  const total = Number(String(saisie.questionsTotal ?? '').replace(/[\s  ]/g, ''))
  if (!Number.isInteger(total) || total <= 0) return null
  return { jour: total * COUT_QUESTION_FCFA, mois: total * COUT_QUESTION_FCFA * 30 }
}
