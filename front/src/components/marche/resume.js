// Le résumé d'une séance mis en mots : l'humeur, la phrase du jour, le montant total, le contenu de l'image à partager.
// Fonctions pures, testées dans resume.test.js.

/** baisse, hausse, mixte ou calme (aucun cours n'a changé). */
export function humeur(r) {
  if (!r?.mouvements?.length) return 'calme'
  if (r.baisses && !r.hausses) return 'baisse'
  if (r.hausses && !r.baisses) return 'hausse'
  return 'mixte'
}

/** Le montant total échangé ; null si l'une des deux parts n'est pas connue. */
export function montantTotal(r) {
  if (r?.montantActions == null || r?.montantObligations == null) return null
  return r.montantActions + r.montantObligations
}

const cleNombre = (prefixe, n) => `${prefixe}.${n === 0 ? '0' : n === 1 ? '1' : 'n'}`

/** « 1 titre échangé » / « 16 titres échangés ». */
export const titresEchanges = (t, n, nombre) => (n === 1 ? t('marche.echange.1') : t('marche.echange.n', { n: nombre(n, 0) }))

/** « 1 titre » / « 16 titres ». */
export const nombreDeTitres = (t, n, nombre) => t(n === 1 ? 'marche.titres.1' : 'marche.titres.n', { n: nombre(n, 0) })

/**
 * La phrase du jour, en mots simples : ce qui a bougé (le plus fréquent d'abord), puis ce qui a été échangé.
 * Ex. « 2 titres ont baissé, aucun n'a monté. 16 titres échangés pour 1 100 095 FCFA. »
 */
export function phraseDuJour(r, { t, nombre, montant }) {
  let debut
  if (!r.mouvements.length) debut = t('marche.phrase.calme')
  else {
    const baisse = t(cleNombre('marche.phrase.baisse', r.baisses), { n: r.baisses })
    const hausse = t(cleNombre('marche.phrase.hausse', r.hausses), { n: r.hausses })
    debut = `${r.baisses >= r.hausses ? `${baisse}, ${hausse}` : `${hausse}, ${baisse}`}.`
  }
  const total = montantTotal(r)
  const titres = nombreDeTitres(t, r.volumeTotal, nombre)
  const fin = !r.volumeTotal
    ? t('marche.phrase.rienEchange')
    : total == null
      ? t('marche.phrase.echangesSansMontant', { titres })
      : t('marche.phrase.echanges', { titres, montant: montant(total, 0) })
  const divisions = (r.divisions ?? []).map((d) => ` ${t('marche.phrase.division', { nom: d.nom, facteur: d.facteur })}`).join('')
  const phrase = `${debut} ${fin}${divisions}`
  return phrase.charAt(0).toUpperCase() + phrase.slice(1)
}

/** Le prix affiché d'un titre : en FCFA pour une action, en % du nominal pour une obligation. */
export const prix = (typeTitre, valeur, { montant, pourcent }) => (typeTitre === 'Obligation' ? pourcent(valeur, 2) : montant(valeur, 0))

/**
 * Le contenu de l'image carrée à partager : titre (l'humeur), date, indice, les 4 plus fortes variations,
 * puis le volume et le montant échangés. Les textes sont déjà traduits et mis en forme.
 */
export function contenuImage(r, preferences) {
  const { t, nombre, montant, pourcent, dateLongue } = preferences
  const signe = (v) => (v > 0 ? '+' : v < 0 ? '−' : '')
  const h = humeur(r)
  const total = montantTotal(r)
  return {
    titre: t(`marche.humeur.${h}`),
    date: dateLongue(r.dateSeance),
    indice: r.indice == null ? null : { valeur: nombre(r.indice, 2), variation: r.variationIndice == null ? '' : `${signe(r.variationIndice)}${pourcent(Math.abs(r.variationIndice), 2)}`, sens: Math.sign(r.variationIndice ?? 0) },
    lignes: r.mouvements.slice(0, 4).map((m) => ({ nom: m.nom, texte: `${signe(m.variation)}${pourcent(Math.abs(m.variation), 2)}`, sens: Math.sign(m.variation) })),
    echanges: r.volumeTotal ? { texte: titresEchanges(t, r.volumeTotal, nombre), montant: total == null ? '' : montant(total, 0) } : null,
    marche: t('marche.image.marche'),
    mention: t('marche.image.mention'),
    site: 'cemac-bourse-calc.pages.dev',
  }
}
