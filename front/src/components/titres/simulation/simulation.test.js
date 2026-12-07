import assert from 'node:assert/strict'
import { test } from 'node:test'
import { lignesBilan, lignesFlux, lignesOperation, saisieInitiale, verifierSaisie } from './simulation.js'

const p = {
  t: (cle, v = {}) => `${cle}${Object.keys(v).length ? JSON.stringify(v) : ''}`,
  montant: (v, d = 2) => `${Number(v).toFixed(d)} F`,
  pourcent: (v, d = 2) => `${Number(v).toFixed(d)} %`,
  nombre: (v, d = 2) => Number(v).toFixed(d),
  date: (iso) => iso,
}

const sim = {
  quantite: 10,
  taux: { commissionSdb: 0.3, tvaSurSdb: 19.25, commissionBvmac: 0.3, partCosumaf: 10, commissionBrVente: 0.1 },
  achat: { cours: 98.5, montantBrut: 98500, couponCouru: 3543.84, frais: { commissionSdb: 296, tvaSurSdb: 57, commissionBvmac: 296, dontCosumaf: 30, commissionBr: 0, total: 649 }, total: 102692.84 },
  vente: { cours: 100, montantBrut: 100000, couponCouru: 3543.84, frais: { commissionSdb: 300, tvaSurSdb: 58, commissionBvmac: 300, dontCosumaf: 30, commissionBr: 100, total: 758 }, total: 102785.84 },
  flux: [{ datePaiement: '2026-06-30', coupon: 6500, capital: 0, total: 6500 }],
  decaisse: 102692.84,
  encaisse: 109285.84,
  gain: 6593,
  joursDetention: 365,
  rendementNetAnnuel: 6.42,
}

test('saisie initiale : revente un an plus tard, ou garde si l’échéance est proche', () => {
  const titre = { dernierCours: 98.5, obligation: { dateJouissance: '2025-06-30', dateEcheance: '2030-06-30' } }
  const s = saisieInitiale(titre, 'fr', '2026-12-07')
  assert.equal(s.dateAchat, '2026-12-07')
  assert.equal(s.dateVente, '2027-12-07')
  assert.equal(s.coursAchat, '98,5')
  assert.equal(s.garder, false)
  const proche = saisieInitiale({ dernierCours: 100, obligation: { dateJouissance: '2025-06-30', dateEcheance: '2027-06-30' } }, 'en', '2026-12-07')
  assert.equal(proche.garder, true)
})

test('vérification : la revente n’est envoyée que si on revend ; taux vides non envoyés', () => {
  const base = { dateAchat: '2026-12-07', quantite: '10', coursAchat: '98,50', garder: false, dateVente: '2027-12-07', coursVente: '101', tauxSdb: '0,40', tauxTva: '', tauxBr: '' }
  assert.deepEqual(verifierSaisie(base).demande, { quantite: 10, dateAchat: '2026-12-07', coursAchat: 98.5, dateVente: '2027-12-07', coursVente: 101, tauxSdb: 0.4 })
  assert.deepEqual(verifierSaisie({ ...base, garder: true }).demande, { quantite: 10, dateAchat: '2026-12-07', coursAchat: 98.5, tauxSdb: 0.4 })
  assert.deepEqual(Object.keys(verifierSaisie({ ...base, dateVente: '2026-12-01', quantite: '0', tauxBr: '-1' }).erreurs).sort(), ['dateVente', 'quantite', 'tauxBr'])
})

test('lignes : BR seulement à la vente, COSUMAF en « dont », totaux', () => {
  const achat = lignesOperation(sim.achat, 'achat', sim, p)
  assert.equal(achat.some((l) => l.libelle.startsWith('sim.br{')), false)
  assert.equal(achat.find((l) => l.type === 'dont').valeur, '30 F')
  assert.equal(achat.at(-1).valeur, '102692.84 F')
  const vente = lignesOperation(sim.vente, 'vente', sim, p)
  assert.equal(vente.find((l) => l.libelle.startsWith('sim.br{')).valeur, '− 100 F')
  assert.equal(vente.at(-1).type, 'total')
})

test('flux et bilan', () => {
  assert.equal(lignesFlux(sim, p)[0].valeur, '6500.00 F')
  assert.equal(lignesFlux({ ...sim, flux: [] }, p)[0].libelle, 'sim.aucunFlux')
  const bilan = lignesBilan(sim, p)
  assert.equal(bilan.find((l) => l.cle === 'gain').valeur, '+ 6593.00 F')
  assert.equal(bilan.find((l) => l.cle === 'rendement').valeur, '6.42 %')
  assert.equal(lignesBilan({ ...sim, gain: -12 }, p).find((l) => l.cle === 'gain').positif, false)
})
