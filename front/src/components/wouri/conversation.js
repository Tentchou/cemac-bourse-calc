// Logique de Wouri sans React (testée à part) : identifiant du visiteur, amorce montrée une fois,
// fil de la conversation et messages renvoyés à l'API. Rien n'est gardé ailleurs que dans la page :
// la conversation disparaît quand on ferme l'onglet.

/** Mêmes bornes que l'API (LimitesWouri). */
export const QUESTION_MAXIMUM = 500
export const HISTORIQUE_MAXIMUM = 6
export const MESSAGE_HISTORIQUE_MAXIMUM = 2000

export const ROLES = Object.freeze({ visiteur: 'visiteur', wouri: 'wouri' })
export const STATUTS = Object.freeze({ repondu: 'Repondu', quota: 'QuotaAtteint', pause: 'EnPause', indisponible: 'Indisponible' })

const CLE_VISITEUR = 'cbc-wouri-visiteur'
// v2 : les bulles d'accueil en verre (12/2026) ; nouvelle clé pour que les anciens visiteurs les voient une fois.
const CLE_AMORCE = 'cbc-wouri-accueil-v2'
const FORME_GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** L'identifiant du visiteur : tiré au hasard et gardé dans le navigateur (le compteur du jour en dépend). */
export function identifiantVisiteur(stockage, tirer) {
  try {
    const garde = stockage?.getItem(CLE_VISITEUR)
    if (garde && FORME_GUID.test(garde)) return garde
  } catch {
    // Stockage refusé : un identifiant pour cette page seulement.
  }
  const nouveau = tirer()
  try {
    stockage?.setItem(CLE_VISITEUR, nouveau)
  } catch {
    // idem
  }
  return nouveau
}

/** La petite phrase d'accueil au-dessus de la bulle : une seule fois, puis plus jamais. */
export function amorceAMontrer(stockage) {
  try {
    return stockage?.getItem(CLE_AMORCE) !== '1'
  } catch {
    return false
  }
}

export function marquerAmorceVue(stockage) {
  try {
    stockage?.setItem(CLE_AMORCE, '1')
  } catch {
    // stockage indisponible : l'amorce reviendra, sans gêne
  }
}

/** La question nettoyée, ou null si elle est vide ou trop longue. */
export function questionValide(texte) {
  const q = (texte ?? '').trim()
  return q && q.length <= QUESTION_MAXIMUM ? q : null
}

/**
 * Les derniers messages envoyés avec la question, pour garder le fil : seulement les vraies questions et les
 * vraies réponses (pas les messages « en pause », « revenez demain »…), coupés à la taille permise.
 */
export function historiquePourApi(messages) {
  return messages
    .filter((m) => m.role === ROLES.visiteur || (m.role === ROLES.wouri && m.statut === STATUTS.repondu))
    .slice(-HISTORIQUE_MAXIMUM)
    .map((m) => ({ role: m.role, texte: m.texte.slice(0, MESSAGE_HISTORIQUE_MAXIMUM) }))
}

/** Seuls les liens vers une page du site sont affichés (l'API filtre déjà ; on ne fait confiance à rien). */
export function liensSurs(liens) {
  return (liens ?? []).filter((l) => typeof l?.chemin === 'string' && /^\/(marche|debuter|methodes|titres\/[0-9a-f-]{36})$/i.test(l.chemin))
}

/** Les points du compteur : pleins pour les questions qui restent. */
export function pointsCompteur(restantes, parJour) {
  const total = Math.max(0, Math.min(parJour ?? 0, 20))
  return Array.from({ length: total }, (_, i) => i < Math.max(0, restantes ?? 0))
}
