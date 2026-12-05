import assert from 'node:assert/strict'
import { test } from 'node:test'
import { creerSuiviPresence, identifiantOnglet, INTERVALLE_PRESENCE } from './suiviPresence.js'

function fausseePage(visible = true) {
  const ecouteurs = new Set()
  return {
    visibilityState: visible ? 'visible' : 'hidden',
    addEventListener: (_, f) => ecouteurs.add(f),
    removeEventListener: (_, f) => ecouteurs.delete(f),
    changer(etat) {
      this.visibilityState = etat
      ecouteurs.forEach((f) => f())
    },
    ecouteurs,
  }
}

const attendre = () => new Promise((r) => setImmediate(r))

test("le nombre arrive au démarrage, puis toutes les 60 s tant que l'onglet est visible", async (t) => {
  t.mock.timers.enable({ apis: ['setInterval'] })
  const envois = []
  const reponses = [3, 5]
  const page = fausseePage()
  const suivi = creerSuiviPresence({ envoyer: async (id) => (envois.push(id), reponses.shift()), page, tirer: () => 'onglet-1' })

  const arreter = suivi.demarrer()
  await attendre()
  assert.equal(suivi.lire(), 3)
  t.mock.timers.tick(INTERVALLE_PRESENCE)
  await attendre()
  assert.equal(suivi.lire(), 5)
  assert.deepEqual(envois, ['onglet-1', 'onglet-1'])

  arreter()
  t.mock.timers.tick(INTERVALLE_PRESENCE * 3)
  assert.equal(envois.length, 2)
  assert.equal(page.ecouteurs.size, 0)
})

test("onglet caché : aucun signal ; il reprend dès qu'il redevient visible", async (t) => {
  t.mock.timers.enable({ apis: ['setInterval'] })
  let envois = 0
  const page = fausseePage(false)
  const suivi = creerSuiviPresence({ envoyer: async () => (envois += 1, 2), page, tirer: () => 'x' })
  const arreter = suivi.demarrer()
  t.mock.timers.tick(INTERVALLE_PRESENCE * 2)
  assert.equal(envois, 0)
  page.changer('visible')
  await attendre()
  assert.equal(envois, 1)
  assert.equal(suivi.lire(), 2)
  arreter()
})

test("API en panne : le compteur se cache (null), sans erreur", async () => {
  const suivi = creerSuiviPresence({ envoyer: async () => { throw new Error('502') }, page: fausseePage(), tirer: () => 'x' })
  const arreter = suivi.demarrer()
  await attendre()
  assert.equal(suivi.lire(), null)
  arreter()
})

test('plusieurs écrans démarrent le suivi : un seul signal à la fois', async (t) => {
  t.mock.timers.enable({ apis: ['setInterval'] })
  let envois = 0
  const suivi = creerSuiviPresence({ envoyer: async () => (envois += 1, 1), page: fausseePage(), tirer: () => 'x' })
  const a = suivi.demarrer()
  const b = suivi.demarrer()
  await attendre()
  assert.equal(envois, 1)
  a()
  t.mock.timers.tick(INTERVALLE_PRESENCE)
  await attendre()
  assert.equal(envois, 2) // b tourne encore
  b()
})

test("l'identifiant reste le même dans l'onglet, et survit à un stockage refusé", () => {
  const memoire = new Map()
  const stockage = { getItem: (k) => memoire.get(k) ?? null, setItem: (k, v) => memoire.set(k, v) }
  let n = 0
  const tirer = () => `id-${(n += 1)}`
  assert.equal(identifiantOnglet(stockage, tirer), 'id-1')
  assert.equal(identifiantOnglet(stockage, tirer), 'id-1')
  const refuse = { getItem: () => { throw new Error('refusé') }, setItem: () => { throw new Error('refusé') } }
  assert.equal(identifiantOnglet(refuse, tirer), 'id-2')
})
