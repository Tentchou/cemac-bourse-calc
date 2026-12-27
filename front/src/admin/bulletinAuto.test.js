import assert from 'node:assert/strict'
import { test } from 'node:test'
import { heureDouala, jourDouala, resumerPassage } from './bulletinAuto.js'

test('jour et heure à Douala (UTC+1)', () => {
  assert.equal(jourDouala('2026-12-04T23:30:00Z'), '2026-12-05')
  assert.equal(heureDouala('2026-12-04T16:30:00Z'), '17:30')
})

test('aucun passage : rien à afficher', () => {
  assert.equal(resumerPassage(null), null)
})

test('séances triées, la plus récente en premier ; compte des séances à vérifier', () => {
  const r = resumerPassage(
    {
      le: '2026-12-07T16:30:00Z',
      derniereSeanceEnBase: '2026-12-04',
      erreur: null,
      seances: [
        { dateSeance: '2026-12-02', statut: 'Importee', detail: '' },
        { dateSeance: '2026-12-04', statut: 'AVerifier', detail: '2 écarts' },
        { dateSeance: '2026-12-03', statut: 'Importee', detail: '' },
      ],
    },
    new Date('2026-12-07T20:00:00Z'),
  )
  assert.deepEqual(r.seances.map((s) => s.dateSeance), ['2026-12-04', '2026-12-03', '2026-12-02'])
  assert.equal(r.aVerifier, 1)
  assert.equal(r.aujourdhui, true)
  assert.equal(r.heure, '17:30')
  assert.equal(r.rienDeNouveau, false)
})

test('un lien faux est à vérifier ; une synthèse ajoutée ne l’est pas', () => {
  const r = resumerPassage({
    le: '2026-12-14T16:30:00Z',
    derniereSeanceEnBase: '2026-12-14',
    erreur: null,
    seances: [
      { dateSeance: '2026-12-04', statut: 'LienFaux', detail: 'Lien faux' },
      { dateSeance: '2026-12-02', statut: 'SyntheseAjoutee', detail: 'Indice ajouté' },
    ],
  })
  assert.equal(r.aVerifier, 1)
})

test('une séance importée avec un écart de coupon est réussie : rien à récupérer', () => {
  const r = resumerPassage({ le: '2026-12-27T07:00:00Z', erreur: null, seances: [{ dateSeance: '2026-12-24', statut: 'ImporteeAvecEcart', detail: 'Coupon couru différent' }] })
  assert.equal(r.aVerifier, 0)
})

test('rien de nouveau, ou erreur de lecture du site', () => {
  const vide = resumerPassage({ le: '2026-12-06T07:00:00Z', derniereSeanceEnBase: '2026-12-04', erreur: null, seances: [] }, new Date('2026-12-07T10:00:00Z'))
  assert.equal(vide.rienDeNouveau, true)
  assert.equal(vide.aujourdhui, false)
  const ko = resumerPassage({ le: '2026-12-07T07:00:00Z', derniereSeanceEnBase: null, erreur: 'Site injoignable', seances: [] })
  assert.equal(ko.rienDeNouveau, false)
  assert.equal(ko.erreur, 'Site injoignable')
})
