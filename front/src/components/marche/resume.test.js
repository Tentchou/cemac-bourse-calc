import assert from 'node:assert/strict'
import { test } from 'node:test'
import { fr } from '../../i18n/textes.js'
import * as format from '../../i18n/format.js'
import { contenuImage, humeur, montantTotal, phraseDuJour } from './resume.js'

const preferences = {
  t: (cle, valeurs) => format.remplir(fr[cle] ?? cle, valeurs),
  nombre: (v, d) => format.nombre('fr', v, d),
  montant: (v, d) => format.montant('fr', v, d),
  pourcent: (v, d) => format.pourcent('fr', v, d),
  dateLongue: (iso) => format.dateLongue('fr', iso),
}
const sp = (s) => s.replace(/\s/g, ' ')

// Séance du 09/12/2026 (bulletin n° 2656).
const le09 = {
  dateSeance: '2026-12-09', hausses: 0, baisses: 2, volumeTotal: 16, montantActions: 1_089_750, montantObligations: 10_345,
  indice: 1115.35, variationIndice: -0.69,
  mouvements: [
    { nom: 'LA REGIONALE', variation: -10 },
    { nom: 'BGFI HC', variation: -1.15 },
  ],
}

test('humeur de la séance', () => {
  assert.equal(humeur(le09), 'baisse')
  assert.equal(humeur({ ...le09, hausses: 1, baisses: 0 }), 'hausse')
  assert.equal(humeur({ ...le09, hausses: 1 }), 'mixte')
  assert.equal(humeur({ ...le09, mouvements: [] }), 'calme')
})

test('la phrase du jour, en mots simples', () => {
  assert.equal(sp(phraseDuJour(le09, preferences)), '2 titres ont baissé, aucun n’a monté. 16 titres échangés pour 1 100 095 FCFA.')
  const calme = { ...le09, mouvements: [], hausses: 0, baisses: 0, volumeTotal: 23, montantActions: 1_018_000, montantObligations: 0 }
  assert.equal(sp(phraseDuJour(calme, preferences)), 'Aucun cours n’a changé. 23 titres échangés pour 1 018 000 FCFA.')
  assert.equal(sp(phraseDuJour({ ...calme, volumeTotal: 0 }, preferences)), 'Aucun cours n’a changé. Aucun titre n’a été échangé.')
  assert.equal(sp(phraseDuJour({ ...le09, hausses: 3, baisses: 1, montantObligations: null }, preferences)), '3 titres ont monté, 1 titre a baissé. 16 titres échangés.')
})

test('montant total : null si une part manque', () => {
  assert.equal(montantTotal(le09), 1_100_095)
  assert.equal(montantTotal({ ...le09, montantObligations: null }), null)
})

test("l'image à partager reprend les chiffres de la séance", () => {
  const image = contenuImage(le09, preferences)
  assert.equal(image.titre, 'Séance en baisse')
  assert.equal(sp(image.indice.valeur), '1 115,35')
  assert.equal(sp(image.indice.variation), '−0,69 %')
  assert.deepEqual(image.lignes.map((l) => [l.nom, sp(l.texte), l.sens]), [['LA REGIONALE', '−10,00 %', -1], ['BGFI HC', '−1,15 %', -1]])
  assert.equal(sp(image.echanges.montant), '1 100 095 FCFA')
  assert.equal(image.echanges.texte, '16 titres échangés')
  assert.equal(contenuImage({ ...le09, indice: null }, preferences).indice, null)
})

test('une action divisée est dite comme telle, pas comme une baisse', () => {
  const r = { ...le09, mouvements: [], hausses: 0, baisses: 0, volumeTotal: 0, divisions: [{ nom: 'SEMC', facteur: 16 }] }
  assert.equal(sp(phraseDuJour(r, preferences)), 'Aucun cours n’a changé. Aucun titre n’a été échangé. SEMC a été divisée par 16 : ce n’est pas une baisse.')
})
