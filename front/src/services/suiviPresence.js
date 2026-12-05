// Compteur « en ligne » de l'accueil : chaque onglet du site public prévient l'API toutes les 60 s
// (seulement quand il est visible) et garde le nombre reçu. Petit magasin observable, lu par React
// avec useSyncExternalStore. L'identifiant est tiré au hasard et vit dans sessionStorage : il est
// oublié à la fermeture de l'onglet. Ni cookie, ni donnée personnelle.

export const INTERVALLE_PRESENCE = 60_000
const CLE_STOCKAGE = 'cbc-presence'

/** L'identifiant de l'onglet : le même pendant toute sa vie, nouveau sinon. */
export function identifiantOnglet(stockage, tirer) {
  try {
    const garde = stockage?.getItem(CLE_STOCKAGE)
    if (garde) return garde
  } catch {
    // Stockage refusé (navigation privée stricte) : un identifiant pour cette page seulement.
  }
  const nouveau = tirer()
  try {
    stockage?.setItem(CLE_STOCKAGE, nouveau)
  } catch {
    // idem
  }
  return nouveau
}

/**
 * @param {{ envoyer: (id: string) => Promise<number>, page: Document, horloge?: typeof globalThis,
 *   stockage?: Storage, tirer?: () => string }} dependances
 */
export function creerSuiviPresence({ envoyer, page, horloge = globalThis, stockage, tirer }) {
  let nombre = null
  let utilisateurs = 0
  let minuterie = null
  let id = null
  const abonnes = new Set()

  const changer = (valeur) => {
    if (valeur === nombre) return
    nombre = valeur
    abonnes.forEach((f) => f())
  }

  const signaler = async () => {
    if (page.visibilityState !== 'visible') return
    try {
      const n = await envoyer(id)
      changer(Number.isInteger(n) && n > 0 ? n : null)
    } catch {
      changer(null) // API absente ou en panne : le compteur se cache, sans message.
    }
  }

  const surVisibilite = () => {
    if (page.visibilityState === 'visible') signaler()
  }

  return {
    lire: () => nombre,
    abonner(f) {
      abonnes.add(f)
      return () => abonnes.delete(f)
    },
    /** Démarre le signal (une seule fois, même appelé par plusieurs écrans). Rend la fonction d'arrêt. */
    demarrer() {
      utilisateurs += 1
      if (utilisateurs === 1) {
        id ??= identifiantOnglet(stockage, tirer)
        page.addEventListener('visibilitychange', surVisibilite)
        minuterie = horloge.setInterval(signaler, INTERVALLE_PRESENCE)
        signaler()
      }
      return () => {
        utilisateurs -= 1
        if (utilisateurs > 0) return
        horloge.clearInterval(minuterie)
        minuterie = null
        page.removeEventListener('visibilitychange', surVisibilite)
      }
    },
  }
}
