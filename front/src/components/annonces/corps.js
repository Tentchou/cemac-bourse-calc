// La suite d'une annonce : du texte simple, découpé en blocs que la page met en forme. Aucune balise HTML n'est lue.
// Une ligne « ## » ouvre un intertitre, « - » une liste, « | a | b | » un tableau (la première ligne est son en-tête),
// « [image 2] » place une image. Dans une phrase : « **gras** » et les adresses https://.
// Fonctions pures, testées dans corps.test.js.

const TITRE = /^##+\s+(.+)$/
const PUCE = /^[-•]\s+(.+)$/
const IMAGE = /^\[image\s+(\d)\]$/i
const TRAIT = /^[\s|:-]+$/

const cellules = (ligne) => ligne.replace(/^\|/, '').replace(/\|$/, '').split('|').map((c) => c.trim())

/** Le texte en blocs : { type: 'titre' | 'paragraphe' | 'liste' | 'tableau' | 'image', … }. */
export function decouperCorps(texte) {
  const blocs = []
  let ouvert = null // le bloc que la ligne suivante peut prolonger
  const ajouter = (bloc, prolongeable = false) => {
    blocs.push(bloc)
    ouvert = prolongeable ? bloc : null
  }
  for (const brute of (texte ?? '').split(/\r?\n/)) {
    const ligne = brute.trim()
    if (!ligne) {
      ouvert = null
      continue
    }
    const titre = TITRE.exec(ligne)
    const puce = PUCE.exec(ligne)
    const image = IMAGE.exec(ligne)
    if (titre) ajouter({ type: 'titre', texte: titre[1] })
    else if (image) ajouter({ type: 'image', numero: Number(image[1]) })
    else if (ligne.startsWith('|')) {
      if (ouvert?.type !== 'tableau') ajouter({ type: 'tableau', entete: cellules(ligne), lignes: [] }, true)
      else if (!TRAIT.test(ligne)) ouvert.lignes.push(cellules(ligne))
    } else if (puce) {
      if (ouvert?.type === 'liste') ouvert.points.push(puce[1])
      else ajouter({ type: 'liste', points: [puce[1]] }, true)
    } else if (ouvert?.type === 'paragraphe') ouvert.texte += `\n${ligne}`
    else ajouter({ type: 'paragraphe', texte: ligne }, true)
  }
  return blocs
}

/** Une phrase en morceaux : { texte, gras?, lien? }. */
export function decouperPhrase(texte) {
  return texte
    .split(/(\*\*[^*]+\*\*|https?:\/\/[^\s<>"]+)/)
    .filter(Boolean)
    .flatMap((m) => {
      if (/^\*\*[^*]+\*\*$/.test(m)) return [{ texte: m.slice(2, -2), gras: true }]
      if (!/^https?:\/\//.test(m)) return [{ texte: m }]
      // Le point ou la parenthèse qui finit la phrase n'est pas dans l'adresse.
      const lien = m.replace(/[.,;:!?)]+$/, '')
      return [{ texte: lien.replace(/^https?:\/\/(www\.)?/, '').replace(/\/$/, ''), lien }, ...(lien.length < m.length ? [{ texte: m.slice(lien.length) }] : [])]
    })
}

/** Les numéros (à partir de 1) des images déjà placées dans le texte. */
export const imagesPlacees = (blocs) => new Set(blocs.filter((b) => b.type === 'image').map((b) => b.numero))

const MOTS_PAR_MINUTE = 200

/** Le temps de lecture en minutes ; 0 pour un texte lu en moins de deux minutes (on ne le dit pas). */
export function minutesLecture(texte) {
  const minutes = Math.round((texte ?? '').split(/\s+/).length / MOTS_PAR_MINUTE)
  return minutes >= 2 ? minutes : 0
}
