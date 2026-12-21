import assert from 'node:assert/strict'
import { test } from 'node:test'
import { depenseMaximale, saisieWouri, verifierWouri } from './reglagesWouri.js'

const bonne = { actif: true, questionsParVisiteur: '5', questionsParAdresse: '30', questionsTotal: '300' }

test('la saisie part des réglages de l’API', () => {
  assert.deepEqual(saisieWouri({ actif: false, questionsParVisiteur: 5, questionsParAdresse: 30, questionsTotal: 300 }), {
    actif: false, questionsParVisiteur: '5', questionsParAdresse: '30', questionsTotal: '300',
  })
})

test('une bonne saisie donne la commande', () => {
  assert.deepEqual(verifierWouri({ ...bonne, questionsTotal: '1 000' }).commande, {
    actif: true, questionsParVisiteur: 5, questionsParAdresse: 30, questionsTotal: 1000,
  })
})

test('les bornes de l’API sont contrôlées', () => {
  assert.equal(verifierWouri({ ...bonne, questionsParVisiteur: '' }).erreurs.questionsParVisiteur, 'vide')
  assert.equal(verifierWouri({ ...bonne, questionsParVisiteur: '0' }).erreurs.questionsParVisiteur, 'borne')
  assert.equal(verifierWouri({ ...bonne, questionsParVisiteur: '101' }).erreurs.questionsParVisiteur, 'borne')
  assert.equal(verifierWouri({ ...bonne, questionsParVisiteur: '2,5' }).erreurs.questionsParVisiteur, 'borne')
  assert.equal(verifierWouri({ ...bonne, questionsTotal: '100001' }).erreurs.questionsTotal, 'borne')
})

test('une adresse ne peut pas avoir moins de questions qu’un visiteur', () => {
  assert.equal(verifierWouri({ ...bonne, questionsParVisiteur: '10', questionsParAdresse: '5' }).erreurs.questionsParAdresse, 'adresse')
})

test('la dépense maximale suit le plafond du site', () => {
  assert.deepEqual(depenseMaximale(bonne), { jour: 300, mois: 9000 })
  assert.equal(depenseMaximale({ ...bonne, questionsTotal: '' }), null)
})
