// L'image carrée (1080 × 1080) du résumé d'une séance, dessinée dans un canvas, puis partagée par le menu du
// téléphone (TikTok, WhatsApp, Facebook…) ou, à défaut, enregistrée. Fond bleu nuit de la charte, texte clair.

const TAILLE = 1080
const MARGE = 72
export const COULEURS = { fond: '#14213d', carte: '#1f2e52', bordure: '#2e3f66', texte: '#f7f5ef', texte2: '#bfd0ea', hausse: '#4ade80', baisse: '#ff8a80', neutre: '#bfd0ea' }
const ton = (sens) => (sens > 0 ? COULEURS.hausse : sens < 0 ? COULEURS.baisse : COULEURS.neutre)
const fleche = (sens) => (sens > 0 ? '▲ ' : sens < 0 ? '▼ ' : '')

export function texte(ctx, valeur, x, y, { taille, poids = 400, couleur = COULEURS.texte, aligne = 'left', police }) {
  ctx.font = `${poids} ${taille}px ${police}`
  ctx.fillStyle = couleur
  ctx.textAlign = aligne
  ctx.fillText(valeur, x, y)
}

/** Coupe un nom trop long pour la place disponible (« … »). */
function ajuster(ctx, valeur, largeur) {
  if (ctx.measureText(valeur).width <= largeur) return valeur
  let court = valeur
  while (court.length > 1 && ctx.measureText(`${court}…`).width > largeur) court = court.slice(0, -1)
  return `${court}…`
}

/** Dessine l'image à partir du contenu de contenuImage() et la rend en PNG. */
export async function dessinerImage(contenu) {
  await document.fonts?.ready
  const police = getComputedStyle(document.body).fontFamily || 'system-ui, sans-serif'
  const canvas = document.createElement('canvas')
  canvas.width = TAILLE
  canvas.height = TAILLE
  const ctx = canvas.getContext('2d')
  const droite = TAILLE - MARGE

  ctx.fillStyle = COULEURS.fond
  ctx.fillRect(0, 0, TAILLE, TAILLE)

  texte(ctx, 'CEMAC Bourse Calc', MARGE, 112, { taille: 34, poids: 800, police })
  texte(ctx, contenu.marche, droite, 112, { taille: 30, couleur: COULEURS.texte2, aligne: 'right', police })
  texte(ctx, contenu.titre, MARGE, 232, { taille: 76, poids: 800, police })
  texte(ctx, contenu.date, MARGE, 292, { taille: 34, couleur: COULEURS.texte2, police })

  let y = 340
  if (contenu.indice) {
    ctx.fillStyle = COULEURS.carte
    ctx.beginPath()
    ctx.roundRect(MARGE, y, TAILLE - 2 * MARGE, 120, 28)
    ctx.fill()
    texte(ctx, 'BVMAC-AS', MARGE + 36, y + 74, { taille: 32, couleur: COULEURS.texte2, police })
    texte(ctx, contenu.indice.valeur, TAILLE / 2 + 40, y + 78, { taille: 52, poids: 800, aligne: 'center', police })
    texte(ctx, contenu.indice.variation, droite - 36, y + 74, { taille: 36, poids: 700, couleur: ton(contenu.indice.sens), aligne: 'right', police })
    y += 170
  } else y += 30

  const ligne = (gauche, valeurDroite, couleur) => {
    ctx.font = `600 40px ${police}`
    const largeurDroite = ctx.measureText(valeurDroite).width
    texte(ctx, ajuster(ctx, gauche, TAILLE - 2 * MARGE - largeurDroite - 40), MARGE, y + 44, { taille: 40, poids: 600, police })
    texte(ctx, valeurDroite, droite, y + 44, { taille: 40, poids: 700, couleur, aligne: 'right', police })
    ctx.fillStyle = COULEURS.bordure
    ctx.fillRect(MARGE, y + 76, TAILLE - 2 * MARGE, 2)
    y += 96
  }
  for (const l of contenu.lignes) ligne(l.nom, `${fleche(l.sens)}${l.texte}`, ton(l.sens))
  if (contenu.echanges) ligne(contenu.echanges.texte, contenu.echanges.montant, COULEURS.texte)

  ctx.fillStyle = COULEURS.bordure
  ctx.fillRect(MARGE, TAILLE - 118, TAILLE - 2 * MARGE, 2)
  texte(ctx, contenu.site, MARGE, TAILLE - 64, { taille: 30, couleur: COULEURS.texte2, police })
  texte(ctx, contenu.mention, droite, TAILLE - 64, { taille: 30, couleur: COULEURS.texte2, aligne: 'right', police })

  return new Promise((resoudre, rejeter) => canvas.toBlob((b) => (b ? resoudre(b) : rejeter(new Error('image'))), 'image/png'))
}

/**
 * Partage l'image par le menu du téléphone quand il accepte les fichiers ; sinon, l'enregistre.
 * Rend 'partage', 'annule' (la personne a fermé le menu) ou 'telecharge'.
 */
export async function partagerImage(blob, nomFichier, message, { signalerRefus = false } = {}) {
  const fichier = new File([blob], nomFichier, { type: blob.type })
  if (navigator.canShare?.({ files: [fichier] })) {
    try {
      await navigator.share({ files: [fichier], text: message })
      return 'partage'
    } catch (e) {
      if (e?.name === 'AbortError') return 'annule'
      // Le toucher est trop ancien pour le téléphone : un second suffira, l'image est prête.
      if (signalerRefus && e?.name === 'NotAllowedError') return 'refuse'
    }
  }
  const lien = document.createElement('a')
  lien.href = URL.createObjectURL(blob)
  lien.download = nomFichier
  document.body.append(lien)
  lien.click()
  lien.remove()
  setTimeout(() => URL.revokeObjectURL(lien.href), 1000)
  return 'telecharge'
}
