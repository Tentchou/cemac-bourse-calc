import assert from 'node:assert/strict'
import { test } from 'node:test'
import { marquerVisiteVue, relancerVisite, visiteAMontrer } from './visite.js'

const memoire = () => {
  const m = new Map()
  return { getItem: (c) => m.get(c) ?? null, setItem: (c, v) => m.set(c, v), removeItem: (c) => m.delete(c) }
}

test('la visite se montre une fois, puis se relance à la demande', () => {
  const s = memoire()
  assert.equal(visiteAMontrer(s), true)
  marquerVisiteVue(s)
  assert.equal(visiteAMontrer(s), false)
  relancerVisite(s)
  assert.equal(visiteAMontrer(s), true)
})

test('stockage bloqué : la visite ne s’impose pas', () => {
  const bloque = { getItem: () => { throw new Error('bloqué') }, setItem: () => { throw new Error('bloqué') }, removeItem: () => {} }
  assert.equal(visiteAMontrer(bloque), false)
  assert.doesNotThrow(() => marquerVisiteVue(bloque))
})
