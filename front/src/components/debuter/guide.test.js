import assert from 'node:assert/strict'
import { test } from 'node:test'
import { LEXIQUE } from '../../i18n/debuter.js'
import { actionLaMoinsChere, filtrerLexique, fraisAchat, nominalCourant } from './guide.js'

const titres = [
  { nom: 'SOCAPALM', typeTitre: 'Action', dernierCours: 49000 },
  { nom: 'SCG-Ré', typeTitre: 'Action', dernierCours: 20000 },
  { nom: 'RENAPROV', typeTitre: 'Action', dernierCours: 21500 },
  { nom: 'SANS COURS', typeTitre: 'Action', dernierCours: null },
  { nom: 'ECMR', typeTitre: 'Obligation', nominal: 10000, dernierCours: 100 },
  { nom: 'EOG', typeTitre: 'Obligation', nominal: 10000, dernierCours: 97 },
  { nom: 'AUTRE', typeTitre: 'Obligation', nominal: 1000000, dernierCours: 100 },
]

test("l'action la moins chère, au dernier cours", () => {
  assert.equal(actionLaMoinsChere(titres).nom, 'SCG-Ré')
  assert.equal(actionLaMoinsChere([]), null)
})

test('la valeur nominale la plus courante des obligations', () => {
  assert.equal(nominalCourant(titres), 10000)
  assert.equal(nominalCourant([]), null)
})

test('les frais à l’achat, comme la simulation (arrondis au franc)', () => {
  const frais = { commissionSdb: 0.3, tvaSurSdb: 19.25, commissionBvmac: 0.3 }
  assert.deepEqual(fraisAchat(frais, 100_000), { sdb: 300, tva: 58, bvmac: 300, total: 658, taux: 0.658 })
  assert.equal(fraisAchat(null, 100_000), null)
})

test('le lexique se cherche sans accents', () => {
  assert.ok(filtrerLexique(LEXIQUE.fr, 'echeance').some(([m]) => m === 'Échéance'))
  assert.equal(filtrerLexique(LEXIQUE.fr, '').length, LEXIQUE.fr.length)
  assert.equal(filtrerLexique(LEXIQUE.fr, 'zzz').length, 0)
  assert.equal(LEXIQUE.fr.length, LEXIQUE.en.length)
})
