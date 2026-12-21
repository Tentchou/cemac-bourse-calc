import assert from 'node:assert/strict'
import { test } from 'node:test'
import {
  QUESTION_MAXIMUM, ROLES, STATUTS, amorceAMontrer, historiquePourApi, identifiantVisiteur,
  liensSurs, marquerAmorceVue, pointsCompteur, questionValide,
} from './conversation.js'

const stockage = () => {
  const m = new Map()
  return { getItem: (k) => m.get(k) ?? null, setItem: (k, v) => m.set(k, String(v)) }
}
const GUID = '6f1f6a4e-2c1a-4d3b-9a77-1c2d3e4f5a6b'

test('le visiteur garde le même identifiant d’une visite à l’autre', () => {
  const s = stockage()
  assert.equal(identifiantVisiteur(s, () => GUID), GUID)
  assert.equal(identifiantVisiteur(s, () => 'autre'), GUID)
})

test('un identifiant abîmé dans le stockage est remplacé', () => {
  const s = stockage()
  s.setItem('cbc-wouri-visiteur', 'pas-un-guid')
  assert.equal(identifiantVisiteur(s, () => GUID), GUID)
})

test('l’amorce ne revient plus une fois vue', () => {
  const s = stockage()
  assert.equal(amorceAMontrer(s), true)
  marquerAmorceVue(s)
  assert.equal(amorceAMontrer(s), false)
})

test('une question vide ou trop longue n’est pas envoyée', () => {
  assert.equal(questionValide('  Bonjour ?  '), 'Bonjour ?')
  assert.equal(questionValide('   '), null)
  assert.equal(questionValide('a'.repeat(QUESTION_MAXIMUM)), 'a'.repeat(QUESTION_MAXIMUM))
  assert.equal(questionValide('a'.repeat(QUESTION_MAXIMUM + 1)), null)
})

test('seules les vraies questions et réponses gardent le fil, les 6 dernières', () => {
  const messages = [
    ...Array.from({ length: 4 }, (_, i) => ({ role: ROLES.visiteur, texte: `q${i}` })),
    { role: ROLES.wouri, texte: 'revenez demain', statut: STATUTS.quota },
    { role: ROLES.wouri, texte: 'r', statut: STATUTS.repondu },
    { role: ROLES.visiteur, texte: 'q4' },
    { role: ROLES.visiteur, texte: 'x'.repeat(3000) },
  ]
  const h = historiquePourApi(messages)
  assert.equal(h.length, 6)
  assert.deepEqual(h.map((m) => m.texte.slice(0, 2)), ['q1', 'q2', 'q3', 'r', 'q4', 'xx'])
  assert.equal(h.at(-1).texte.length, 2000)
})

test('un lien hors du site n’est jamais affiché', () => {
  const l = liensSurs([
    { libelle: 'Marché', chemin: '/marche' },
    { libelle: 'Piège', chemin: 'https://exemple.com' },
    { libelle: 'Admin', chemin: '/admin' },
    { libelle: 'Fiche', chemin: `/titres/${GUID}` },
  ])
  assert.deepEqual(l.map((x) => x.chemin), ['/marche', `/titres/${GUID}`])
})

test('le compteur montre les questions qui restent', () => {
  assert.deepEqual(pointsCompteur(2, 5), [true, true, false, false, false])
  assert.deepEqual(pointsCompteur(0, 5), [false, false, false, false, false])
})
