// Ce que Wouri explique sur la fiche d'un titre, un chiffre à la fois. Aucune IA : des phrases écrites d'avance
// (i18n/wouriFiche.js), remplies avec les chiffres affichés sur la page. Un chiffre absent n'a pas d'explication.
// Jamais un conseil : on dit ce que veut dire le chiffre, et ce qu'il ne dit pas. Fonctions pures, testées.

import { libelleRemboursement } from '../../titres/remboursement.js'

/** En dessous, parler des échanges ne dit rien : le titre vient d'arriver à la cote. */
const SEANCES_MINIMUM = 5

const annee = (iso) => iso.slice(0, 4)
const proche = (a, b) => Math.abs(a - b) < 0.005

/** « 2027, 2028 et 2029 » ; au-delà de quatre années, « de 2027 à 2034 ». */
export function listeAnnees(annees, t) {
  const uniques = [...new Set(annees)]
  if (uniques.length === 1) return t('guide.annees.une', { a: uniques[0] })
  if (uniques.length > 4) return t('guide.annees.plage', { a: uniques[0], b: uniques[uniques.length - 1] })
  return t('guide.annees.liste', { debut: uniques.slice(0, -1).join(', '), fin: uniques[uniques.length - 1] })
}

/**
 * Les étapes du guide : [{ cle, libelle, valeur, titre, texte, savoir }], savoir pouvant être null.
 * chiffres : ce que les blocs de la page ont reçu de l'API ({ couru, rendement, echeancier, dividende, seances }), chacun
 * absent tant qu'il charge. f : usePreferences() (textes et formats).
 */
export function etapesFiche(titre, chiffres, f) {
  const etapes = titre.obligation ? etapesObligation(titre, chiffres, f) : etapesAction(titre, chiffres, f)
  return etapes.filter(Boolean)
}

function etapesObligation(titre, { couru, rendement, echeancier, seances }, { t, montant, prix, pourcent, nombre, date }) {
  const o = titre.obligation
  const restant = couru?.nominalRestant
  const lignes = echeancier?.lignes ?? []
  const parts = lignes.filter((l) => l.capitalParTitre > 0)
  const prochain = lignes[0]
  const etape = (cle, libelle, valeur, titreEtape, texte, savoir = null) => ({ cle, libelle: t(libelle), valeur, titre: t(titreEtape), texte, savoir })

  return [
    titre.dernierCours != null && restant > 0 &&
      etape('cours', 'fiche.dernier', pourcent(titre.dernierCours), 'guide.cours.obligation.titre',
        t(titre.nominal != null && !proche(restant, titre.nominal) ? 'guide.cours.obligation.reste' : 'guide.cours.obligation', {
          restant: prix(restant), cours: pourcent(titre.dernierCours), prix: prix((restant * titre.dernierCours) / 100),
        }),
        savoirEchanges(seances, t, nombre)),

    prochain &&
      etape('taux', 'carac.taux', pourcent(o.tauxFacial), 'guide.taux.titre',
        t('guide.taux', { emetteur: titre.emetteur, taux: pourcent(o.tauxFacial), coupon: prix(prochain.couponParTitre), date: date(prochain.datePaiement) }),
        o.regimeFiscal === 'Brut' ? t('guide.taux.brut') : null),

    parts.length > 0 && etapeRemboursement(),

    couru?.couponCouruParTitre > 0 && prochain &&
      etape('couru', 'res.couru', montant(couru.couponCouruTotal), 'guide.couru.titre',
        t('guide.couru', { debut: date(couru.debutPeriode), jours: nombre(couru.jours, 0), montant: montant(couru.couponCouruParTitre), date: date(prochain.datePaiement) })),

    rendement?.rendementActuariel != null &&
      etape('rendement', 'res.actuariel', pourcent(rendement.rendementActuariel), 'guide.rendement.titre',
        t('guide.rendement', { rendement: pourcent(rendement.rendementActuariel), cours: pourcent(rendement.coursPiedCoupon), annee: annee(o.dateEcheance) }),
        t('guide.rendement.savoir')),
  ]

  function etapeRemboursement() {
    const amortissement = libelleRemboursement({ modeRemboursement: o.modeRemboursement, differeMois: 0 })?.cle !== 'remb.inFine'
    const egales = parts.every((l) => proche(l.capitalParTitre, parts[0].capitalParTitre))
    const capital = prix(parts[0].capitalParTitre)
    const valeurs = { n: parts.length, capital, date: date(parts[0].datePaiement), fin: date(parts[parts.length - 1].datePaiement), annees: listeAnnees(parts.map((l) => annee(l.datePaiement)), t) }
    const texte = !amortissement ? 'guide.remb.inFine' : parts.length === 1 ? 'guide.remb.derniere' : egales ? 'guide.remb.egales' : 'guide.remb.inegales'
    const savoir = !amortissement ? 'guide.remb.inFine.savoir' : prochain.capitalParTitre > 0 ? (parts.length > 1 ? 'guide.remb.savoir' : null) : 'guide.remb.differe'
    return etape('remboursement', 'carac.remboursement', t(`remboursement.${o.modeRemboursement}`), amortissement ? 'guide.remb.titre' : 'guide.remb.inFine.titre', t(texte, valeurs), savoir && t(savoir, valeurs))
  }
}

/** Personne n'échange ce titre, ou presque : le lecteur doit le savoir, le cours seul ne le dit pas. */
function savoirEchanges(seances, t, nombre) {
  if (!seances || seances.seances < SEANCES_MINIMUM) return null
  const n = nombre(seances.seances, 0)
  if (seances.seancesEchange === 0) return t(proche(seances.haut.cours, seances.bas.cours) ? 'guide.echanges.aucun.fixe' : 'guide.echanges.aucun', { n })
  if (seances.seancesEchange * 4 < seances.seances) return t('guide.echanges.rares', { n, e: nombre(seances.seancesEchange, 0) })
  return null
}

function etapesAction(titre, { dividende, seances }, { t, prix, montant, pourcent, nombre, date }) {
  const cours = titre.dernierCours
  const nombreActions = titre.action?.nombreTitres
  const etape = (cle, libelle, valeur, texte, valeurs, savoir = null) => ({ cle, libelle: t(libelle), valeur, titre: t(`guide.${cle}.titre`), texte: t(texte, valeurs), savoir: savoir && t(savoir) })
  const valeurSociete = cours && nombreActions ? cours * nombreActions : null
  const variation = seances?.seances > 1 ? seances.variationPourcent : null
  const moyenne = seances?.seances >= SEANCES_MINIMUM ? seances.volume / seances.seances : null

  return [
    cours && etape('prix', 'fiche.dernier', prix(cours), 'guide.prix', { cours: prix(cours), dix: prix(cours * 10) }),

    cours && titre.nominal != null && etape('nominal', 'carac.nominal', prix(titre.nominal), 'guide.nominal', { nominal: prix(titre.nominal), cours: prix(cours) }),

    valeurSociete && etape('capitalisation', 'carac.capitalisation', montant(valeurSociete, 0), 'guide.capitalisation', {
      cours: nombre(cours, Number.isInteger(cours) ? 0 : 2), n: nombre(nombreActions, 0),
      valeur: valeurSociete >= 1e9 ? t('guide.milliards', { n: nombre(valeurSociete / 1e9, 0) }) : t('guide.millions', { n: nombre(valeurSociete / 1e6, 0) }),
    }),

    dividende && etape('dividende', 'div.brut', pourcent(dividende.rendementBrut), 'guide.dividende',
      { exercice: dividende.exercice, brut: prix(dividende.dividendeBrut), cours: prix(dividende.cours), rendement: pourcent(dividende.rendementBrut) }, 'guide.dividende.savoir'),

    variation != null && etape('variation', 'hist.variation', pourcent(variation),
      proche(variation, 0) ? 'guide.variation.nulle' : variation > 0 ? 'guide.variation.hausse' : 'guide.variation.baisse',
      { avant: prix(seances.premier.cours), apres: prix(seances.dernier.cours), date: date(seances.premier.dateSeance), v: pourcent(Math.abs(variation)) }, 'guide.variation.savoir'),

    moyenne != null && etape('echanges', 'guide.echanges.libelle', nombre(seances.volume, 0),
      seances.volume === 0 ? 'guide.echanges.zero' : moyenne < 1 ? 'guide.echanges.moinsdun' : 'guide.echanges',
      { v: nombre(seances.volume, 0), n: nombre(seances.seances, 0), m: nombre(moyenne, 0) }, 'guide.echanges.savoir'),
  ]
}

/** Les questions prêtes de Wouri sur cette fiche (clés de texte). */
export function ideesFiche(titre, { couru } = {}) {
  if (!titre.obligation) return ['guide.idee.dividende', 'guide.idee.monter']
  const enPartie = couru && titre.nominal != null && !proche(couru.nominalRestant, titre.nominal)
  return [enPartie ? 'guide.idee.nominal' : 'guide.idee.recevoir', 'guide.idee.acheter']
}
