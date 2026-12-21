// La visite guidée de l'accueil : 3 bulles, montrées une seule fois. Le choix (vue ou passée) est gardé dans le
// stockage local du navigateur, jamais envoyé : aucun cookie de suivi.

export const CLE_VISITE = 'cbc-visite-vue'
export const EVENEMENT_VISITE = 'cbc-visite'

/**
 * Signale à la page que la visite est ouverte ou fermée (Wouri attend sa fin pour montrer sa bulle) : un attribut
 * sur <html>, lisible à tout moment, et un évènement pour ceux qui attendent le changement.
 */
export function signalerVisite(ouverte, page = globalThis.document) {
  if (!page) return
  if (ouverte) page.documentElement.dataset.visite = 'ouverte'
  else delete page.documentElement.dataset.visite
  page.dispatchEvent(new Event(EVENEMENT_VISITE))
}

/** Vrai pendant que la visite guidée est à l'écran. */
export const visiteOuverte = (page = globalThis.document) => page?.documentElement.dataset.visite === 'ouverte'

/** Les étapes : le texte et l'élément de la page à montrer. */
export const ETAPES_VISITE = [
  { cle: 'visite.1', cible: '[data-visite="debuter"]' },
  { cle: 'visite.2', cible: '[data-visite="recherche"]' },
  { cle: 'visite.3', cible: '#liste' },
]

/** Vrai si la visite reste à montrer (jamais vue, et le stockage est lisible). */
export function visiteAMontrer(stockage) {
  try {
    return stockage.getItem(CLE_VISITE) !== '1'
  } catch {
    return false // stockage bloqué : on ne montre rien plutôt que de la remontrer à chaque visite
  }
}

export function marquerVisiteVue(stockage) {
  try {
    stockage.setItem(CLE_VISITE, '1')
  } catch {
    /* stockage indisponible : rien à faire */
  }
}

/** Relance la visite depuis « Je débute » : efface le choix ; l'accueil la montre à son ouverture. */
export function relancerVisite(stockage) {
  try {
    stockage.removeItem(CLE_VISITE)
  } catch {
    /* stockage indisponible */
  }
}
