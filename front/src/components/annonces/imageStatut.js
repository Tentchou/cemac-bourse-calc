// L'image d'un statut WhatsApp (1080 × 1920), dessinée dans un canvas aux couleurs du site. Le haut et le bas restent
// libres : WhatsApp y pose le nom de la personne et la zone de réponse.

import { COULEURS, texte } from '../marche/imagePartage'
import { couperEnLignes } from './annonces'

const LARGEUR = 1080
const HAUTEUR = 1920
const MARGE = 80
const UTILE = LARGEUR - 2 * MARGE
const HAUT_PHOTO = 780
/** Sous le nom que WhatsApp écrit en haut du statut. */
const HAUT_LIBRE = 130
const ORANGE = '#ffb877'

function chargerImage(adresse) {
  return new Promise((resoudre, rejeter) => {
    const image = new Image()
    image.onload = () => resoudre(image)
    image.onerror = () => rejeter(new Error('image'))
    image.src = adresse
  })
}

/** L'image, entière et au centre, sur elle-même floue : pour une photo plus haute que sa zone. */
function poserEntiere(ctx, image) {
  // Le flou vient d'une copie minuscule, agrandie : le filtre « blur » d'un canvas manque sur les iPhone anciens.
  const petite = document.createElement('canvas')
  petite.width = 11
  petite.height = 8
  couvrir(petite.getContext('2d'), image, 0, 0, petite.width, petite.height)
  ctx.imageSmoothingQuality = 'high'
  ctx.drawImage(petite, 0, 0, LARGEUR, HAUT_PHOTO)
  ctx.fillStyle = 'rgba(20, 33, 61, 0.45)'
  ctx.fillRect(0, 0, LARGEUR, HAUT_PHOTO)
  const h = HAUT_PHOTO - HAUT_LIBRE - 30
  const l = (h * image.naturalWidth) / image.naturalHeight
  const x = (LARGEUR - l) / 2
  ctx.save()
  ctx.beginPath()
  ctx.roundRect(x, HAUT_LIBRE, l, h, 24)
  ctx.clip()
  ctx.drawImage(image, x, HAUT_LIBRE, l, h)
  ctx.restore()
}

/** Remplit la zone sans déformer : ce qui dépasse est coupé, le centre est gardé. */
function couvrir(ctx, image, x, y, l, h) {
  const echelle = Math.max(l / image.naturalWidth, h / image.naturalHeight)
  const [sl, sh] = [l / echelle, h / echelle]
  ctx.drawImage(image, (image.naturalWidth - sl) / 2, (image.naturalHeight - sh) / 2, sl, sh, x, y, l, h)
}

/** contenu : { categorie, date, titre, sousTitre, texte, lignes, source, photo, site, mention }. Rend un JPG : bien plus rapide à écrire et plus léger qu'un PNG de cette taille. */
export async function dessinerStatut(contenu) {
  await document.fonts?.ready
  const police = getComputedStyle(document.body).fontFamily || 'system-ui, sans-serif'
  const [logo, photo] = await Promise.all([chargerImage('/favicon.svg'), contenu.photo ? chargerImage(contenu.photo) : null])
  const canvas = document.createElement('canvas')
  canvas.width = LARGEUR
  canvas.height = HAUTEUR
  const ctx = canvas.getContext('2d')
  ctx.fillStyle = COULEURS.fond
  ctx.fillRect(0, 0, LARGEUR, HAUTEUR)

  let y = 190
  if (photo) {
    // Toujours entière : une photo large se pose au bas de sa zone, sur toute la largeur.
    const haut = (LARGEUR * photo.naturalHeight) / photo.naturalWidth
    if (haut > HAUT_PHOTO) poserEntiere(ctx, photo)
    else ctx.drawImage(photo, 0, HAUT_PHOTO - haut, LARGEUR, haut)
    y = HAUT_PHOTO + 60
  }
  ctx.drawImage(logo, MARGE, y, 72, 72)
  texte(ctx, 'CEMAC Bourse Calc', MARGE + 96, y + 49, { taille: 38, poids: 800, police })
  y += photo ? 160 : 250

  const mesurer = (l) => ctx.measureText(l).width
  const paragraphe = (valeur, { taille, poids, couleur, interligne, maximum }) => {
    ctx.font = `${poids} ${taille}px ${police}`
    for (const l of couperEnLignes(valeur, UTILE, maximum, mesurer)) {
      texte(ctx, l, MARGE, y, { taille, poids, couleur, police })
      y += interligne
    }
  }

  texte(ctx, contenu.categorie.toUpperCase(), MARGE, y, { taille: 32, poids: 700, couleur: ORANGE, police })
  texte(ctx, contenu.date, LARGEUR - MARGE, y, { taille: 32, couleur: COULEURS.texte2, aligne: 'right', police })
  y += 100
  paragraphe(contenu.titre, { taille: 76, poids: 800, couleur: COULEURS.texte, interligne: 90, maximum: photo ? 4 : 5 })
  y += 10
  if (contenu.sousTitre) paragraphe(contenu.sousTitre, { taille: 40, poids: 400, couleur: COULEURS.texte2, interligne: 56, maximum: 1 })
  if (contenu.texte) paragraphe(contenu.texte, { taille: 42, poids: 400, couleur: COULEURS.texte2, interligne: 62, maximum: Math.max(1, Math.min(9, Math.floor((HAUTEUR - 330 - y) / 62) + 1)) })

  if (contenu.lignes?.length) {
    y += 20
    const pas = 104
    ctx.fillStyle = COULEURS.carte
    ctx.beginPath()
    ctx.roundRect(MARGE, y, UTILE, contenu.lignes.length * pas + 16, 32)
    ctx.fill()
    contenu.lignes.forEach((l, i) => {
      const base = y + 8 + i * pas
      if (i) {
        ctx.fillStyle = COULEURS.bordure
        ctx.fillRect(MARGE + 36, base, UTILE - 72, 2)
      }
      texte(ctx, l.nom, MARGE + 40, base + 66, { taille: 38, couleur: COULEURS.texte, police })
      if (l.valeur) texte(ctx, l.valeur, LARGEUR - MARGE - 40, base + 66, { taille: 40, poids: 700, aligne: 'right', police })
    })
  }

  const bas = HAUTEUR - 270
  ctx.fillStyle = COULEURS.bordure
  ctx.fillRect(MARGE, bas, UTILE, 2)
  ctx.font = `400 30px ${police}`
  texte(ctx, couperEnLignes(contenu.source, UTILE, 1, mesurer)[0], MARGE, bas + 54, { taille: 30, couleur: COULEURS.texte2, police })
  texte(ctx, contenu.site, MARGE, bas + 104, { taille: 34, poids: 700, police })
  texte(ctx, contenu.mention, LARGEUR - MARGE, bas + 104, { taille: 30, couleur: COULEURS.texte2, aligne: 'right', police })

  return new Promise((resoudre, rejeter) => canvas.toBlob((b) => (b ? resoudre(b) : rejeter(new Error('image'))), 'image/jpeg', 0.92))
}
