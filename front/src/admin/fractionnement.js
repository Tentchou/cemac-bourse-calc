// La division d'une action, dans l'administration : contrôle de la saisie et aperçu avant / après. Fonctions pures, testées.

import { lireNombreSaisi } from '../i18n/format.js'

/** Mêmes bornes que l'API. */
export const FACTEUR_MIN = 2
export const FACTEUR_MAX = 1000

/** Le facteur saisi, ou null s'il n'est pas un entier permis. */
export function facteurSaisi(texte) {
  const n = lireNombreSaisi(texte ?? '')
  return Number.isInteger(n) && n >= FACTEUR_MIN && n <= FACTEUR_MAX ? n : null
}

/** Rend { commande } prête à envoyer, ou { erreurs } (une clé de texte par champ). */
export function verifierFractionnement(saisie) {
  const erreurs = {}
  const facteur = facteurSaisi(saisie.facteur)
  const lienAvis = (saisie.lienAvis ?? '').trim()
  if (!saisie.titreId) erreurs.titreId = 'admin.division.err.titre'
  if (!facteur) erreurs.facteur = 'admin.division.err.facteur'
  if (!saisie.dateEffet) erreurs.dateEffet = 'admin.division.err.date'
  if (!/^https?:\/\/[^\s.]+\.\S+$/i.test(lienAvis)) erreurs.lienAvis = 'admin.division.err.lien'
  return Object.keys(erreurs).length ? { erreurs } : { commande: { titreId: saisie.titreId, facteur, dateEffet: saisie.dateEffet, lienAvis } }
}

/** Avant / après, à partir de la fiche publique du titre. Un chiffre inconnu n'a pas de ligne. */
export function apercuFractionnement(fiche, facteur) {
  if (!fiche?.action || !facteur) return []
  const dividende = fiche.action.dividendes?.[0]
  return [
    fiche.nominal != null && { cle: 'nominal', avant: fiche.nominal, apres: fiche.nominal / facteur },
    { cle: 'nombre', avant: fiche.action.nombreTitres, apres: fiche.action.nombreTitres * facteur, titres: true },
    fiche.dernierCours != null && { cle: 'cours', avant: fiche.dernierCours, apres: fiche.dernierCours / facteur, environ: true },
    dividende && { cle: 'dividende', exercice: dividende.exercice, avant: dividende.brut, apres: dividende.brut / facteur },
  ].filter(Boolean)
}
