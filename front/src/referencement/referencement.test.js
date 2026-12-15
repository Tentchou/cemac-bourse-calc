import assert from 'node:assert/strict'
import { test } from 'node:test'
import { adresseCanonique, titreDocument } from './referencement.js'

test('le titre de la page, puis le nom du site', () => {
  assert.equal(titreDocument('Le marché aujourd’hui'), 'Le marché aujourd’hui · CEMAC Bourse Calc')
  assert.equal(titreDocument(null), 'CEMAC Bourse Calc')
})

test("l'adresse canonique : sans paramètres ni « / » final", () => {
  const o = 'https://cemac-bourse-calc.pages.dev'
  assert.equal(adresseCanonique(o, '/'), `${o}/`)
  assert.equal(adresseCanonique(o, '/marche/'), `${o}/marche`)
  assert.equal(adresseCanonique(o, '/titres/01a1fecc-27cd-7e87-8dcd-621937963201'), `${o}/titres/01a1fecc-27cd-7e87-8dcd-621937963201`)
})
