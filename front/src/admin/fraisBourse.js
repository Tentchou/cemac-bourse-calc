// Rubrique « Frais de bourse » : les six taux de la simulation, leur saisie, leur contrôle et l'exemple
// sur 1 000 000 FCFA. Logique pure, testée dans fraisBourse.test.js. Mêmes bornes que le validateur de l'API.

/** Les six taux, dans l'ordre de l'écran : champ de la commande, clé en base, borne haute en %. */
export const CHAMPS_FRAIS = [
  { champ: 'commissionSdb', cle: 'TAUX_COMMISSION_SDB', max: 5, carte: 'sdb' },
  { champ: 'commissionSdbMaximum', cle: 'TAUX_COMMISSION_SDB_MAXIMUM', max: 5, carte: 'sdb' },
  { champ: 'tvaSurSdb', cle: 'TAUX_TVA_COMMISSION_SDB', max: 50, carte: 'sdb' },
  { champ: 'commissionBvmac', cle: 'TAUX_COMMISSION_BVMAC', max: 5, carte: 'marche' },
  { champ: 'partCosumaf', cle: 'PART_RETROCESSION_COSUMAF', max: 100, carte: 'marche' },
  { champ: 'commissionBrVente', cle: 'TAUX_COMMISSION_BR_VENTE', max: 5, carte: 'marche' },
]

export const MONTANT_EXEMPLE = 1_000_000

/** Un taux en texte saisissable : « 10 », « 0,30 », « 0,125 » (deux décimales au moins s'il n'est pas entier). */
export function tauxEnTexte(valeur, langue) {
  if (valeur === null || valeur === undefined) return ''
  const n = Number(valeur)
  const texte = Number.isInteger(n) ? String(n) : n.toFixed(4).replace(/0{1,2}$/, '')
  return langue === 'fr' ? texte.replace('.', ',') : texte
}

/** La saisie de départ, depuis la liste de l'API (un taux absent de la base donne un champ vide). */
export function saisieDepuis(liste, langue) {
  return Object.fromEntries(CHAMPS_FRAIS.map(({ champ, cle }) => [champ, tauxEnTexte(liste.find((l) => l.cle === cle)?.valeur, langue)]))
}

/** Un taux saisi : nombre positif, 4 décimales au plus ; null sinon. */
function lireTaux(texte) {
  const propre = String(texte ?? '').replace(/[\s  ]/g, '').replace(',', '.')
  return /^\d+(\.\d{1,4})?$/.test(propre) ? Number(propre) : null
}

/** La commission SDB proposée dépasse-t-elle son plafond ? (contrôle affiché pendant la saisie) */
export function depassePlafond(saisie) {
  const sdb = lireTaux(saisie.commissionSdb)
  const max = lireTaux(saisie.commissionSdbMaximum)
  return sdb !== null && max !== null && sdb > max
}

/**
 * Vérifie la saisie ; rend { commande } (corps du PUT) ou { erreurs } par champ :
 * 'vide', 'borne' (hors de 0..max ou plus de 4 décimales) ou 'plafond' (SDB au-dessus du plafond).
 */
export function verifierFrais(saisie) {
  const erreurs = {}
  const commande = {}
  for (const { champ, max } of CHAMPS_FRAIS) {
    const texte = String(saisie[champ] ?? '').trim()
    const valeur = lireTaux(texte)
    if (texte === '') erreurs[champ] = 'vide'
    else if (valeur === null || valeur > max) erreurs[champ] = 'borne'
    else commande[champ] = valeur
  }
  if (!erreurs.commissionSdb && !erreurs.commissionSdbMaximum && commande.commissionSdb > commande.commissionSdbMaximum) erreurs.commissionSdb = 'plafond'
  return Object.keys(erreurs).length ? { erreurs } : { commande }
}

/** Arrondi au franc, comme l'API (0,5 s'arrondit en s'éloignant de zéro ; les montants sont positifs). */
const auFranc = (v) => Math.round(v)

/** Les frais d'un achat et d'une revente de 1 000 000 FCFA avec les taux saisis (un taux illisible compte 0). */
export function exempleFrais(saisie, brut = MONTANT_EXEMPLE) {
  const taux = (champ) => lireTaux(saisie[champ]) ?? 0
  const sdb = auFranc((brut * taux('commissionSdb')) / 100)
  const tva = auFranc((sdb * taux('tvaSurSdb')) / 100)
  const bvmac = auFranc((brut * taux('commissionBvmac')) / 100)
  const cosumaf = auFranc((bvmac * taux('partCosumaf')) / 100)
  const br = auFranc((brut * taux('commissionBrVente')) / 100)
  return { sdb, tva, bvmac, cosumaf, br, achat: sdb + tva + bvmac, vente: sdb + tva + bvmac + br }
}

/** La dernière modification parmi les taux : { le, par } ou null si aucun n'a jamais été modifié. */
export function derniereModification(liste) {
  const modifies = liste.filter((l) => l.modifieLe)
  if (!modifies.length) return null
  const dernier = modifies.reduce((a, b) => (new Date(b.modifieLe) > new Date(a.modifieLe) ? b : a))
  return { le: dernier.modifieLe, par: dernier.modifiePar ?? null }
}
