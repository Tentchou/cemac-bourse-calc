import assert from 'node:assert/strict'
import { test } from 'node:test'
import * as format from '../../i18n/format.js'
import { en, fr } from '../../i18n/textes.js'
import { categoriesPresentes, cheminAnnonce, couperEnLignes, direAnnonce, enumerer, lireAdresse, parMois, statutPermis } from './annonces.js'

const preferences = (langue) => ({
  langue,
  t: (cle, v) => format.remplir((langue === 'en' ? en : fr)[cle] ?? cle, v),
  nombre: (v, d) => format.nombre(langue, v, d),
  montant: (v, d) => format.montant(langue, v, d),
  dateLongue: (v) => format.dateLongue(langue, v),
})
const espaces = (s) => s.replace(/[\u00a0\u202f]/g, ' ')
const seance = { cle: 'seance:2026-12-24', categorie: 'Marche', date: '2026-12-24', seance: { dateSeance: '2026-12-24', numeroBulletin: 2667, nombreTransactions: 3, montant: 994500, hausses: 0, baisses: 0, titresEchanges: ['SAFACAM', 'BGFI HC', 'SOCAPALM'] } }
const paiement = { cle: 'paiement:2026-12-30', categorie: 'Paiement', date: '2026-12-28', paiements: { datePaiement: '2026-12-30', titres: ['A', 'B', 'C', 'D', 'E'], avecCapital: true } }
const ecrite = { cle: 'annonce:1', categorie: 'Societe', date: '2026-12-28', redigee: { titre: 'Avis SEMC', texte: 'Texte', titreEn: null, texteEn: null, source: 'BVMAC', lienSource: 'https://www.bvm-ac.org', aLaUne: false, imageId: 'x' } }

test('une séance se dit en une phrase, avec le numéro du bulletin et le lien vers sa page', () => {
  const d = direAnnonce(seance, preferences('fr'))
  assert.equal(espaces(d.titre), 'Séance calme : 3 transactions pour 994 500 FCFA')
  assert.equal(d.texte, 'Titres échangés : SAFACAM, BGFI HC et SOCAPALM. Aucun cours n’a changé.')
  assert.equal(d.source, 'bulletin de la BVMAC n° 2667')
  assert.equal(d.lien.vers, '/marche?date=2026-12-24')
})

test('une séance sans chiffres au bulletin reste lisible', () => {
  const s = { ...seance, seance: { ...seance.seance, nombreTransactions: null, montant: null, numeroBulletin: null, hausses: 1, baisses: 2, titresEchanges: [] } }
  const d = direAnnonce(s, preferences('fr'))
  assert.equal(d.titre, 'Séance partagée')
  assert.equal(d.texte, 'Aucun titre n’a été échangé. 2 titres ont baissé, 1 titre a monté.')
  assert.equal(d.statut.lignes.length, 2)
})

test('un paiement ne dit pas « payé » : il est prévu', () => {
  const d = direAnnonce(paiement, preferences('fr'))
  assert.equal(d.titre, 'Paiements du mercredi 30 décembre 2026 : 5 obligations')
  assert.equal(d.texte, 'Un coupon, et parfois une partie du capital, est prévu pour A, B, C et 2 autres.')
})

test('sans traduction, le visiteur anglais lit le français, annoncé comme tel', () => {
  assert.equal(direAnnonce(ecrite, preferences('en')).titre, 'Avis SEMC')
  assert.equal(direAnnonce(ecrite, preferences('en')).langue, 'fr')
  const traduite = { ...ecrite, redigee: { ...ecrite.redigee, titreEn: 'SEMC notice', texteEn: 'Text' } }
  assert.equal(direAnnonce(traduite, preferences('en')).titre, 'SEMC notice')
  assert.equal(direAnnonce(traduite, preferences('fr')).titre, 'Avis SEMC')
})

test("l'image d'une séance attend l'accord ; les autres non", () => {
  assert.equal(statutPermis(seance, false), false)
  assert.equal(statutPermis(seance, true), true)
  assert.equal(statutPermis(ecrite, false), true)
})

const ID = '01a2c122-7594-7a5b-a391-e20074697ace'

test('chaque annonce a sa page ; son adresse se relit', () => {
  assert.equal(cheminAnnonce({ cle: `annonce:${ID}` }), `/annonces/${ID}`)
  assert.deepEqual(lireAdresse(ID), { cle: `annonce:${ID}`, id: ID })
  assert.equal(cheminAnnonce(seance), '/annonces/seance-2026-12-24')
  assert.deepEqual(lireAdresse('seance-2026-12-24'), { cle: 'seance:2026-12-24', repli: '/marche?date=2026-12-24' })
  assert.equal(lireAdresse('paiement-2026-12-30').repli, '/calendrier')
  assert.deepEqual(lireAdresse(`titre-${ID}`), { cle: `titre:${ID}`, repli: `/titres/${ID}` })
  assert.equal(lireAdresse('nimporte-quoi'), null)
})

test('le fil range par mois ; un paiement est au jour où il est payé', () => {
  const janvier = { ...paiement, cle: 'paiement:2027-01-01', date: '2026-12-30', paiements: { ...paiement.paiements, datePaiement: '2027-01-01' } }
  assert.deepEqual(parMois([janvier, ecrite, paiement, seance]).map((m) => [m.mois, m.annonces.map((a) => a.cle)]), [
    ['2027-01', ['paiement:2027-01-01']],
    ['2026-12', ['paiement:2026-12-30', 'annonce:1', 'seance:2026-12-24']],
  ])
})

test('la ligne du fil est courte', () => {
  const d = direAnnonce(seance, preferences('fr'))
  assert.equal(d.court.titre, 'Séance calme : 3 transactions')
  assert.equal(espaces(d.court.texte), '994 500 FCFA échangés. Aucun cours n’a changé.')
  assert.equal(direAnnonce(paiement, preferences('fr')).court.titre, 'Coupons prévus pour 5 obligations')
})

test('une suite sans traduction reste en français, annoncée comme telle', () => {
  const longue = { ...ecrite, redigee: { ...ecrite.redigee, titreEn: 'Notice', texteEn: 'Text', corps: 'La suite' } }
  const en = direAnnonce(longue, preferences('en'))
  assert.deepEqual([en.titre, en.langue, en.corps, en.langueCorps], ['Notice', undefined, 'La suite', 'fr'])
  assert.equal(direAnnonce({ ...longue, redigee: { ...longue.redigee, corpsEn: 'More' } }, preferences('en')).corps, 'More')
})

test('les pilules suivent les annonces présentes', () => {
  assert.deepEqual(categoriesPresentes([ecrite, seance]), ['Marche', 'Societe'])
})

test('énumérer : un, deux, quatre noms, doublons retirés', () => {
  const { t } = preferences('fr')
  assert.equal(enumerer(['A', 'A'], t), 'A')
  assert.equal(enumerer(['A', 'B'], t), 'A et B')
  assert.equal(enumerer(['A', 'B', 'C', 'D'], t), 'A, B, C et 1 autre')
})

test('couper en lignes : largeur respectée, montant insécable, « … » au-delà du maximum', () => {
  const mesurer = (s) => s.length
  assert.deepEqual(couperEnLignes('un deux trois', 7, 5, mesurer), ['un deux', 'trois'])
  assert.deepEqual(couperEnLignes('pour 994\u00a0500', 8, 5, mesurer), ['pour', '994\u00a0500'])
  assert.deepEqual(couperEnLignes('un deux trois quatre', 7, 2, mesurer), ['un deux', 'trois…'])
})
