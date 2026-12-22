import assert from 'node:assert/strict'
import { test } from 'node:test'
import { libelleRemboursement } from './remboursement.js'

const amorti = (differeMois) => libelleRemboursement({ modeRemboursement: 'AmortissementConstant', differeMois })

test('le différé se dit en années, ou en mois quand il ne fait pas des années entières', () => {
  assert.deepEqual(amorti(12), { cle: 'remb.differe.an' })
  assert.deepEqual(amorti(24), { cle: 'remb.differe.ans', n: 2 })
  assert.deepEqual(amorti(3), { cle: 'remb.differe.mois', n: 3 })
})

test('sans différé, in fine et action', () => {
  assert.deepEqual(amorti(0), { cle: 'remb.sansDiffere' })
  assert.deepEqual(libelleRemboursement({ modeRemboursement: 'InFine', differeMois: 0 }), { cle: 'remb.inFine' })
  assert.equal(libelleRemboursement({ modeRemboursement: null, differeMois: null }), null)
})
