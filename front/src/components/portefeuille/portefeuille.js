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

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** Une ligne lue ou saisie, remise en forme ; null si elle n'est pas valable. */
export function ligneValide(brute) {
  const titreId = typeof brute?.titreId === 'string' ? brute.titreId.toLowerCase() : ''
  const quantite = Number(brute?.quantite)
  if (!UUID.test(titreId) || !Number.isInteger(quantite) || quantite < 1 || quantite > QUANTITE_MAXIMUM) return null
  const prix = Number(brute?.prix)
  return brute?.prix != null && prix > 0 && prix <= PRIX_MAXIMUM ? { titreId, quantite, prix } : { titreId, quantite }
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
    return {
      ligne,
      titre,
      capital,
      valeur: titre ? valeurLigne(titre, ligne.quantite, capital) : null,
      gain: titre ? gainLigne(titre, ligne) : null,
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
