// Logique de « Mon portefeuille », sans React : le stockage dans le navigateur, la valeur des lignes, le résumé.
// Rien n'est envoyé : le portefeuille vit dans le localStorage du visiteur. Les cours et les paiements viennent
// des lectures publiques déjà utilisées par le site (liste des titres, calendrier des paiements).

import { QUANTITE_MAXIMUM } from '../calendrier/calendrier.js'

/** Clé du portefeuille dans le navigateur. `v` : le format, pour pouvoir le faire évoluer sans casser l'ancien. */
export const CLE_PORTEFEUILLE = 'cbc-portefeuille'
const VERSION = 1

/** Bornes de saisie : un portefeuille de particulier, pas un fichier sans limite. */
export const LIGNES_MAXIMUM = 100
export const PRIX_MAXIMUM = 1_000_000_000

/** Une division peut dépasser la quantité permise à la saisie : la ligne reste lisible. */
const QUANTITE_LUE_MAXIMUM = QUANTITE_MAXIMUM * 1000
const DATE_ISO = /^\d{4}-\d{2}-\d{2}$/

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** Une ligne lue ou saisie, remise en forme ; null si elle n'est pas valable. */
export function ligneValide(brute) {
  const titreId = typeof brute?.titreId === 'string' ? brute.titreId.toLowerCase() : ''
  const quantite = Number(brute?.quantite)
  if (!UUID.test(titreId) || !Number.isInteger(quantite) || quantite < 1 || quantite > QUANTITE_LUE_MAXIMUM) return null
  const prix = Number(brute?.prix)
  const ligne = { titreId, quantite }
  if (brute?.prix != null && prix > 0 && prix <= PRIX_MAXIMUM) ligne.prix = prix
  if (typeof brute?.divisionVue === 'string' && DATE_ISO.test(brute.divisionVue)) ligne.divisionVue = brute.divisionVue
  return ligne
}

/** Les lignes enregistrées dans ce navigateur ; [] si rien, si le stockage est bloqué ou si le contenu est abîmé. */
export function lireLignes(stockage) {
  try {
    const brut = JSON.parse(stockage?.getItem(CLE_PORTEFEUILLE) ?? 'null')
    if (brut?.v !== VERSION || !Array.isArray(brut.lignes)) return []
    const vues = new Set()
    return brut.lignes
      .map(ligneValide)
      .filter((l) => l && !vues.has(l.titreId) && vues.add(l.titreId))
      .slice(0, LIGNES_MAXIMUM)
  } catch {
    return []
  }
}

/** Enregistre les lignes ; sans effet si le stockage est bloqué (le portefeuille vaut alors pour la visite). */
export function ecrireLignes(stockage, lignes) {
  try {
    if (lignes.length === 0) stockage?.removeItem(CLE_PORTEFEUILLE)
    else stockage?.setItem(CLE_PORTEFEUILLE, JSON.stringify({ v: VERSION, lignes }))
  } catch {
    /* stockage plein ou bloqué */
  }
}

/** Ajoute la ligne, ou remplace celle du même titre (un titre n'apparaît qu'une fois). */
export function enregistrerLigne(lignes, ligne) {
  const i = lignes.findIndex((l) => l.titreId === ligne.titreId)
  if (i < 0) return lignes.length >= LIGNES_MAXIMUM ? lignes : [...lignes, ligne]
  return lignes.map((l, j) => (j === i ? ligne : l))
}

export const retirerLigne = (lignes, titreId) => lignes.filter((l) => l.titreId !== titreId)

/** La date de la dernière division d'une action ; null s'il n'y en a pas. */
export const derniereDivision = (titre) => (titre?.fractionnements ?? []).reduce((max, f) => (max && max > f.dateEffet ? max : f.dateEffet), null)

/**
 * La division dont le visiteur n'a pas encore parlé pour cette ligne : { facteur, dateEffet }, ou null. Le site ne sait
 * pas si la quantité notée est d'avant ou d'après : il demande une fois, et la réponse est gardée (divisionVue).
 */
export function divisionADemander(titre, ligne) {
  const nouvelles = (titre?.fractionnements ?? []).filter((f) => !ligne.divisionVue || f.dateEffet > ligne.divisionVue)
  return nouvelles.length ? { facteur: nouvelles.reduce((p, f) => p * f.facteur, 1), dateEffet: derniereDivision(titre) } : null
}

/** La ligne après la réponse : mise à jour (oui), ou gardée telle quelle (elle comptait déjà les nouvelles actions). */
export function repondreDivision(ligne, { facteur, dateEffet }, oui) {
  if (!oui) return { ...ligne, divisionVue: dateEffet }
  const apres = { ...ligne, quantite: ligne.quantite * facteur, divisionVue: dateEffet }
  if (ligne.prix) apres.prix = Math.round((ligne.prix / facteur) * 1e4) / 1e4
  return apres
}

/** Ce que la page demande au calendrier : d'aujourd'hui à la veille du même jour dans un an. */
export function periodeSuivie(jour) {
  const [a, m, j] = jour.split('-').map(Number)
  const fin = new Date(Date.UTC(a + 1, m - 1, j - 1))
  return { du: jour, au: fin.toISOString().slice(0, 10) }
}

export const estObligation = (titre) => titre?.typeTitre === 'Obligation'

/**
 * Capital restant par titre aujourd'hui : celui d'avant le prochain paiement (toute obligation paie au moins
 * une fois par an, donc dans la période suivie). null si on ne le connaît pas : la valeur n'est alors pas affichée.
 */
export function capitalRestant(paiementsDuTitre, jour) {
  const prochain = paiementsDuTitre.find((p) => p.datePaiement >= jour)
  return prochain?.nominalDebutParTitre ?? null
}

/**
 * Valeur d'une ligne au dernier cours. Action : quantité × cours. Obligation : le cours est un % du capital restant
 * (même règle que le prix pied de coupon du site). null si le cours ou le capital manque.
 */
export function valeurLigne(titre, quantite, capital) {
  if (titre?.dernierCours == null) return null
  if (!estObligation(titre)) return quantite * titre.dernierCours
  return capital == null ? null : (quantite * titre.dernierCours * capital) / 100
}

/** Gain ou perte d'une action par rapport au prix noté ; null pour une obligation ou sans prix. */
export function gainLigne(titre, ligne) {
  if (estObligation(titre) || !ligne.prix || titre?.dernierCours == null) return null
  return ligne.quantite * (titre.dernierCours - ligne.prix)
}

/**
 * Tout ce que la page affiche, calculé en une fois.
 * titres : la liste publique ; paiements : le calendrier de la période suivie (montants pour un titre).
 * Une ligne dont le titre n'existe plus (radié) est gardée, signalée, et sort des totaux.
 */
export function calculerPortefeuille(lignes, titres, paiements, jour) {
  const parId = new Map(titres.map((t) => [t.id, t]))
  const paiementsParTitre = new Map()
  for (const p of paiements) {
    if (!paiementsParTitre.has(p.titreId)) paiementsParTitre.set(p.titreId, [])
    paiementsParTitre.get(p.titreId).push(p)
  }

  const details = lignes.map((ligne) => {
    const titre = parId.get(ligne.titreId) ?? null
    const aVenir = (paiementsParTitre.get(ligne.titreId) ?? []).filter((p) => p.datePaiement >= jour)
    const capital = estObligation(titre) ? capitalRestant(aVenir, jour) : null
    // Division sans réponse : la quantité est peut-être d'avant, aucune valeur n'est donnée plutôt qu'une fausse.
    const division = divisionADemander(titre, ligne)
    return {
      ligne,
      titre,
      capital,
      valeur: titre && !division ? valeurLigne(titre, ligne.quantite, capital) : null,
      gain: titre && !division ? gainLigne(titre, ligne) : null,
      division,
      paiements: estObligation(titre) ? aVenir.map((p) => ({ ...p, quantite: ligne.quantite, montant: p.totalParTitre * ligne.quantite })) : [],
    }
  })

  const somme = (liste, cle) => liste.reduce((s, d) => s + (d[cle] ?? 0), 0)
  const actions = details.filter((d) => d.titre && !estObligation(d.titre))
  const obligations = details.filter((d) => estObligation(d.titre))
  const paiementsATous = details
    .flatMap((d) => d.paiements)
    .sort((a, b) => a.datePaiement.localeCompare(b.datePaiement) || a.titre.localeCompare(b.titre))
  const avecPrix = actions.filter((d) => d.gain !== null)

  return {
    details,
    aRepondre: details.some((d) => d.division),
    total: somme(details, 'valeur'),
    totalActions: somme(actions, 'valeur'),
    totalObligations: somme(obligations, 'valeur'),
    paiements: paiementsATous,
    aRecevoir: paiementsATous.reduce((s, p) => s + p.montant, 0),
    gain: avecPrix.length ? somme(avecPrix, 'gain') : null,
    dateCours: titres.reduce((max, t) => (t.dateDernierCours && t.dateDernierCours > max ? t.dateDernierCours : max), ''),
  }
}

/** Le prix saisi : un nombre positif borné, ou null (champ vide ou invalide). */
export function prixSaisi(texte) {
  const n = Number(String(texte ?? '').replace(/[\s\u00a0\u202f]/g, '').replace(',', '.'))
  return Number.isFinite(n) && n > 0 && n <= PRIX_MAXIMUM ? n : null
}
