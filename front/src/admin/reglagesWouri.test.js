import assert from 'node:assert/strict'
import { test } from 'node:test'
import { depasseGratuit, saisieWouri, verifierWouri } from './reglagesWouri.js'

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

test('un plafond au-dessus de l’offre gratuite de Google est signalé', () => {
  assert.equal(depasseGratuit({ ...bonne, questionsTotal: '450' }), false)
  assert.equal(depasseGratuit({ ...bonne, questionsTotal: '1 000' }), false)
  assert.equal(depasseGratuit({ ...bonne, questionsTotal: '1001' }), true)
  assert.equal(depasseGratuit({ ...bonne, questionsTotal: '' }), null)
})
