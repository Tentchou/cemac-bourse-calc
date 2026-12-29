// Référencement et aperçu des liens, ajoutés au build (plugin Vite).
//  - Site public : balises Open Graph et Twitter (image public/apercu.jpg), robots.txt qui autorise
//    tout et sitemap.xml des pages fixes. Google trouve les fiches des titres par les liens de l'accueil.
//    L'adresse canonique, le titre et la description de chaque page sont posés par la page elle-même
//    (src/referencement/useReferencement.js) : une balise fixe ici ferait de chaque page un double de l'accueil.
//  - Site de l'administration (VITE_ESPACE=admin) : « noindex » et robots.txt qui interdit tout.
// L'adresse vient de VITE_SITE_URL (.env.production) ; sans elle (développement), rien n'est ajouté.

/** Pages publiques fixes, dans l'ordre du menu. */
export const PAGES_FIXES = ['/', '/marche', '/calendrier', '/portefeuille', '/debuter', '/methodes', '/annonces', '/a-propos']

const echapper = (texte) => texte.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;')

/** Les balises à ajouter dans <head>. */
export function balises({ url, admin, titre, description }) {
  if (admin) return [{ tag: 'meta', attrs: { name: 'robots', content: 'noindex, nofollow' } }]
  if (!url) return []
  const image = `${url}/apercu.jpg`
  const meta = (attrs) => ({ tag: 'meta', attrs })
  return [
    meta({ property: 'og:type', content: 'website' }),
    meta({ property: 'og:site_name', content: titre }),
    meta({ property: 'og:title', content: titre }),
    meta({ property: 'og:description', content: description }),
    meta({ property: 'og:locale', content: 'fr_FR' }),
    meta({ property: 'og:locale:alternate', content: 'en_US' }),
    meta({ property: 'og:image', content: image }),
    meta({ property: 'og:image:width', content: '1200' }),
    meta({ property: 'og:image:height', content: '630' }),
    meta({ property: 'og:image:alt', content: `${titre} : ${description}` }),
    meta({ name: 'twitter:card', content: 'summary_large_image' }),
    meta({ name: 'twitter:title', content: titre }),
    meta({ name: 'twitter:description', content: description }),
    meta({ name: 'twitter:image', content: image }),
  ]
}

export function robots({ url, admin }) {
  if (admin) return 'User-agent: *\nDisallow: /\n'
  return `User-agent: *\nAllow: /\nDisallow: /api/\n${url ? `\nSitemap: ${url}/sitemap.xml\n` : ''}`
}

export function sitemap(url) {
  const lignes = PAGES_FIXES.map((p) => `  <url><loc>${echapper(url + p)}</loc></url>`)
  return `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${lignes.join('\n')}\n</urlset>\n`
}

/** Lit le titre et la description déjà présents dans index.html (une seule source pour les textes). */
export function lireTextes(html) {
  const titre = /<title>([^<]*)<\/title>/.exec(html)?.[1] ?? ''
  const description = /<meta name="description" content="([^"]*)"/.exec(html)?.[1] ?? ''
  return { titre, description }
}

export default function referencement({ url, admin }) {
  const propre = url?.replace(/\/+$/, '')
  return {
    name: 'cbc-referencement',
    apply: 'build',
    transformIndexHtml(html) {
      return balises({ url: propre, admin, ...lireTextes(html) })
    },
    generateBundle() {
      this.emitFile({ type: 'asset', fileName: 'robots.txt', source: robots({ url: propre, admin }) })
      if (!admin && propre) this.emitFile({ type: 'asset', fileName: 'sitemap.xml', source: sitemap(propre) })
    },
  }
}
