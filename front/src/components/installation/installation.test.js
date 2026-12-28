import assert from 'node:assert/strict'
import { test } from 'node:test'
import { CLE_FERMEE, CLE_VISITES, compterVisite, creerInstallation, telephone } from './installation.js'

const ANDROID = 'Mozilla/5.0 (Linux; Android 15; SM-A155F) AppleWebKit/537.36 Chrome/143.0.0.0 Mobile Safari/537.36'
const IPHONE = 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_6 like Mac OS X) AppleWebKit/605.1.15 Version/18.6 Mobile/15E148 Safari/604.1'
const ORDINATEUR = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/143.0.0.0 Safari/537.36'

function memoire(depart = {}) {
  const m = new Map(Object.entries(depart))
  return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, v) }
}

function fenetre({ agent, visites = '1', installee = false, local = memoire({ [CLE_VISITES]: visites }) }) {
  const f = new EventTarget()
  return Object.assign(f, { navigator: { userAgent: agent }, localStorage: local, sessionStorage: memoire(), matchMedia: () => ({ matches: installee }) })
}

function proposer(f) {
  const e = new Event('beforeinstallprompt', { cancelable: true })
  e.appels = 0
  e.prompt = async () => { e.appels += 1 }
  f.dispatchEvent(e)
  return e
}

test('téléphone reconnu ; ordinateur, tablette et navigateur de Facebook exclus', () => {
  assert.equal(telephone(ANDROID), 'android')
  assert.equal(telephone(IPHONE), 'iphone')
  assert.equal(telephone(ORDINATEUR), null)
  assert.equal(telephone('Mozilla/5.0 (Linux; Android 14; SM-X200) Chrome/143.0.0.0 Safari/537.36'), null)
  assert.equal(telephone(`${IPHONE} [FBAN/FBIOS]`), null)
})

test('une visite compte une fois par onglet', () => {
  const [local, session] = [memoire(), memoire()]
  assert.equal(compterVisite(local, session), 1)
  assert.equal(compterVisite(local, session), 1)
  assert.equal(compterVisite(local, memoire()), 2)
  assert.equal(compterVisite(null, null), 0)
})

test('Android : rien avant la demande du navigateur, puis la carte dès la 2e visite', () => {
  const f = fenetre({ agent: ANDROID })
  const i = creerInstallation(f)
  assert.deepEqual(i.lire(), { mode: null, carte: false })
  const e = proposer(f)
  assert.ok(e.defaultPrevented)
  assert.deepEqual(i.lire(), { mode: 'android', carte: true })
})

test('première visite : seulement l’entrée du menu, pas de carte', () => {
  assert.deepEqual(creerInstallation(fenetre({ agent: IPHONE, visites: '0' })).lire(), { mode: 'iphone', carte: false })
})

test('Android : « Installer » ouvre la fenêtre du téléphone une seule fois', async () => {
  const f = fenetre({ agent: ANDROID })
  const i = creerInstallation(f)
  const e = proposer(f)
  await i.installer()
  await i.installer()
  assert.equal(e.appels, 1)
  assert.equal(i.lire().mode, null)
})

test('la croix ferme la carte pour toujours, le menu garde l’entrée', () => {
  const local = memoire({ [CLE_VISITES]: '2' })
  const i = creerInstallation(fenetre({ agent: IPHONE, local }))
  assert.equal(i.lire().carte, true)
  i.fermerCarte()
  assert.deepEqual(i.lire(), { mode: 'iphone', carte: false })
  assert.equal(local.getItem(CLE_FERMEE), '1')
  assert.equal(creerInstallation(fenetre({ agent: IPHONE, local })).lire().carte, false)
})

test('application déjà installée, ou ordinateur : rien à proposer', () => {
  assert.equal(creerInstallation(fenetre({ agent: IPHONE, installee: true })).lire().mode, null)
  const f = fenetre({ agent: ORDINATEUR })
  const i = creerInstallation(f)
  assert.equal(proposer(f).defaultPrevented, false)
  assert.equal(i.lire().mode, null)
})

test('l’installation terminée fait tout disparaître', () => {
  const f = fenetre({ agent: ANDROID })
  const i = creerInstallation(f)
  proposer(f)
  f.dispatchEvent(new Event('appinstalled'))
  assert.deepEqual(i.lire(), { mode: null, carte: false })
})
