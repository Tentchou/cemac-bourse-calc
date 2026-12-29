// L'aperçu des liens partagés. Une messagerie (WhatsApp, LinkedIn…) lit la page sans exécuter le site : elle ne verrait que
// les balises générales d'index.html. Pour elle seule, le relais remplace ces balises par celles du titre ou de l'annonce,
// demandées à l'API. Un visiteur reçoit la page telle quelle, sans attendre. Logique pure, testée dans apercus.test.js ;
// branchée par functions/titres/[id].js, functions/annonces/[adresse].js et functions/apercus/[[chemin]].js.

import { relayer } from './relais.js'

/** Les robots qui préparent un aperçu. Google n'y est pas : il exécute le site et lit les balises posées par la page. */
const MESSAGERIES = /whatsapp|facebookexternalhit|facebot|linkedinbot|twitterbot|telegrambot|slackbot|discordbot|skypeuripreview|pinterest|redditbot|viber|snapchat/i

/** L'API peut se réveiller lentement ; au-delà, le lien garde l'aperçu général du site. */
export const ATTENTE_MAXIMUM = 6000

const GUID = '[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'
const PAGE = new RegExp(`^/(titres|annonces)/(${GUID})/?$`, 'i')
const IMAGE = new RegExp(`^/apercus/(?:titres|annonces)/${GUID}\\.jpg$`, 'i')

export const estMessagerie = (agent) => MESSAGERIES.test(agent ?? '')

const echapper = (texte) => String(texte).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;')

/** Remplace, dans la page, les balises d'aperçu posées au build (referencement.js) et le titre. */
export function poserApercu(html, { titre, description, image }) {
  const t = echapper(titre)
  const d = echapper(description)
  const valeurs = {
    description: d,
    'og:title': t,
    'og:description': d,
    'og:image': echapper(image),
    'og:image:alt': t,
    'twitter:title': t,
    'twitter:description': d,
    'twitter:image': echapper(image),
  }
  return html
    .replace(/<title>[^<]*<\/title>/, () => `<title>${t}</title>`)
    .replace(/(<meta (?:name|property)="([^"]+)" content=")[^"]*(")/g, (tout, avant, nom, apres) => (Object.hasOwn(valeurs, nom) ? avant + valeurs[nom] + apres : tout))
}

/**
 * La page d'un titre ou d'une annonce. `suite` rend le fichier du site (context.next) ; `envoyer` parle à l'API.
 * Au moindre problème (API lente, titre inconnu), la page part telle quelle.
 */
export async function servirPage(requete, env, suite, envoyer = fetch) {
  const reponse = await suite()
  const adresse = new URL(requete.url)
  const page = PAGE.exec(adresse.pathname)
  if (!page || env.RELAIS_ESPACE === 'admin' || !estMessagerie(requete.headers.get('User-Agent'))) return reponse
  if (requete.method !== 'GET' || !reponse.ok || !reponse.headers.get('Content-Type')?.includes('text/html')) return reponse

  const chemin = `/apercus/${page[1].toLowerCase()}/${page[2].toLowerCase()}`
  const apercu = await lireApercu(new Request(new URL(`/api${chemin}`, adresse), { headers: requete.headers }), env, envoyer)
  if (!apercu) return reponse

  const image = `${adresse.origin}${chemin}.jpg?v=${encodeURIComponent(apercu.version)}`
  const enTetes = new Headers(reponse.headers)
  enTetes.delete('ETag')
  enTetes.delete('Content-Length')
  return new Response(poserApercu(await reponse.text(), { ...apercu, image }), { status: reponse.status, headers: enTetes })
}

async function lireApercu(requete, env, envoyer) {
  try {
    const reponse = await relayer(requete, env, (r) => envoyer(r, { signal: AbortSignal.timeout(ATTENTE_MAXIMUM) }))
    if (!reponse.ok) return null
    const apercu = await reponse.json()
    return apercu?.titre && apercu.description && apercu.version ? apercu : null
  } catch {
    return null
  }
}

/** L'image : /apercus/… au lieu de /api/apercus/…, que robots.txt interdit aux robots. Rien d'autre ne passe par ici. */
export async function servirImage(requete, env, envoyer = fetch) {
  const adresse = new URL(requete.url)
  const lecture = requete.method === 'GET' || requete.method === 'HEAD'
  if (!lecture || !IMAGE.test(adresse.pathname)) return new Response(null, { status: 404 })
  // La version ne sert qu'à changer d'adresse : elle s'arrête ici. L'API ne connaît que GET.
  return relayer(new Request(new URL(`/api${adresse.pathname}`, adresse), { headers: requete.headers }), env, envoyer)
}
