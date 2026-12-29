import assert from 'node:assert/strict'
import { test } from 'node:test'
import { apercuFractionnement, facteurSaisi, verifierFractionnement } from './fractionnement.js'

const LIEN = 'https://www.bvm-ac.org/echos-du-marche/'

test('la saisie : un entier de 2 à 1 000, une date et une adresse complète', () => {
  assert.equal(facteurSaisi('16'), 16)
  assert.deepEqual(['1', '1001', '2,5', '', null].map(facteurSaisi), [null, null, null, null, null])
  assert.deepEqual(verifierFractionnement({ titreId: 'a', facteur: '16', dateEffet: '2027-01-15', lienAvis: ` ${LIEN} ` }), {
    commande: { titreId: 'a', facteur: 16, dateEffet: '2027-01-15', lienAvis: LIEN },
  })
  assert.deepEqual(Object.keys(verifierFractionnement({ facteur: 'x', lienAvis: 'avis' }).erreurs), ['titreId', 'facteur', 'dateEffet', 'lienAvis'])
})

test("l'aperçu : les chiffres de la SEMC, avant et après la division par 16", () => {
  const fiche = { nominal: 10000, dernierCours: 53000, action: { nombreTitres: 192473, dividendes: [{ exercice: 2025, brut: 800 }] } }
  assert.deepEqual(apercuFractionnement(fiche, 16).map((l) => l.apres), [625, 3079568, 3312.5, 50])
  assert.deepEqual(apercuFractionnement({ nominal: null, dernierCours: null, action: { nombreTitres: 10, dividendes: [] } }, 2).map((l) => l.cle), ['nombre'])
  assert.deepEqual(apercuFractionnement(fiche, null), [])
})
