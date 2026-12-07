// Le PDF de la simulation, fait dans le navigateur : rien n'est envoyé ni gardé sur le serveur.
// Noir et gris (lisible imprimé), filigrane « CEMAC Bourse Calc » sur chaque page, mention éducative
// en haut et en pied de page. jsPDF n'est chargé qu'au clic (import dynamique).
import { lignesBilan, lignesFlux, lignesOperation } from './simulation.js'

const MARGE = 18
const LARGEUR = 210
const HAUTEUR = 297
const BAS_CONTENU = HAUTEUR - 30
const NOM_APPLICATION = 'CEMAC Bourse Calc'

/**
 * Les polices standard du PDF ne connaissent pas certains signes : on les remplace par leur équivalent simple.
 * Espaces fines (U+202F) → espace insécable, moins typographique → tiret, flèche → « > ».
 */
export function textePdf(texte) {
  return String(texte).replace(/ /g, ' ').replace(/−/g, '-').replace(/→/g, '>')
}

/** Nom de fichier sûr : « simulation-ecmr-6-25-2023-2028-2026-12-07.pdf ». */
export function nomFichier(nomTitre, jour) {
  const simple = nomTitre
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '')
    .slice(0, 60)
  return `simulation-${simple || 'obligation'}-${jour}.pdf`
}

function filigrane(doc) {
  doc.saveGraphicsState()
  doc.setFont('helvetica', 'bold')
  doc.setFontSize(54)
  doc.setTextColor(236)
  doc.text(NOM_APPLICATION, LARGEUR / 2, HAUTEUR / 2, { align: 'center', angle: 35 })
  doc.restoreGraphicsState()
}

/** Télécharge le PDF de la simulation (voir construirePdfSimulation). */
export async function telechargerPdfSimulation(sim, nomTitre, p, jour) {
  const doc = await construirePdfSimulation(sim, nomTitre, p, jour)
  doc.save(nomFichier(nomTitre, jour))
}

/**
 * Construit le document jsPDF de la simulation.
 * @param {object} sim la réponse de l'API
 * @param {string} nomTitre
 * @param {object} p usePreferences() : t, montant, pourcent, nombre, date, dateLongue
 * @param {string} jour date du calcul (AAAA-MM-JJ)
 */
export async function construirePdfSimulation(sim, nomTitre, p, jour) {
  const { jsPDF } = await import('jspdf')
  const doc = new jsPDF({ unit: 'mm', format: 'a4' })
  const { t } = p
  let y = MARGE

  const nouvellePage = () => {
    doc.addPage()
    filigrane(doc)
    y = MARGE
  }
  const place = (hauteur) => {
    if (y + hauteur > BAS_CONTENU) nouvellePage()
  }
  const texte = (valeur, x, options) => doc.text(textePdf(valeur), x, y, options)

  filigrane(doc)
  doc.setTextColor(17)

  doc.setFont('helvetica', 'bold')
  doc.setFontSize(16)
  texte(t('sim.pdf.titre'), MARGE)
  y += 7
  doc.setFont('helvetica', 'normal')
  doc.setFontSize(10)
  doc.setTextColor(80)
  doc.splitTextToSize(textePdf(nomTitre), LARGEUR - 2 * MARGE).forEach((ligne) => {
    doc.text(ligne, MARGE, y)
    y += 5
  })
  texte(t('sim.pdf.genere', { date: p.date(jour) }), MARGE)
  y += 6

  // Bandeau éducatif, encadré.
  doc.setTextColor(17)
  doc.setFont('helvetica', 'bold')
  const bandeau = doc.splitTextToSize(textePdf(t('sim.pdf.bandeau')), LARGEUR - 2 * MARGE - 8)
  const hauteurBandeau = bandeau.length * 5 + 5
  doc.setDrawColor(120)
  doc.rect(MARGE, y, LARGEUR - 2 * MARGE, hauteurBandeau)
  bandeau.forEach((ligne, i) => doc.text(ligne, MARGE + 4, y + 6 + i * 5))
  y += hauteurBandeau + 8

  const bloc = (titre, sousTitre, lignes) => {
    place(14)
    doc.setFont('helvetica', 'bold')
    doc.setFontSize(12)
    doc.setTextColor(17)
    texte(titre, MARGE)
    y += 5
    if (sousTitre) {
      doc.setFont('helvetica', 'normal')
      doc.setFontSize(9)
      doc.setTextColor(90)
      texte(sousTitre, MARGE)
      y += 5
    }
    doc.setFontSize(10)
    for (const l of lignes) {
      place(7)
      const dont = l.type === 'dont'
      const fort = l.type === 'total' || l.type === 'sous-total'
      doc.setFont('helvetica', fort ? 'bold' : 'normal')
      doc.setTextColor(dont ? 100 : 17)
      texte(dont ? `   ${l.libelle}` : l.libelle, MARGE)
      texte(l.valeur, LARGEUR - MARGE, { align: 'right' })
      y += 1.8
      doc.setDrawColor(l.type === 'total' ? 60 : 215)
      doc.line(MARGE, y, LARGEUR - MARGE, y)
      y += 4.4
    }
    y += 5
  }

  const dates = (o) => t('sim.reglement', { nego: p.date(o.dateNegociation), regl: p.date(o.dateReglement) })
  bloc(t('sim.resAchat'), dates(sim.achat), lignesOperation(sim.achat, 'achat', sim, p))
  bloc(t('sim.pendant'), null, lignesFlux(sim, p))
  if (sim.vente) bloc(t('sim.resVente'), dates(sim.vente), lignesOperation(sim.vente, 'vente', sim, p))
  else bloc(t('sim.resGarde'), t('sim.garde.info', { date: p.date(sim.dateFin) }), [])
  bloc(
    t('sim.bilan'),
    null,
    lignesBilan(sim, p).map((l) => ({ libelle: l.detail ? `${l.libelle} (${l.detail})` : l.libelle, valeur: l.valeur, type: l.cle === 'gain' ? 'total' : undefined })),
  )

  // Pied de page sur chaque page : rappel éducatif, source des taux, numéro de page.
  const pages = doc.getNumberOfPages()
  for (let i = 1; i <= pages; i++) {
    doc.setPage(i)
    doc.setDrawColor(150)
    doc.line(MARGE, HAUTEUR - 22, LARGEUR - MARGE, HAUTEUR - 22)
    doc.setFont('helvetica', 'normal')
    doc.setFontSize(8)
    doc.setTextColor(70)
    const pied = doc.splitTextToSize(textePdf(`${t('sim.pdf.pied')} ${t('sim.pdf.source')}`), LARGEUR - 2 * MARGE - 14)
    pied.forEach((ligne, k) => doc.text(ligne, MARGE, HAUTEUR - 17 + k * 3.6))
    doc.text(`${i} / ${pages}`, LARGEUR - MARGE, HAUTEUR - 17, { align: 'right' })
  }

  return doc
}
