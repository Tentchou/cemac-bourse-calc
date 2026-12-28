// Le site public s'installe comme une application sur le téléphone (plugin Vite, au build).
//  - manifest.webmanifest : nom, icônes, ouverture en plein écran.
//  - balises : le lien vers ce fichier, et l'icône et le nom que lit l'iPhone.
// Le site de l'administration (VITE_ESPACE=admin) n'en a pas : il ne s'installe pas.
// Pas de « service worker » : le site a toujours besoin d'internet, et rien d'ancien ne reste en mémoire.

import { lireTextes } from './referencement.js'

export const FICHIER = 'manifest.webmanifest'

export function manifeste({ titre, description }) {
  return {
    id: '/',
    name: titre,
    short_name: 'Bourse Calc',
    description,
    lang: 'fr',
    start_url: '/',
    scope: '/',
    display: 'standalone',
    background_color: '#F7F5EF',
    theme_color: '#14213D',
    icons: [
      { src: '/icones/icone-192.png', sizes: '192x192', type: 'image/png' },
      { src: '/icones/icone-512.png', sizes: '512x512', type: 'image/png' },
      // Sans coins ronds : Android la découpe à la forme choisie sur le téléphone.
      { src: '/icones/icone-pleine-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
    ],
  }
}

export function balisesApplication() {
  return [
    { tag: 'link', attrs: { rel: 'manifest', href: `/${FICHIER}` } },
    { tag: 'link', attrs: { rel: 'apple-touch-icon', href: '/icones/icone-iphone-180.png' } },
    { tag: 'meta', attrs: { name: 'apple-mobile-web-app-title', content: 'Bourse Calc' } },
  ]
}

export default function application({ admin }) {
  if (admin) return null
  // Le nom et la description viennent d'index.html (une seule source pour les textes).
  let textes = {}
  return {
    name: 'cbc-application',
    apply: 'build',
    transformIndexHtml(html) {
      textes = lireTextes(html)
      return balisesApplication()
    },
    generateBundle: {
      order: 'post',
      handler() {
        this.emitFile({ type: 'asset', fileName: FICHIER, source: JSON.stringify(manifeste(textes), null, 2) })
      },
    },
  }
}
