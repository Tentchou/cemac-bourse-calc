import assert from 'node:assert/strict'
import { test } from 'node:test'
import { joursEntre, paiementsDeLaPeriode, parMois, periodeDemandee, prochainPaiement, quantiteSaisie } from './calendrier.js'

const p = (datePaiement, titre = 'T') => ({ datePaiement, titre })
const paiements = [p('2026-12-08', 'A'), p('2026-12-30', 'B'), p('2026-12-30', 'C'), p('2027-03-22', 'D'), p('2027-06-30', 'E')]

test('la page demande 12 mois, du 1er du mois en cours', () => {
  assert.deepEqual(periodeDemandee('2026-12-22'), { du: '2026-12-01', au: '2027-11-30' })
  assert.deepEqual(periodeDemandee('2027-01-31'), { du: '2027-01-01', au: '2027-12-31' })
})

test('une période garde les paiements jusqu’à la fin de son dernier mois', () => {
  assert.deepEqual(paiementsDeLaPeriode(paiements, '2026-12-22', 'mois').map((x) => x.titre), ['A', 'B', 'C'])
  assert.deepEqual(paiementsDeLaPeriode(paiements, '2026-12-22', 'trimestre').map((x) => x.titre), ['A', 'B', 'C'])
  assert.deepEqual(paiementsDeLaPeriode(paiements, '2026-12-22', 'semestre').map((x) => x.titre), ['A', 'B', 'C', 'D'])
  assert.equal(paiementsDeLaPeriode(paiements, '2026-12-22', 'annee').length, 5)
})

test('le prochain paiement ignore ceux déjà versés et réunit ceux du même jour', () => {
  const r = prochainPaiement(paiements, '2026-12-22')
  assert.equal(r.date, '2026-12-30')
  assert.deepEqual(r.paiements.map((x) => x.titre), ['B', 'C'])
  assert.equal(prochainPaiement(paiements, '2026-12-30').date, '2026-12-30')
  assert.equal(prochainPaiement(paiements, '2027-07-01'), null)
})

test('les jours entre deux dates', () => {
  assert.equal(joursEntre('2026-12-22', '2026-12-30'), 8)
  assert.equal(joursEntre('2026-12-31', '2027-01-01'), 1)
})

test('les paiements sont regroupés par mois, dans l’ordre', () => {
  assert.deepEqual(parMois(paiements).map((g) => [g.mois, g.paiements.length]), [['2026-12', 3], ['2027-03', 1], ['2027-06', 1]])
})

test('la quantité saisie reste un entier de 1 à un million', () => {
  assert.equal(quantiteSaisie('100'), 100)
  assert.equal(quantiteSaisie('1 000'), 1000)
  assert.equal(quantiteSaisie(''), 1)
  assert.equal(quantiteSaisie('-5'), 1)
  assert.equal(quantiteSaisie('2.7'), 2)
  assert.equal(quantiteSaisie('99999999'), 1_000_000)
})
