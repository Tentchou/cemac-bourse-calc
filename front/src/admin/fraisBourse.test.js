import assert from 'node:assert/strict'
import { test } from 'node:test'
import { depassePlafond, derniereModification, exempleFrais, saisieDepuis, tauxEnTexte, verifierFrais } from './fraisBourse.js'

const liste = [
  { cle: 'TAUX_COMMISSION_SDB', valeur: 0.3, modifieLe: '2026-12-07T09:12:00Z', modifiePar: 'Roméo' },
  { cle: 'TAUX_COMMISSION_SDB_MAXIMUM', valeur: 0.5, modifieLe: null, modifiePar: null },
  { cle: 'TAUX_TVA_COMMISSION_SDB', valeur: 19.25, modifieLe: '2026-12-01T08:00:00Z', modifiePar: 'Autre' },
  { cle: 'TAUX_COMMISSION_BVMAC', valeur: 0.3, modifieLe: null, modifiePar: null },
  { cle: 'PART_RETROCESSION_COSUMAF', valeur: 10, modifieLe: null, modifiePar: null },
  { cle: 'TAUX_COMMISSION_BR_VENTE', valeur: null, modifieLe: null, modifiePar: null },
]

const saisie = { commissionSdb: '0,30', commissionSdbMaximum: '0,50', tvaSurSdb: '19,25', commissionBvmac: '0,30', partCosumaf: '10', commissionBrVente: '0,1' }

test('taux en texte : entier sans décimale, sinon deux décimales au moins', () => {
  assert.equal(tauxEnTexte(10, 'fr'), '10')
  assert.equal(tauxEnTexte(0.3, 'fr'), '0,30')
  assert.equal(tauxEnTexte(0.125, 'en'), '0.125')
  assert.equal(tauxEnTexte(null, 'fr'), '')
})

test('saisie depuis l’API : un taux absent donne un champ vide', () => {
  assert.deepEqual(saisieDepuis(liste, 'fr'), { ...saisie, commissionBrVente: '' })
})

test('vérification : bornes, vide, 4 décimales, plafond', () => {
  assert.deepEqual(verifierFrais(saisie).commande, {
    commissionSdb: 0.3,
    commissionSdbMaximum: 0.5,
    tvaSurSdb: 19.25,
    commissionBvmac: 0.3,
    partCosumaf: 10,
    commissionBrVente: 0.1,
  })
  const { erreurs } = verifierFrais({ ...saisie, tvaSurSdb: '51', partCosumaf: '', commissionBvmac: '0,12345', commissionBrVente: '-1' })
  assert.deepEqual(erreurs, { tvaSurSdb: 'borne', partCosumaf: 'vide', commissionBvmac: 'borne', commissionBrVente: 'borne' })
  assert.deepEqual(verifierFrais({ ...saisie, commissionSdb: '0,6' }).erreurs, { commissionSdb: 'plafond' })
  assert.equal(depassePlafond({ ...saisie, commissionSdb: '0,6' }), true)
  assert.equal(depassePlafond(saisie), false)
})

test('exemple sur 1 000 000 FCFA : COSUMAF comprise dans BVMAC, BR à la revente seulement', () => {
  assert.deepEqual(exempleFrais(saisie), { sdb: 3000, tva: 578, bvmac: 3000, cosumaf: 300, br: 1000, achat: 6578, vente: 7578 })
  assert.equal(exempleFrais({ ...saisie, commissionBrVente: 'abc' }).br, 0)
})

test('dernière modification : la plus récente, ou rien', () => {
  assert.deepEqual(derniereModification(liste), { le: '2026-12-07T09:12:00Z', par: 'Roméo' })
  assert.equal(derniereModification(liste.map((l) => ({ ...l, modifieLe: null }))), null)
})
