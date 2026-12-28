// Rubrique « Annonces » : la saisie, ses contrôles (mêmes bornes que SaisieAnnonceValidator dans l'API) et la réduction
// de l'image. Logique pure, testée dans annonces.test.js, sauf reduireImage (navigateur).

export const TITRE_MAX = 120
export const TEXTE_MAX = 300
export const SOURCE_MAX = 120
export const LIEN_MAX = 500

/** Le plus grand côté de l'image envoyée, et sa taille maximale dans l'API. */
const COTE_MAX = 1200
const OCTETS_MAX = 1_000_000

export const REGLAGES = ['seances', 'paiements', 'nouveauxTitres', 'imageSeance']

/** La saisie de départ : vide, ou celle d'une annonce à modifier. image : { dataUrl } neuve, { id } en place, ou null. */
export function saisieAnnonce(a) {
  return {
    categorie: a?.categorie ?? 'Societe',
    titre: a?.titre ?? '',
    texte: a?.texte ?? '',
    titreEn: a?.titreEn ?? '',
    texteEn: a?.texteEn ?? '',
    source: a?.source ?? '',
    lienSource: a?.lienSource ?? '',
    aLaUne: a?.aLaUne ?? false,
    image: a?.imageId ? { id: a.imageId } : null,
    droitImage: false,
  }
}

export function lienValide(lien) {
  try {
    return ['http:', 'https:'].includes(new URL(lien).protocol)
  } catch {
    return false
  }
}

/** Rend { commande } (corps de l'envoi) ou { erreurs } : une clé de texte par champ. avant : l'annonce modifiée. */
export function verifierAnnonce(saisie, publier, avant = null) {
  const net = Object.fromEntries(['titre', 'texte', 'titreEn', 'texteEn', 'source', 'lienSource'].map((c) => [c, saisie[c].trim()]))
  const erreurs = {}
  if (!net.titre) erreurs.titre = 'admin.annonces.err.titre'
  if (!net.texte) erreurs.texte = 'admin.annonces.err.texte'
  if (!net.source) erreurs.source = 'admin.annonces.err.source'
  if (net.titreEn && !net.texteEn) erreurs.texteEn = 'admin.annonces.err.anglais'
  if (net.texteEn && !net.titreEn) erreurs.titreEn = 'admin.annonces.err.anglais'
  if (net.lienSource && !lienValide(net.lienSource)) erreurs.lienSource = 'admin.annonces.err.lien'
  const neuve = saisie.image?.dataUrl
  if (neuve && !saisie.droitImage) erreurs.droitImage = 'admin.annonces.err.droit'
  if (Object.keys(erreurs).length) return { erreurs }
  return {
    commande: {
      categorie: saisie.categorie,
      titre: net.titre,
      texte: net.texte,
      titreEn: net.titreEn || null,
      texteEn: net.texteEn || null,
      source: net.source,
      lienSource: net.lienSource || null,
      aLaUne: saisie.aLaUne,
      publier,
      image: neuve ? neuve.slice(neuve.indexOf(',') + 1) : null,
      droitImage: Boolean(neuve) && saisie.droitImage,
      retirerImage: Boolean(avant?.imageId) && !saisie.image,
    },
  }
}

/** Les dimensions réduites, sans déformer ni agrandir. */
export function dimensions(largeur, hauteur, maximum = COTE_MAX) {
  const echelle = Math.min(1, maximum / Math.max(largeur, hauteur))
  return { largeur: Math.max(1, Math.round(largeur * echelle)), hauteur: Math.max(1, Math.round(hauteur * echelle)) }
}

/**
 * L'image choisie, réduite et refaite en JPG par le navigateur : légère à charger, et sans les données cachées de la
 * photo (lieu, appareil). Lève une erreur si le fichier n'est pas une image lisible.
 */
export async function reduireImage(fichier) {
  const image = await createImageBitmap(fichier)
  const { largeur, hauteur } = dimensions(image.width, image.height)
  const canvas = document.createElement('canvas')
  canvas.width = largeur
  canvas.height = hauteur
  const ctx = canvas.getContext('2d')
  ctx.fillStyle = '#ffffff' // le JPG n'a pas de transparence
  ctx.fillRect(0, 0, largeur, hauteur)
  ctx.drawImage(image, 0, 0, largeur, hauteur)
  image.close()
  for (const qualite of [0.85, 0.7, 0.5]) {
    const dataUrl = canvas.toDataURL('image/jpeg', qualite)
    if ((dataUrl.length * 3) / 4 < OCTETS_MAX) return dataUrl
  }
  throw new Error('image')
}
