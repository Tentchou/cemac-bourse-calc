// Installer le site comme une application, sur téléphone. Android donne un évènement qui ouvre sa propre
// fenêtre d'installation ; l'iPhone n'a pas de bouton direct, on montre les gestes. Rien n'est envoyé.
// Logique pure (testée dans installation.test.js) ; la fenêtre du navigateur est injectée.

export const CLE_VISITES = 'cbc-visites'
export const CLE_FERMEE = 'cbc-installation-fermee'
const CLE_EN_COURS = 'cbc-visite-en-cours'
/** La carte de l'accueil attend cette visite : à la première, la visite guidée suffit. */
export const VISITE_MINIMUM = 2

const RIEN = { mode: null, carte: false }

/** 'android', 'iphone' ou null (ordinateur, tablette, page ouverte dans une autre application). */
export function telephone(agent = '') {
  if (/FBAN|FBAV|Instagram|musical_ly|BytedanceWebview/i.test(agent)) return null
  if (/iPhone|iPod/i.test(agent)) return 'iphone'
  return /Android.*Mobile/i.test(agent) ? 'android' : null
}

/** Le numéro de cette visite : compté une fois par onglet. 0 si le stockage est bloqué. */
export function compterVisite(local, session) {
  try {
    const vues = Number(local.getItem(CLE_VISITES)) || 0
    if (session.getItem(CLE_EN_COURS) === '1') return vues
    session.setItem(CLE_EN_COURS, '1')
    const visite = Math.min(vues + 1, VISITE_MINIMUM)
    local.setItem(CLE_VISITES, String(visite))
    return visite
  } catch {
    return 0
  }
}

function stockage(fenetre, nom) {
  try {
    return fenetre[nom]
  } catch {
    return null
  }
}

/**
 * L'état de l'installation. mode : 'android' (bouton direct), 'iphone' (gestes à montrer) ou null (rien à
 * proposer). carte : la carte de l'accueil est à montrer.
 */
export function creerInstallation(fenetre) {
  const local = stockage(fenetre, 'localStorage')
  const appareil = telephone(fenetre.navigator?.userAgent)
  const installee = fenetre.navigator?.standalone === true || fenetre.matchMedia?.('(display-mode: standalone)').matches === true
  const visite = compterVisite(local, stockage(fenetre, 'sessionStorage'))
  const abonnes = new Set()
  let demande = null
  let etat = RIEN

  const fermee = () => {
    try {
      return local.getItem(CLE_FERMEE) === '1'
    } catch {
      return true // stockage bloqué : pas de carte plutôt qu'une carte qui revient toujours
    }
  }
  const changer = (mode) => {
    etat = mode ? { mode, carte: visite >= VISITE_MINIMUM && !fermee() } : RIEN
    abonnes.forEach((f) => f())
  }

  if (!installee && appareil === 'iphone') changer('iphone')
  if (!installee && appareil === 'android') {
    fenetre.addEventListener('beforeinstallprompt', (e) => {
      e.preventDefault() // notre carte remplace le bandeau du navigateur
      demande = e
      changer('android')
    })
    fenetre.addEventListener('appinstalled', () => changer(null))
  }

  return {
    lire: () => etat,
    abonner(f) {
      abonnes.add(f)
      return () => abonnes.delete(f)
    },
    /** Android : ouvre la fenêtre d'installation du téléphone. La demande ne sert qu'une fois. */
    async installer() {
      const e = demande
      if (!e) return
      demande = null
      changer(null)
      await e.prompt()
    },
    /** La croix : la carte ne revient plus ; l'entrée du menu reste. */
    fermerCarte() {
      try {
        local.setItem(CLE_FERMEE, '1')
      } catch {
        /* stockage indisponible */
      }
      etat = { ...etat, carte: false }
      abonnes.forEach((f) => f())
    },
  }
}
