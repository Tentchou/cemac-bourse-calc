// Rubrique « Annonces » : la saisie, ses contrôles (mêmes bornes que SaisieAnnonceValidator dans l'API) et la réduction
// des images. Logique pure, testée dans annonces.test.js, sauf reduireImage (navigateur).

export const TITRE_MAX = 120
export const TEXTE_MAX = 300
export const CORPS_MAX = 12_000
export const IMAGES_MAX = 5
export const LEGENDE_MAX = 160
export const SOURCE_MAX = 120
export const LIEN_MAX = 500

/** Le plus grand côté de l'image envoyée, et sa taille maximale dans l'API. */
const COTE_MAX = 1200
const OCTETS_MAX = 1_000_000

export const REGLAGES = ['seances', 'paiements', 'nouveauxTitres', 'imageSeance']

/** La saisie de départ : vide, ou celle d'une annonce à modifier. images : { dataUrl } neuve ou { id } en place, avec sa légende. */
export function saisieAnnonce(a) {
  return {
    categorie: a?.categorie ?? 'Societe',
    titre: a?.titre ?? '',
    texte: a?.texte ?? '',
    corps: a?.corps ?? '',
    titreEn: a?.titreEn ?? '',
    texteEn: a?.texteEn ?? '',
    corpsEn: a?.corpsEn ?? '',
    source: a?.source ?? '',
    lienSource: a?.lienSource ?? '',
    titreId: a?.titreId ?? '',
    aLaUne: a?.aLaUne ?? false,
    images: (a?.images ?? []).map((i) => ({ id: i.id, legende: i.legende ?? '' })),
    droitImage: false,
  }
}

/** L'adresse d'une image dans l'administration, brouillons compris. */
export const adresseImageAdmin = (image) => image.dataUrl ?? `/api/admin/annonces/images/${image.id}`

/** L'image change de place avec sa voisine (pas : -1 ou 1). */
export function deplacer(images, rang, pas) {
  const voisine = rang + pas
  if (voisine < 0 || voisine >= images.length) return images
  const rangees = [...images]
  ;[rangees[rang], rangees[voisine]] = [rangees[voisine], rangees[rang]]
  return rangees
}

/** Les « [image n] » du texte suivent leurs images quand elles changent de place ; celle d'une image retirée disparaît. */
export function suivreImages(texte, avant, apres) {
  return texte.replace(/^[ \t]*\[image\s+(\d)\][ \t]*(\n|$)/gim, (ligne, n, fin) => {
    const image = avant[n - 1]
    if (!image) return ligne
    const rang = apres.findIndex((i) => (i.id ?? i.dataUrl) === (image.id ?? image.dataUrl))
    return rang < 0 ? '' : `[image ${rang + 1}]${fin}`
  })
}

/** Ce que chaque bouton de mise en forme écrit : autour du texte choisi (gras) ou sur sa propre ligne. */
const MODELES = {
  titre: { avant: '## ', exemple: 'Intertitre' },
  gras: { avant: '**', apres: '**', exemple: 'texte', enLigne: true },
  liste: { avant: '- ', exemple: 'Premier point' },
  tableau: { avant: '| Ce qui change | Avant | Après |\n| ', apres: ' | 0 | 0 |', exemple: 'Ligne' },
}

/** Insère une mise en forme dans le texte : rend { texte, debut, fin } (ce qui est choisi ensuite). image : son numéro. */
export function inserer(texte, debut, fin, forme, image) {
  const m = forme === 'image' ? { avant: `[image ${image}]`, exemple: '' } : MODELES[forme]
  const choisi = m.enLigne || (forme !== 'image' && !texte.slice(debut, fin).includes('\n')) ? texte.slice(debut, fin) : ''
  if (!choisi) debut = fin
  const avantTexte = texte.slice(0, debut)
  const apresTexte = texte.slice(fin)
  // Un bloc est seul sur sa ligne.
  // Un tableau laisse une ligne vide avant lui : collé à un autre, il n'en ferait qu'un.
  const separe = forme === 'tableau' ? '\n\n' : '\n'
  const saut = m.enLigne || !avantTexte || avantTexte.endsWith(separe) ? '' : avantTexte.endsWith('\n') ? '\n' : separe
  const suite = m.enLigne || !apresTexte || apresTexte.startsWith('\n') ? '' : '\n'
  const contenu = choisi || m.exemple
  const position = debut + saut.length + m.avant.length
  return { texte: `${avantTexte}${saut}${m.avant}${contenu}${m.apres ?? ''}${suite}${apresTexte}`, debut: position, fin: position + contenu.length }
}

export function lienValide(lien) {
  try {
    return ['http:', 'https:'].includes(new URL(lien).protocol)
  } catch {
    return false
  }
}

/** Rend { commande } (corps de l'envoi) ou { erreurs } : une clé de texte par champ. */
export function verifierAnnonce(saisie, publier) {
  const net = Object.fromEntries(['titre', 'texte', 'corps', 'titreEn', 'texteEn', 'corpsEn', 'source', 'lienSource'].map((c) => [c, saisie[c].trim()]))
  const erreurs = {}
  if (!net.titre) erreurs.titre = 'admin.annonces.err.titre'
  if (!net.texte) erreurs.texte = 'admin.annonces.err.texte'
  if (!net.source) erreurs.source = 'admin.annonces.err.source'
  if (net.titreEn && !net.texteEn) erreurs.texteEn = 'admin.annonces.err.anglais'
  if (net.texteEn && !net.titreEn) erreurs.titreEn = 'admin.annonces.err.anglais'
  if (net.corpsEn && !net.titreEn) erreurs.titreEn = 'admin.annonces.err.anglais'
  if (net.lienSource && !lienValide(net.lienSource)) erreurs.lienSource = 'admin.annonces.err.lien'
  const neuves = saisie.images.some((i) => i.dataUrl)
  if (neuves && !saisie.droitImage) erreurs.droitImage = 'admin.annonces.err.droit'
  if (Object.keys(erreurs).length) return { erreurs }
  return {
    commande: {
      categorie: saisie.categorie,
      titre: net.titre,
      texte: net.texte,
      corps: net.corps || null,
      titreEn: net.titreEn || null,
      texteEn: net.texteEn || null,
      corpsEn: net.corpsEn || null,
      source: net.source,
      lienSource: net.lienSource || null,
      titreId: saisie.titreId || null,
      aLaUne: saisie.aLaUne,
      publier,
      images: saisie.images.map((i) => ({
        id: i.id ?? null,
        contenu: i.dataUrl ? i.dataUrl.slice(i.dataUrl.indexOf(',') + 1) : null,
        legende: i.legende.trim() || null,
      })),
      droitImage: neuves && saisie.droitImage,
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
