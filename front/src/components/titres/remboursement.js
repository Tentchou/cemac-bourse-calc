// Comment une obligation rend le capital, pour la liste des titres. Fonction pure, testée.

/** { cle, n } : le texte à afficher (clé de traduction, nombre d'années ou de mois) ; null pour une action. */
export function libelleRemboursement({ modeRemboursement, differeMois }) {
  if (modeRemboursement === 'InFine') return { cle: 'remb.inFine' }
  if (modeRemboursement !== 'AmortissementConstant') return null
  if (!differeMois) return { cle: 'remb.sansDiffere' }
  if (differeMois % 12) return { cle: 'remb.differe.mois', n: differeMois }
  const n = differeMois / 12
  return n === 1 ? { cle: 'remb.differe.an' } : { cle: 'remb.differe.ans', n }
}
