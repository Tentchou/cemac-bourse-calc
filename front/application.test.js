import assert from 'node:assert/strict'
import { existsSync, readFileSync } from 'node:fs'
import { test } from 'node:test'
import application, { balisesApplication, manifeste } from './application.js'

const TEXTES = { titre: 'CEMAC Bourse Calc', description: 'Coupon couru et rendement' }

/** Largeur et hauteur écrites dans l'en-tête d'un PNG. */
function taillePng(chemin) {
  const octets = readFileSync(chemin)
  return `${octets.readUInt32BE(16)}x${octets.readUInt32BE(20)}`
}

test("l'application s'ouvre en plein écran sur l'accueil", () => {
  const m = manifeste(TEXTES)
  assert.equal(m.name, 'CEMAC Bourse Calc')
  assert.equal(m.display, 'standalone')
  assert.equal(m.start_url, '/')
  assert.ok(m.short_name.length <= 12, 'le nom court doit tenir sous une icône')
})

test('chaque icône annoncée existe, à la bonne taille', () => {
  const { icons } = manifeste(TEXTES)
  for (const { src, sizes } of icons) assert.equal(taillePng(`public${src}`), sizes, src)
  assert.ok(icons.some((i) => i.sizes === '192x192') && icons.some((i) => i.sizes === '512x512'))
  assert.ok(icons.some((i) => i.purpose === 'maskable'))
  const iphone = balisesApplication().find((b) => b.attrs.rel === 'apple-touch-icon').attrs.href
  assert.ok(existsSync(`public${iphone}`))
})

test("le site de l'administration ne s'installe pas", () => {
  assert.equal(application({ admin: true }), null)
  assert.equal(application({ admin: false }).name, 'cbc-application')
})
