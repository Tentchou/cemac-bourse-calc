import assert from 'node:assert/strict'
import { test } from 'node:test'
import { balises, robots, sitemap } from './referencement.js'

const TEXTES = { titre: 'CEMAC Bourse Calc', description: 'Coupon couru & rendement' }
const URL_SITE = 'https://site.pages.dev'

test("le site public annonce son image d'aperçu en adresse complète", () => {
  const b = balises({ url: URL_SITE, admin: false, ...TEXTES })
  const valeur = (p) => b.find((x) => x.attrs.property === p || x.attrs.name === p)?.attrs.content
  assert.equal(valeur('og:image'), 'https://site.pages.dev/apercu.png')
  assert.equal(valeur('og:title'), 'CEMAC Bourse Calc')
  assert.equal(valeur('twitter:card'), 'summary_large_image')
  // Pas d'adresse canonique ni d'og:url fixes : la même page HTML sert toutes les adresses.
  assert.equal(b.some((x) => x.attrs.rel === 'canonical' || x.attrs.property === 'og:url'), false)
  assert.equal(b.some((x) => x.attrs.name === 'robots'), false)
})

test("le site de l'administration n'est jamais indexé ni partagé", () => {
  assert.deepEqual(balises({ url: URL_SITE, admin: true, ...TEXTES }), [{ tag: 'meta', attrs: { name: 'robots', content: 'noindex, nofollow' } }])
  assert.equal(robots({ url: URL_SITE, admin: true }), 'User-agent: *\nDisallow: /\n')
})

test("sans adresse (développement), aucune balise de partage", () => {
  assert.deepEqual(balises({ url: undefined, admin: false, ...TEXTES }), [])
})

test('robots.txt du public : tout autorisé sauf /api, avec le sitemap', () => {
  const r = robots({ url: URL_SITE, admin: false })
  assert.match(r, /Allow: \/\n/)
  assert.match(r, /Disallow: \/api\//)
  assert.match(r, /Sitemap: https:\/\/site\.pages\.dev\/sitemap\.xml/)
})

test('le sitemap liste les pages fixes en adresses complètes', () => {
  const s = sitemap(URL_SITE)
  assert.match(s, /<loc>https:\/\/site\.pages\.dev\/<\/loc>/)
  for (const page of ['methodes', 'marche', 'debuter']) assert.match(s, new RegExp(`<loc>https://site\\.pages\\.dev/${page}</loc>`))
})
