import assert from 'node:assert/strict'
import { test } from 'node:test'
import { afficheParDefaut, barres, lienCalcul, points, suivant } from './regles.js'

test('le défilement tourne en boucle, dans les deux sens', () => {
  assert.equal(suivant(4, 1, 5), 0)
  assert.equal(suivant(0, -1, 5), 4)
  assert.equal(suivant(0, 1, 1), 0)
  assert.equal(suivant(0, 1, 0), 0)
})

test('l’affiche par défaut donne les vrais chiffres de l’ECMR à la séance du 20/11/2026', () => {
  const [{ obligation, dateSeance }] = afficheParDefaut()
  assert.equal(dateSeance, '2026-11-20')
  assert.equal(obligation.prixPleinCoupon, 618698.63)
  assert.equal(obligation.rendementActuariel.toFixed(2), '6.21')
  assert.deepEqual(obligation.paiements, [
    { annee: 2027, coupon: 37500, capital: 200000 },
    { annee: 2028, coupon: 25000, capital: 200000 },
    { annee: 2029, coupon: 12500, capital: 200000 },
  ])
})

test('les barres gardent les proportions des montants', () => {
  const [a, b] = barres([{ annee: 2027, coupon: 50, capital: 150 }, { annee: 2028, coupon: 0, capital: 100 }], 100)
  assert.deepEqual(a, { annee: 2027, total: 200, coupon: 25, capital: 75 })
  assert.deepEqual(b, { annee: 2028, total: 100, coupon: 0, capital: 50 })
  assert.deepEqual(barres([]), [])
})

test('les points allumés font exactement le rendement', () => {
  const p = points(4.79)
  assert.equal(p.length, 100)
  assert.deepEqual(p.slice(0, 4), [1, 1, 1, 1])
  assert.equal(p[4].toFixed(2), '0.79')
  assert.equal(p[5], 0)
  assert.equal(points(130).filter((x) => x === 1).length, 100)
})

test('le lien reprend la saisie d’une obligation, et la seule fiche d’une action', () => {
  const obligation = { id: 'a1', cours: 98.5, dateSeance: '2026-12-24', obligation: { quantite: 100 } }
  assert.equal(lienCalcul(obligation), '/titres/a1?date=2026-12-24&quantite=100&cours=98.5')
  assert.equal(lienCalcul({ id: 'b2', cours: 48500, dateSeance: '2026-12-24', obligation: null }), '/titres/b2')
  assert.equal(lienCalcul({ ...obligation, id: null }), null)
})
