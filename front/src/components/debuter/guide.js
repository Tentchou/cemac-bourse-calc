// Les chiffres réels du guide du débutant : l'action la moins chère et les frais à l'achat.
// Fonctions pures, testées dans guide.test.js.

/** L'action cotée la moins chère (dernier cours connu) ; null s'il n'y en a pas. */
export function actionLaMoinsChere(titres) {
  return (titres ?? [])
    .filter((x) => x.typeTitre === 'Action' && x.dernierCours > 0)
    .reduce((min, x) => (min && min.dernierCours <= x.dernierCours ? min : x), null)
}

/** La valeur nominale la plus courante des obligations cotées ; null s'il n'y en a pas. */
export function nominalCourant(titres) {
  const comptes = new Map()
  for (const x of titres ?? []) if (x.typeTitre === 'Obligation' && x.nominal > 0) comptes.set(x.nominal, (comptes.get(x.nominal) ?? 0) + 1)
  return [...comptes].sort((a, b) => b[1] - a[1] || a[0] - b[0])[0]?.[0] ?? null
}

const auFranc = (v) => Math.round(v)

/**
 * Les frais d'un achat de `montant` FCFA, comme la simulation : commission de la société de bourse, sa TVA, et la
 * commission BVMAC, chacune arrondie au franc. taux : le total en % du montant.
 */
export function fraisAchat(frais, montant) {
  if (!frais) return null
  const sdb = auFranc((montant * frais.commissionSdb) / 100)
  const tva = auFranc((sdb * frais.tvaSurSdb) / 100)
  const bvmac = auFranc((montant * frais.commissionBvmac) / 100)
  const total = sdb + tva + bvmac
  return { sdb, tva, bvmac, total, taux: (total / montant) * 100 }
}

/** Les mots du lexique qui contiennent la recherche (mot ou définition, sans tenir compte des accents ni de la casse). */
export function filtrerLexique(lexique, recherche) {
  const simple = (s) => s.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase()
  const cherche = simple(recherche.trim())
  return cherche ? lexique.filter(([mot, definition]) => simple(`${mot} ${definition}`).includes(cherche)) : lexique
}
