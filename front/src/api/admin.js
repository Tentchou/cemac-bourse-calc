// Appels à l'API de l'administration. La session voyage dans un cookie HttpOnly (illisible ici) ;
// chaque écriture porte l'en-tête X-CBC-Admin exigé par l'API contre les requêtes forgées.

const EN_TETES = { 'Content-Type': 'application/json', 'X-CBC-Admin': '1' }

export class ErreurApi extends Error {
  constructor(message, statut, details = null) {
    super(message)
    this.statut = statut
    this.details = details
  }
}

async function messageErreur(reponse) {
  return (await lireErreur(reponse)).message
}

/** Le message de l'API, et ses erreurs par champ (« TauxFacial » → [« … »]) quand elle en donne. */
async function lireErreur(reponse) {
  if (reponse.status === 429) return { message: 'Trop de requêtes : réessayez dans une minute.' }
  // 401 : à la connexion, l'API dit pourquoi (« E-mail ou mot de passe incorrect ») ; ailleurs, la session a expiré.
  if (reponse.status === 401) return { message: (await titreProbleme(reponse)) ?? 'Votre session a expiré : reconnectez-vous.' }
  if (reponse.status === 403) return { message: 'Votre compte n’a pas le droit de faire cette action.' }
  try {
    const probleme = await reponse.json()
    const champs = probleme.errors ? Object.values(probleme.errors).flat() : []
    return {
      message: [probleme.title, ...champs].filter(Boolean).join(' ') || 'La demande a échoué.',
      details: probleme.errors ?? null,
    }
  } catch {
    return { message: 'Le service est indisponible pour le moment.' }
  }
}

/** Le titre du problème renvoyé par l'API, s'il y en a un. */
async function titreProbleme(reponse) {
  try {
    return (await reponse.json()).title || null
  } catch {
    return null
  }
}

async function appeler(chemin, { methode = 'GET', corps, signal } = {}) {
  const reponse = await fetch(`/api/admin/${chemin}`, {
    method: methode,
    credentials: 'same-origin',
    headers: methode === 'GET' ? undefined : EN_TETES,
    body: corps === undefined ? undefined : JSON.stringify(corps),
    signal,
  })
  if (reponse.status === 204) return null
  if (reponse.ok) return reponse.json()
  const { message, details } = await lireErreur(reponse)
  throw new ErreurApi(message, reponse.status, details)
}

/** Les paramètres d'une liste en adresse : les valeurs vides ne sont pas envoyées. */
export function parametresListe(parametres) {
  const recherche = new URLSearchParams()
  for (const [cle, valeur] of Object.entries(parametres)) {
    if (valeur !== null && valeur !== undefined && String(valeur).trim() !== '') recherche.set(cle, String(valeur).trim())
  }
  return recherche.toString()
}

export const ouvrirSession = (email, motDePasse) => appeler('session', { methode: 'POST', corps: { email, motDePasse } })
export const fermerSession = () => appeler('session', { methode: 'DELETE' })
export const sessionCourante = () => appeler('session')
export const listerEmetteurs = () => appeler('emetteurs/choix')

/** Une page d'une rubrique : { lignes, total, page, taille }. */
export const listerPage = (route, parametres, signal) => appeler(`${route}?${parametresListe(parametres)}`, { signal })
export const lireCompteurs = (signal) => appeler('compteurs', { signal })
export const listerSeances = (signal) => appeler('cours/seances', { signal })

/** Création d'une ligne : { id, message }. Une saisie refusée lève une ErreurApi avec ses erreurs par champ. */
export const creer = (route, commande) => appeler(route, { methode: 'POST', corps: commande })

/**
 * L'aperçu d'une année du calendrier : { annee, proposes: [{ date, libelle, dejaEnregistre, libelleEnregistre }],
 * autresEnregistres: [{ date, libelle }] }. Rien n'est enregistré.
 */
export const preparerAnnee = (annee, signal) => appeler(`jours-non-ouvres/preparation?${parametresListe({ annee })}`, { signal })

/** Un titre complet pour le formulaire de modification, avec la taille de son historique. */
export const lireTitre = (id, signal) => appeler(`titres/${encodeURIComponent(id)}`, { signal })

/** Modification d'un titre (obligations ou actions) : { id, message }. Mêmes refus par champ qu'un ajout. */
export const modifier = (route, id, commande) => appeler(`${route}/${encodeURIComponent(id)}`, { methode: 'PUT', corps: commande })

/** Retire un titre : effacé s'il n'a aucun historique, radié sinon. Rend { id: { id, efface }, message }. */
export const supprimerTitre = (id) => appeler(`titres/${encodeURIComponent(id)}`, { methode: 'DELETE' })

/**
 * Lecture d'un bulletin de la cote (PDF) par l'API : l'aperçu, sans rien enregistrer.
 * Le fichier part en multipart ; l'en-tête X-CBC-Admin est exigé comme pour toute écriture.
 */
export async function analyserBulletin(fichier) {
  const corps = new FormData()
  corps.append('fichier', fichier)
  const reponse = await fetch('/api/admin/bulletins/analyse', {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'X-CBC-Admin': '1' },
    body: corps,
  })
  if (reponse.ok) return reponse.json()
  const { message, details } = await lireErreur(reponse)
  throw new ErreurApi(message, reponse.status, details)
}

/**
 * Envoi en masse, tout ou rien. Rend le bilan de l'API :
 * { message, bilan: { lignes, enregistrees, erreurs: [{ ligne, messages }] } }.
 * Une réponse 422 (des lignes à corriger, rien d'enregistré) est un bilan, pas une exception.
 */
export async function envoyerEnMasse(route, lignes) {
  const reponse = await fetch(`/api/admin/${route}/masse`, {
    method: 'POST',
    credentials: 'same-origin',
    headers: EN_TETES,
    body: JSON.stringify({ lignes }),
  })
  if (reponse.ok || reponse.status === 422) return reponse.json()
  throw new ErreurApi(await messageErreur(reponse), reponse.status)
}

/**
 * Enregistre un bulletin validé : les actions nouvellement cotées, puis tous les cours de la séance, tout ou rien.
 * Même bilan que l'envoi en masse (une réponse 422 est un bilan : les numéros de ligne suivent commande.cours).
 */
export async function enregistrerSeance(commande) {
  const reponse = await fetch('/api/admin/bulletins/enregistrer', {
    method: 'POST',
    credentials: 'same-origin',
    headers: EN_TETES,
    body: JSON.stringify(commande),
  })
  if (reponse.ok || reponse.status === 422) return reponse.json()
  throw new ErreurApi(await messageErreur(reponse), reponse.status)
}

/**
 * La récupération automatique du bulletin sur le site de la BVMAC.
 * Lecture : le compte rendu du dernier passage, ou null s'il n'y en a pas encore eu (204).
 * Lancer : un passage tout de suite (mêmes règles qu'à l'heure programmée) ; 409 si un passage tourne déjà.
 * Analyser une séance publiée : le même aperçu qu'un dépôt de PDF, rien n'est enregistré.
 */
export const lireImportAutomatique = (signal) => appeler('bulletins/automatique', { signal })
export const lancerImportAutomatique = () => appeler('bulletins/automatique/lancer', { methode: 'POST' })
export const analyserBulletinPublie = (date) => appeler(`bulletins/publies/${encodeURIComponent(date)}/analyse`, { methode: 'POST' })

// Frais de bourse (Admin seulement) : les six taux de la simulation, lus et enregistrés ensemble.
export const lireFraisBourse = (signal) => appeler('frais-bourse', { signal })
export const modifierFraisBourse = (commande) => appeler('frais-bourse', { methode: 'PUT', corps: commande })

// Wouri, l'assistante : interrupteur et limites par jour (comptes Admin seulement).
export const lireReglagesWouri = (signal) => appeler('wouri', { signal })
export const modifierReglagesWouri = (commande) => appeler('wouri', { methode: 'PUT', corps: commande })

// Les divisions d'actions : enregistrées avant leur bulletin, figées ensuite.
export const listerFractionnements = (signal) => appeler('fractionnements', { signal })
export const enregistrerFractionnement = (id, commande) => appeler(id ? `fractionnements/${encodeURIComponent(id)}` : 'fractionnements', { methode: id ? 'PUT' : 'POST', corps: commande })
export const supprimerFractionnement = (id) => appeler(`fractionnements/${encodeURIComponent(id)}`, { methode: 'DELETE' })

// Annonces (comptes Admin seulement) : écrites, automatiques, et leurs interrupteurs.
export const lireAnnonces = (signal) => appeler('annonces', { signal })
export const enregistrerAnnonce = (id, commande) => appeler(id ? `annonces/${encodeURIComponent(id)}` : 'annonces', { methode: id ? 'PUT' : 'POST', corps: commande })
export const supprimerAnnonce = (id) => appeler(`annonces/${encodeURIComponent(id)}`, { methode: 'DELETE' })
export const masquerAnnonce = (cle, masquer) => appeler(`annonces/masquees/${encodeURIComponent(cle)}`, { methode: masquer ? 'PUT' : 'DELETE' })
export const modifierReglagesAnnonces = (commande) => appeler('annonces/reglages', { methode: 'PUT', corps: commande })
