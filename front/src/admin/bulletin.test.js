import assert from 'node:assert/strict'
import { test } from 'node:test'
import { commandeSeance, filtrerBulletin, nouvellesActions, resumerBulletin } from './bulletin.js'

const identique = { identique: true, ecart: 0 }
const ecart = { identique: false, ecart: 0.01 }
const lignes = [
  { isin: 'CM0000020305', titreId: 'a', coursCloture: 100, volume: 0, couponCouruPublie: 186.99, controle: identique, probleme: null },
  { isin: 'GA0000020503', titreId: 'b', coursCloture: 100, volume: 0, couponCouruPublie: 495.21, controle: ecart, probleme: null },
  { isin: 'CM0000010017', titreId: 'c', coursCloture: 38500, volume: 11, couponCouruPublie: null, controle: null, probleme: null },
  { isin: 'GA0000020677', titreId: null, coursCloture: 100, volume: 0, couponCouruPublie: 12.33, controle: null, probleme: 'Titre inconnu' },
]

test('résumé : lus, contrôlés, identiques, écarts, problèmes, transactions', () => {
  assert.deepEqual(resumerBulletin({ lignes }), { lus: 4, controles: 2, identiques: 1, ecarts: 1, problemes: 1, transactions: 1 })
  assert.deepEqual(resumerBulletin(null), { lus: 0, controles: 0, identiques: 0, ecarts: 0, problemes: 0, transactions: 0 })
})

test('filtres du tableau', () => {
  assert.equal(filtrerBulletin(lignes, 'tout').length, 4)
  assert.deepEqual(filtrerBulletin(lignes, 'ecarts').map((l) => l.isin), ['GA0000020503'])
  assert.deepEqual(filtrerBulletin(lignes, 'problemes').map((l) => l.isin), ['GA0000020677'])
  assert.deepEqual(filtrerBulletin(lignes, 'transactions').map((l) => l.isin), ['CM0000010017'])
})

const renaprov = { isin: 'CM0000010082', nom: 'RENAPROV', emetteur: 'RENAPROV FINANCE S.A', emetteurId: null, paysCode: 'CM', nombreTitres: 558919 }

test('commande de la séance : seulement si le bulletin est importable ; nouvelles actions puis tous les cours', () => {
  assert.equal(commandeSeance({ importable: false, lignes }), null)
  const ok = [...lignes.slice(0, 3), { isin: 'CM0000010082', titreId: null, coursCloture: 21500, volume: 27, couponCouruPublie: null, probleme: null, nouvelleAction: renaprov }]
  const commande = commandeSeance({ importable: true, dateSeance: '2026-12-11', lignes: ok })
  assert.equal(commande.dateSeance, '2026-12-11')
  assert.deepEqual(commande.nouvellesActions, [renaprov])
  assert.deepEqual(commande.cours[2], { titreId: 'c', isin: 'CM0000010017', coursCloture: 38500, volume: 11, couponCouruPublie: null })
  assert.deepEqual(commande.cours[3], { titreId: null, isin: 'CM0000010082', coursCloture: 21500, volume: 27, couponCouruPublie: null })
  assert.deepEqual(nouvellesActions({ lignes }), [])
})

test('commande de la séance : le numéro et la synthèse du bulletin vont avec', () => {
  const synthese = { indice: 1115.35, variationIndice: 0, nombreTransactions: 5, valeurActions: 1018000, valeurObligations: 0 }
  const commande = commandeSeance({ importable: true, dateSeance: '2026-12-11', numero: 2658, synthese, lignes: [] })
  assert.equal(commande.numeroBulletin, 2658)
  assert.deepEqual(commande.synthese, synthese)
  const sansNumero = commandeSeance({ importable: true, dateSeance: '2026-12-11', numero: null, synthese, lignes: [] })
  assert.equal(sansNumero.numeroBulletin, null)
  assert.equal(sansNumero.synthese, null)
})
