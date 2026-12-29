// Ce que Wouri (dans le cadre du site) et son guide (dans la fiche d'un titre) doivent savoir l'un de l'autre.
// actif : l'administration a allumé Wouri. guide : une explication est à l'écran (la bulle se cache, même coin).
// invite : l'invitation de la fiche est à l'écran (la bulle « Demander à Wouri » la couvrirait).
// fiche : la fiche ouverte, { id, idees } ; Wouri répond alors sur ce titre.

let etat = { actif: false, guide: false, invite: false, fiche: null }
const abonnes = new Set()

export const lirePartage = () => etat

export function noterPartage(partie) {
  if (Object.keys(partie).every((cle) => Object.is(etat[cle], partie[cle]))) return
  etat = { ...etat, ...partie }
  abonnes.forEach((prevenir) => prevenir())
}

export function suivrePartage(prevenir) {
  abonnes.add(prevenir)
  return () => abonnes.delete(prevenir)
}

/** Demande l'ouverture du panneau de Wouri (depuis la dernière étape du guide). */
export const EVENEMENT_OUVRIR = 'cbc-wouri-ouvrir'
