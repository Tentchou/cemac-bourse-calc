import assert from 'node:assert/strict'
import { test } from 'node:test'
import {
  CLE_PORTEFEUILLE,
  LIGNES_MAXIMUM,
  calculerPortefeuille,
  divisionADemander,
  ecrireLignes,
  enregistrerLigne,
  lireLignes,
  periodeSuivie,
  prixSaisi,
  repondreDivision,
  retirerLigne,
} from './portefeuille.js'

const ID = (n) => `00000000-0000-0000-0000-${String(n).padStart(12, '0')}`
const SEMC = { id: ID(1), nom: 'SEMC', typeTitre: 'Action', dernierCours: 53000, dateDernierCours: '2026-12-21' }
const SOCAPALM = { id: ID(2), nom: 'SOCAPALM', typeTitre: 'Action', dernierCours: 48500, dateDernierCours: '2026-12-21' }
const ACEP = { id: ID(3), nom: 'ACEP 7% BRUT 2024-2027', typeTitre: 'Obligation', dernierCours: 100, dateDernierCours: '2026-12-21' }
const ECMR = { id: ID(4), nom: 'ECMR 6,75% NET 2023-2029', typeTitre: 'Obligation', dernierCours: 99, dateDernierCours: '2026-12-21' }
const paie = (titre, datePaiement, nominalDebutParTitre, coupon, capital) => ({
  titreId: titre.id, titre: titre.nom, datePaiement, nominalDebutParTitre,
  couponParTitre: coupon, capitalParTitre: capital, totalParTitre: coupon + capital,
})
// Vrais échéanciers vus le 22/12/2026.
const PAIEMENTS = [
  paie(ACEP, '2026-12-30', 6000, 210, 2000),
  paie(ECMR, '2027-06-23', 10000, 675, 3333.33),
  paie(ACEP, '2027-06-30', 4000, 140, 2000),
]

function stockage(initial = {}) {
  const valeurs = { ...initial }
  return {
    getItem: (c) => valeurs[c] ?? null,
    setItem: (c, v) => { valeurs[c] = String(v) },
    removeItem: (c) => { delete valeurs[c] },
    valeurs,
  }
}

test('le portefeuille s’enregistre et se relit dans le navigateur', () => {
  const s = stockage()
  ecrireLignes(s, [{ titreId: SEMC.id, quantite: 20, prix: 50000 }, { titreId: ACEP.id, quantite: 8 }])
  assert.deepEqual(lireLignes(s), [{ titreId: SEMC.id, quantite: 20, prix: 50000 }, { titreId: ACEP.id, quantite: 8 }])
  ecrireLignes(s, [])
  assert.equal(s.valeurs[CLE_PORTEFEUILLE], undefined)
})

test('un contenu abîmé ou bloqué donne un portefeuille vide, et les lignes invalides sont écartées', () => {
  assert.deepEqual(lireLignes(stockage({ [CLE_PORTEFEUILLE]: '{pas du json' })), [])
  assert.deepEqual(lireLignes(stockage({ [CLE_PORTEFEUILLE]: JSON.stringify({ v: 99, lignes: [] }) })), [])
  assert.deepEqual(lireLignes({ getItem: () => { throw new Error('bloqué') } }), [])
  const lignes = [
    { titreId: SEMC.id, quantite: 2 },
    { titreId: SEMC.id, quantite: 5 }, // doublon
    { titreId: 'pas-un-id', quantite: 1 },
    { titreId: SOCAPALM.id, quantite: 0 },
    { titreId: ACEP.id, quantite: 1.5 },
    { titreId: ECMR.id, quantite: 3, prix: -4 }, // prix ignoré
  ]
  assert.deepEqual(lireLignes(stockage({ [CLE_PORTEFEUILLE]: JSON.stringify({ v: 1, lignes }) })), [
    { titreId: SEMC.id, quantite: 2 },
    { titreId: ECMR.id, quantite: 3 },
  ])
})

test('un titre n’apparaît qu’une fois : l’enregistrer à nouveau le remplace', () => {
  let l = enregistrerLigne([], { titreId: SEMC.id, quantite: 2 })
  l = enregistrerLigne(l, { titreId: ACEP.id, quantite: 8 })
  l = enregistrerLigne(l, { titreId: SEMC.id, quantite: 20, prix: 50000 })
  assert.deepEqual(l, [{ titreId: SEMC.id, quantite: 20, prix: 50000 }, { titreId: ACEP.id, quantite: 8 }])
  assert.deepEqual(retirerLigne(l, SEMC.id), [{ titreId: ACEP.id, quantite: 8 }])
  const plein = Array.from({ length: LIGNES_MAXIMUM }, (_, i) => ({ titreId: ID(100 + i), quantite: 1 }))
  assert.equal(enregistrerLigne(plein, { titreId: SEMC.id, quantite: 1 }).length, LIGNES_MAXIMUM)
})

test('la période suivie va d’aujourd’hui à la veille du même jour dans un an', () => {
  assert.deepEqual(periodeSuivie('2026-12-22'), { du: '2026-12-22', au: '2027-12-21' })
  assert.deepEqual(periodeSuivie('2027-03-01'), { du: '2027-03-01', au: '2028-02-29' })
})

test('valeur, part des obligations, à recevoir et gain : les chiffres de la maquette', () => {
  const lignes = [
    { titreId: SEMC.id, quantite: 20, prix: 50000 },
    { titreId: SOCAPALM.id, quantite: 10, prix: 50000 },
    { titreId: ECMR.id, quantite: 10 },
    { titreId: ACEP.id, quantite: 8 },
  ]
  const r = calculerPortefeuille(lignes, [SEMC, SOCAPALM, ACEP, ECMR], PAIEMENTS, '2026-12-22')
  assert.equal(r.totalActions, 1_060_000 + 485_000)
  // Obligation : cours en % du capital restant (ECMR 99 % de 10 000 ; ACEP 100 % de 6 000, déjà amortie).
  assert.equal(r.totalObligations, 99_000 + 48_000)
  assert.equal(r.total, 1_692_000)
  assert.equal(r.gain, 60_000 - 15_000)
  assert.equal(Math.round(r.aRecevoir), 17_680 + 40_083 + 17_120)
  assert.deepEqual(r.paiements.map((p) => p.datePaiement), ['2026-12-30', '2027-06-23', '2027-06-30'])
  assert.equal(r.dateCours, '2026-12-21')
})

test('sans prix noté, pas de gain ; un titre disparu sort des totaux ; un capital inconnu n’est pas deviné', () => {
  const sansPrix = calculerPortefeuille([{ titreId: SEMC.id, quantite: 1 }], [SEMC], [], '2026-12-22')
  assert.equal(sansPrix.gain, null)

  const radie = calculerPortefeuille([{ titreId: ID(9), quantite: 5 }, { titreId: SEMC.id, quantite: 1 }], [SEMC], [], '2026-12-22')
  assert.equal(radie.details[0].titre, null)
  assert.equal(radie.total, 53_000)

  const sansPaiement = calculerPortefeuille([{ titreId: ECMR.id, quantite: 2 }], [ECMR], [], '2026-12-22')
  assert.equal(sansPaiement.details[0].valeur, null)
  assert.equal(sansPaiement.total, 0)
})

test('le prix saisi accepte les espaces et la virgule, refuse le vide et le négatif', () => {
  assert.equal(prixSaisi('50 000'), 50000)
  assert.equal(prixSaisi('98,5'), 98.5)
  assert.equal(prixSaisi(''), null)
  assert.equal(prixSaisi('-3'), null)
  assert.equal(prixSaisi('abc'), null)
})

test('une action divisée : la question est posée une fois, et la valeur ne change pas', () => {
  const division = { facteur: 16, dateEffet: '2027-01-15' }
  const titre = { ...SEMC, dernierCours: 3312.5, fractionnements: [division] }
  const ligne = { titreId: SEMC.id, quantite: 10, prix: 50000 }

  assert.equal(divisionADemander(SEMC, ligne), null)
  assert.deepEqual(divisionADemander(titre, ligne), division)

  const oui = repondreDivision(ligne, division, true)
  assert.deepEqual(oui, { titreId: SEMC.id, quantite: 160, prix: 3125, divisionVue: '2027-01-15' })
  assert.equal(oui.quantite * titre.dernierCours, 10 * 53000)
  assert.equal(divisionADemander(titre, oui), null)

  const non = repondreDivision(ligne, division, false)
  assert.deepEqual(non, { ...ligne, divisionVue: '2027-01-15' })
  assert.equal(divisionADemander(titre, non), null)

  // Sans réponse, aucune valeur ni perte n'est inventée.
  const attente = calculerPortefeuille([ligne], [titre], [], '2027-01-20')
  assert.equal(attente.aRepondre, true)
  assert.deepEqual([attente.details[0].valeur, attente.gain], [null, null])
  const apres = calculerPortefeuille([oui], [titre], [], '2027-01-20')
  assert.deepEqual([apres.aRepondre, apres.total, apres.gain], [false, 530_000, 30_000])

  // Une seconde division se demande à part ; deux divisions jamais vues se demandent ensemble.
  const deux = { ...titre, fractionnements: [{ facteur: 2, dateEffet: '2028-01-10' }, division] }
  assert.deepEqual(divisionADemander(deux, oui), { facteur: 2, dateEffet: '2028-01-10' })
  assert.deepEqual(divisionADemander(deux, ligne), { facteur: 32, dateEffet: '2028-01-10' })
})

test('la réponse à une division est gardée sur l’appareil, même au-delà de la quantité permise à la saisie', () => {
  let contenu = null
  const stockage = { getItem: () => contenu, setItem: (_, v) => { contenu = v } }
  const ligne = { titreId: SEMC.id, quantite: 16_000_000, prix: 3125, divisionVue: '2027-01-15' }
  ecrireLignes(stockage, [ligne])
  assert.deepEqual(lireLignes(stockage), [ligne])
  ecrireLignes(stockage, [{ ...ligne, divisionVue: 'hier' }])
  assert.equal(lireLignes(stockage)[0].divisionVue, undefined)
})
