// Une annonce mise en mots, dans la langue du visiteur : ses textes, son lien, le contenu de son image de statut.
// Fonctions pures, testées dans annonces.test.js.

/** L'ordre des pilules. */
export const CATEGORIES = ['Marche', 'Paiement', 'Societe', 'Institution', 'Info']

/** Les catégories qui ont au moins une annonce : une pilule ne mène jamais à une liste vide. */
export const categoriesPresentes = (annonces) => CATEGORIES.filter((c) => annonces.some((a) => a.categorie === c))

const NOMS_MONTRES = 3

/** « A, B et C » ou « A, B, C et 4 autres ». */
export function enumerer(noms, t) {
  const uniques = [...new Set(noms)]
  if (uniques.length <= 1) return uniques[0] ?? ''
  const reste = uniques.length - NOMS_MONTRES
  if (reste > 0) return t(reste === 1 ? 'annonces.et.autre' : 'annonces.et.autres', { noms: uniques.slice(0, NOMS_MONTRES).join(', '), n: reste })
  return t('annonces.et', { debut: uniques.slice(0, -1).join(', '), fin: uniques.at(-1) })
}

/** Le jour montré dans le fil : celui du paiement pour un paiement (annoncé deux jours avant), sinon celui de l'annonce. */
export const jourAnnonce = (a) => a.paiements?.datePaiement ?? a.date

/** Les annonces par mois, du plus récent au plus ancien : [{ mois: 'AAAA-MM', annonces }]. */
export function parMois(annonces) {
  const groupes = []
  for (const a of [...annonces].sort((x, y) => jourAnnonce(y).localeCompare(jourAnnonce(x)))) {
    const mois = jourAnnonce(a).slice(0, 7)
    if (groupes.at(-1)?.mois !== mois) groupes.push({ mois, annonces: [] })
    groupes.at(-1).annonces.push(a)
  }
  return groupes
}

/** La page d'une annonce : « /annonces/{id} » si elle est écrite, « /annonces/seance-2026-12-24 » si le site l'a faite. */
export const cheminAnnonce = (a) => `/annonces/${a.cle.replace(/^annonce:/, '').replace(':', '-')}`

const ID = '[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'

/** Lit l'adresse d'une annonce : { cle, id } si elle est écrite ; { cle, repli }, la page du site dont elle parle, sinon. */
export function lireAdresse(partie) {
  if (new RegExp(`^${ID}$`, 'i').test(partie)) return { cle: `annonce:${partie.toLowerCase()}`, id: partie.toLowerCase() }
  const auto = new RegExp(`^(seance|paiement|titre)-(\\d{4}-\\d{2}-\\d{2}|${ID})$`, 'i').exec(partie)
  if (!auto) return null
  const [, type, valeur] = auto
  return { cle: `${type}:${valeur}`, repli: type === 'seance' ? `/marche?date=${valeur}` : type === 'titre' ? `/titres/${valeur}` : '/calendrier' }
}

const cleNombre = (prefixe, n) => `${prefixe}.${n === 0 ? '0' : n === 1 ? '1' : 'n'}`

function phraseCours(s, t) {
  if (!s.hausses && !s.baisses) return t('marche.phrase.calme')
  const hausse = t(cleNombre('marche.phrase.hausse', s.hausses), { n: s.hausses })
  const baisse = t(cleNombre('marche.phrase.baisse', s.baisses), { n: s.baisses })
  const phrase = s.hausses >= s.baisses ? `${hausse}, ${baisse}.` : `${baisse}, ${hausse}.`
  return phrase.charAt(0).toUpperCase() + phrase.slice(1)
}

const humeurSeance = (s) => (s.hausses && s.baisses ? 'mixte' : s.hausses ? 'hausse' : s.baisses ? 'baisse' : 'calme')

function deSeance(s, p) {
  const { t, nombre, montant, dateLongue } = p
  const humeur = t(`marche.humeur.${humeurSeance(s)}`)
  const n = s.nombreTransactions
  const transactions = n == null ? null : t(n === 1 ? 'annonces.transactions.1' : 'annonces.transactions.n', { n: nombre(n, 0) })
  const total = s.montant == null ? null : montant(s.montant, 0)
  const chiffres = transactions && total ? t('annonces.seance.pour', { transactions, montant: total }) : (transactions ?? total)
  const echanges = s.titresEchanges.length ? t('annonces.seance.echanges', { noms: enumerer(s.titresEchanges, t) }) : t('marche.phrase.rienEchange')
  return {
    court: {
      titre: transactions ? t('annonces.deuxPoints', { debut: humeur, fin: transactions }) : humeur,
      texte: `${total ? `${t('annonces.seance.montant', { montant: total })} ` : ''}${phraseCours(s, t)}`,
    },
    titre: chiffres ? t('annonces.deuxPoints', { debut: humeur, fin: chiffres }) : humeur,
    texte: `${echanges} ${phraseCours(s, t)}`,
    source: s.numeroBulletin ? t('annonces.source.bulletin', { n: s.numeroBulletin }) : t('annonces.source.bvmac'),
    lien: { vers: `/marche?date=${s.dateSeance}`, libelle: t('annonces.lien.seance') },
    statut: {
      titre: humeur,
      sousTitre: dateLongue(s.dateSeance),
      lignes: [
        transactions && { nom: t('annonces.statut.transactions'), valeur: nombre(n, 0) },
        total && { nom: t('marche.montant'), valeur: total },
        { nom: t('marche.ontMonte'), valeur: String(s.hausses) },
        { nom: t('marche.ontBaisse'), valeur: String(s.baisses) },
      ].filter(Boolean),
    },
  }
}

function dePaiements(x, p) {
  const { t, dateLongue } = p
  const n = x.titres.length
  const titre = t(n === 1 ? 'annonces.paiement.titre.1' : 'annonces.paiement.titre.n', { date: dateLongue(x.datePaiement), n })
  return {
    court: { titre: t(n === 1 ? 'annonces.paiement.court.1' : 'annonces.paiement.court.n', { n }), texte: `${enumerer(x.titres, t)}.` },
    titre,
    noms: x.titres,
    texte: t(x.avecCapital ? 'annonces.paiement.texte.capital' : 'annonces.paiement.texte', { noms: enumerer(x.titres, t) }),
    source: t('annonces.source.calendrier'),
    lien: { vers: '/calendrier', libelle: t('annonces.lien.calendrier') },
    statut: { titre, sousTitre: '', lignes: x.titres.slice(0, 6).map((nom) => ({ nom, valeur: '' })) },
  }
}

function deNouveauTitre(x, a, p) {
  const { t, dateLongue } = p
  const titre = t('annonces.titre.titre', { nom: x.nom })
  const texte = t('annonces.titre.texte', { type: t(x.typeTitre === 'Obligation' ? 'annonces.obligation' : 'annonces.action'), emetteur: x.emetteur, date: dateLongue(a.date) })
  return {
    titre,
    texte,
    source: x.numeroBulletin ? t('annonces.source.bulletin', { n: x.numeroBulletin }) : t('annonces.source.bvmac'),
    lien: { vers: `/titres/${x.titreId}`, libelle: t('annonces.lien.fiche') },
    statut: { titre, sousTitre: '', texte },
  }
}

export const adresseImage = (id) => `/api/annonces/images/${id}`

function deRedigee(r, p) {
  const anglais = p.langue === 'en' && r.titreEn && r.texteEn
  // Une suite sans traduction reste en français, sous un titre anglais.
  const suiteAnglaise = anglais && r.corpsEn
  const titre = anglais ? r.titreEn : r.titre
  const texte = anglais ? r.texteEn : r.texte
  return {
    titre,
    texte,
    // Sans traduction, le texte reste en français : le lecteur d'écran doit le savoir.
    langue: p.langue === 'en' && !anglais ? 'fr' : undefined,
    source: r.source,
    lien: r.lienSource ? { href: r.lienSource, libelle: p.t('annonces.lien.source') } : null,
    corps: suiteAnglaise ? r.corpsEn : (r.corps ?? null),
    langueCorps: p.langue === 'en' && !suiteAnglaise ? 'fr' : undefined,
    image: r.imageId ? adresseImage(r.imageId) : null,
    statut: { titre, sousTitre: '', texte },
  }
}

/**
 * Les mots d'une annonce : { titre, texte, source, lien, statut }, et selon sa sorte { court } (la ligne du fil),
 * { image, corps, langue, langueCorps } (écrite) ou { noms } (les obligations payées). preferences : langue, t et les
 * mises en forme (nombre, montant, dateLongue).
 */
export function direAnnonce(a, preferences) {
  if (a.redigee) return deRedigee(a.redigee, preferences)
  if (a.seance) return deSeance(a.seance, preferences)
  if (a.paiements) return dePaiements(a.paiements, preferences)
  return deNouveauTitre(a.nouveauTitre, a, preferences)
}

/** L'image d'une séance porte des chiffres de la BVMAC : proposée seulement si l'administrateur l'a permis. */
export const statutPermis = (a, imageSeance) => !a.seance || imageSeance

/** Coupe un texte en lignes qui tiennent dans la largeur ; mesurer(ligne) rend sa largeur. Au-delà du maximum, « … ». */
export function couperEnLignes(texte, largeur, maximum, mesurer) {
  const lignes = []
  let ligne = ''
  // Seulement les espaces ordinaires : « 994 500 FCFA » (espaces insécables) ne se coupe pas.
  for (const mot of texte.split(/[ \n]+/)) {
    const essai = ligne ? `${ligne} ${mot}` : mot
    if (!ligne || mesurer(essai) <= largeur) ligne = essai
    else {
      lignes.push(ligne)
      ligne = mot
    }
  }
  if (ligne) lignes.push(ligne)
  if (lignes.length <= maximum) return lignes
  const gardees = lignes.slice(0, maximum)
  let fin = gardees.at(-1)
  while (fin.length > 1 && mesurer(`${fin}…`) > largeur) fin = fin.slice(0, -1).trimEnd()
  return [...gardees.slice(0, -1), `${fin}…`]
}
