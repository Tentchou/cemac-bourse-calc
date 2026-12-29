import assert from 'node:assert/strict'
import { test } from 'node:test'
import * as format from '../../../i18n/format.js'
import { en, fr } from '../../../i18n/textes.js'
import { wouriFicheEn, wouriFicheFr } from '../../../i18n/wouriFiche.js'
import { resumer } from '../../titres/historique/historique.js'
import { etapesFiche, ideesFiche, listeAnnees } from './explications.js'

const preferences = (langue) => {
  const textes = langue === 'fr' ? fr : { ...fr, ...en }
  return {
    t: (cle, valeurs) => {
      assert.ok(cle in textes, `texte absent : ${cle}`)
      return format.remplir(textes[cle], valeurs)
    },
    nombre: (v, d) => format.nombre(langue, v, d),
    montant: (v, d) => format.montant(langue, v, d),
    prix: (v) => format.montant(langue, v, format.decimalesUtiles(v)),
    pourcent: (v, d) => format.pourcent(langue, v, d),
    date: (iso) => format.date(langue, iso),
  }
}
const lire = (titre, chiffres, langue = 'fr') =>
  Object.fromEntries(etapesFiche(titre, chiffres, preferences(langue)).map((e) => [e.cle, Object.fromEntries(Object.entries(e).map(([k, v]) => [k, v?.replace(/\u00a0/g, ' ') ?? v]))]))

// ECMR 6,25 % au 29/12/2026, tel que rendu par l'API.
const ECMR = {
  nominal: 10000, emetteur: 'État du Cameroun', dernierCours: 100,
  obligation: { tauxFacial: 6.25, modeRemboursement: 'AmortissementConstant', dateEcheance: '2029-05-27', regimeFiscal: 'Net' },
}
const ligne = (datePaiement, couponParTitre, capitalParTitre) => ({ datePaiement, couponParTitre, capitalParTitre })
const seances = (cours, volumes) => resumer(volumes.map((volume, i) => ({ dateSeance: `2026-12-${String(i + 1).padStart(2, '0')}`, cours: Array.isArray(cours) ? cours[i] : cours, volume })))
const CHIFFRES = {
  couru: { nominalRestant: 6000, debutPeriode: '2026-05-27', jours: 222, couponCouruParTitre: 228.08, couponCouruTotal: 456.16 },
  rendement: { rendementActuariel: 6.2064, coursPiedCoupon: 100 },
  echeancier: { lignes: [ligne('2027-05-27', 375, 2000), ligne('2028-05-29', 250, 2000), ligne('2029-05-28', 125, 2000)] },
  seances: seances(100, [0, 0, 0, 0, 0, 0]),
}

test('une obligation amortie : les cinq explications, avec les chiffres de la page', () => {
  const e = lire(ECMR, CHIFFRES)
  assert.deepEqual(Object.keys(e), ['cours', 'taux', 'remboursement', 'couru', 'rendement'])
  assert.match(e.cours.texte, /Il reste 6 000 FCFA par titre\. À 100,00 %, un titre coûte donc 6 000 FCFA/)
  assert.match(e.cours.savoir, /personne n’a échangé ce titre pendant les 6 dernières séances\. C’est pour cela/)
  assert.match(e.taux.texte, /L’émetteur \(État du Cameroun\) paie 6,25 % .* 375 FCFA par titre, le 27\/05\/2027/)
  assert.equal(e.taux.savoir, null)
  assert.match(e.remboursement.texte, /Il reste 3 parts de 2 000 FCFA par titre, en 2027, 2028 et 2029/)
  assert.equal(e.couru.valeur, '456,16 FCFA') // le total affiché ; la phrase donne le montant d'un titre
  assert.match(e.couru.texte, /depuis le 27\/05\/2026 : 222 jours .* 228,08 FCFA par titre/)
  assert.match(e.rendement.texte, /6,21 % par an .* à 100,00 % .* jusqu’en 2029/)
})

test('capital rendu à la fin, jamais encore remboursé, taux brut', () => {
  const titre = { ...ECMR, dernierCours: 98.5, obligation: { ...ECMR.obligation, modeRemboursement: 'InFine', regimeFiscal: 'Brut' } }
  const e = lire(titre, { ...CHIFFRES, couru: { ...CHIFFRES.couru, nominalRestant: 10000 }, echeancier: { lignes: [ligne('2027-05-27', 625, 0), ligne('2029-05-28', 625, 10000)] }, seances: null })
  assert.match(e.cours.texte, /capital à rembourser : 10 000 FCFA par titre\. À 98,50 %, un titre coûte donc 9 850 FCFA/)
  assert.equal(e.cours.savoir, null)
  assert.match(e.remboursement.texte, /en une seule fois : 10 000 FCFA par titre, le 28\/05\/2029/)
  assert.match(e.taux.savoir, /« brut »/)
})

test('différé, dernière part, parts inégales', () => {
  const remb = (lignes) => lire(ECMR, { echeancier: { lignes } }).remboursement
  assert.match(remb([ligne('2027-05-27', 6, 0), ligne('2028-05-29', 6, 50), ligne('2029-05-28', 3, 50)]).savoir, /commence à revenir le 29\/05\/2028/)
  const derniere = remb([ligne('2029-05-28', 3, 50)])
  assert.match(derniere.texte, /une dernière part : 50 FCFA par titre, le 28\/05\/2029/)
  assert.equal(derniere.savoir, null)
  assert.match(remb([ligne('2028-05-29', 6, 40), ligne('2029-05-28', 3, 60)]).texte, /2 remboursements, du 29\/05\/2028 au 28\/05\/2029/)
})

test('les échanges d’une obligation : rares, ou assez nombreux pour ne rien dire', () => {
  const savoir = (cours, volumes) => lire(ECMR, { ...CHIFFRES, seances: seances(cours, volumes) }).cours.savoir
  assert.match(savoir(100, [5, 0, 0, 0, 0, 0]), /s’échange peu : 1 fois sur les 6 dernières séances/)
  assert.equal(savoir(100, [5, 0, 3, 0, 2, 0]), null)
  assert.doesNotMatch(savoir([100, 100, 99, 99, 99, 99], [0, 0, 0, 0, 0, 0]), /n’a pas bougé/)
  assert.equal(savoir(100, [0, 0]), null)
})

const SOCAPALM = { nominal: 10000, dernierCours: 48500, action: { nombreTitres: 4575789, dividendes: [] } }

test('une action : prix, nominal, société, dividende, mouvement, échanges', () => {
  const e = lire(SOCAPALM, { dividende: { exercice: 2025, dividendeBrut: 2325, cours: 48500, rendementBrut: 4.7938 }, seances: seances([49000, 49000, 49000, 49000, 48500], [100, 200, 0, 0, 17]) })
  assert.deepEqual(Object.keys(e), ['prix', 'nominal', 'capitalisation', 'dividende', 'variation', 'echanges'])
  assert.match(e.prix.texte, /Pour 10 actions, il faut 485 000 FCFA/)
  assert.match(e.capitalisation.texte, /48 500 × 4 575 789.* environ 222 milliards de FCFA/)
  assert.match(e.dividende.texte, /Pour 2025, la société a versé 2 325 FCFA .* cela fait 4,79 %/)
  assert.match(e.variation.texte, /de 49 000 FCFA à 48 500 FCFA depuis le 01\/12\/2026\. Elle a donc baissé de 1,02 %/)
  assert.match(e.echanges.texte, /317 actions échangées en 5 séances, soit environ 63 par séance/)
})

test('un chiffre absent n’a pas d’explication', () => {
  assert.deepEqual(lire({ nominal: null, dernierCours: null, action: { nombreTitres: 10, dividendes: [] } }, {}), {})
  assert.deepEqual(Object.keys(lire({ ...SOCAPALM, nominal: null }, {})), ['prix', 'capitalisation'])
  assert.deepEqual(lire(ECMR, {}), {})
  assert.equal(lire(SOCAPALM, { seances: seances(48500, [0]) }).echanges, undefined) // titre tout juste coté
})

test('en anglais aussi, et aucun texte ne garde de {variable}', () => {
  for (const langue of ['fr', 'en'])
    for (const [titre, chiffres] of [[ECMR, CHIFFRES], [SOCAPALM, { dividende: { exercice: 2025, dividendeBrut: 2325, cours: 48500, rendementBrut: 4.79 }, seances: CHIFFRES.seances }]])
      for (const e of Object.values(lire(titre, chiffres, langue))) assert.doesNotMatch(Object.values(e).join(' '), /[{}]|undefined|NaN|—/)
  assert.match(lire(ECMR, CHIFFRES, 'en').remboursement.texte, /3 parts of 2,000 XAF per bond are left, in 2027, 2028 and 2029/)
})

test('le français et l’anglais ont les mêmes textes, sans mot de conseil', () => {
  assert.deepEqual(Object.keys(wouriFicheFr), Object.keys(wouriFicheEn))
  const dit = Object.entries(wouriFicheFr).filter(([cle]) => !cle.startsWith('guide.idee')).map(([, texte]) => texte).join(' ')
  assert.doesNotMatch(dit, /conseill|recommand|bonne affaire|intéressant|il faut acheter|à éviter/i)
})

test('les années, et les questions prêtes de chaque fiche', () => {
  const { t } = preferences('fr')
  assert.equal(listeAnnees(['2027'], t), 'en 2027')
  assert.equal(listeAnnees(['2027', '2027', '2028'], t), 'en 2027 et 2028')
  assert.equal(listeAnnees(['2027', '2028', '2029', '2030', '2031'], t), 'de 2027 à 2031')
  assert.equal(ideesFiche(ECMR, CHIFFRES)[0], 'guide.idee.nominal')
  assert.equal(ideesFiche(ECMR, {})[0], 'guide.idee.recevoir')
  assert.equal(ideesFiche(SOCAPALM, {})[0], 'guide.idee.dividende')
})
