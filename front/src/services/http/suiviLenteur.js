// Repère un chargement qui dure : l'hébergeur gratuit de l'API la met en veille après 15 minutes
// sans visite, et son réveil prend jusqu'à une minute. Au-delà de `delai` ms de chargement sans
// interruption, l'écran prévient le visiteur au lieu de le laisser devant une page qui tourne.
// Logique pure (testée dans suiviLenteur.test.js) ; les minuteries sont injectables.

/** Au-delà de ce délai de chargement continu, le message « le service démarre » apparaît. */
export const DELAI_AVANT_AVIS = 3_000

/**
 * @param {{ lire: () => number, abonner: (f: () => void) => () => void }} suivi le nombre de requêtes en cours
 * @param {number} delai en millisecondes
 * @param {{ setTimeout: typeof setTimeout, clearTimeout: typeof clearTimeout }} [horloge]
 * @returns {{ lire: () => boolean, abonner: (f: () => void) => () => void }} vrai tant que le chargement dure
 */
export function creerSuiviLenteur(suivi, delai, horloge = globalThis) {
  let lent = false
  let minuterie = null
  const abonnes = new Set()
  const changer = (valeur) => {
    if (lent === valeur) return
    lent = valeur
    abonnes.forEach((f) => f())
  }

  const observer = () => {
    if (suivi.lire() > 0) {
      if (minuterie === null && !lent) minuterie = horloge.setTimeout(() => {
        minuterie = null
        changer(true)
      }, delai)
      return
    }
    if (minuterie !== null) horloge.clearTimeout(minuterie)
    minuterie = null
    changer(false)
  }

  suivi.abonner(observer)
  observer()

  return {
    lire: () => lent,
    abonner(f) {
      abonnes.add(f)
      return () => abonnes.delete(f)
    },
  }
}
