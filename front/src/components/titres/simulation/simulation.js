// La simulation achat / revente : saisie, contrôle, et lignes affichées (à l'écran comme dans le PDF).
// Logique pure, testée dans simulation.test.js. Les calculs eux-mêmes sont faits par l'API.
import { lireNombreSaisi } from '../../../i18n/format.js'
import { ajouterMois, aujourdhui, jourDeSeance } from '../../ui/date/dates.js'

/** Saisie de départ : achat à la dernière séance au dernier cours, revente un an plus tard au même cours. */
export function saisieInitiale(titre, langue, maintenant = aujourdhui()) {
  const min = titre.obligation?.dateJouissance ?? null
  const max = titre.obligation?.dateEcheance ?? null
  const cours = String(titre.dernierCours ?? 100)
  const enLangue = (v) => (langue === 'fr' ? v.replace('.', ',') : v)
  const dateAchat = jourDeSeance(maintenant, min, max)
  const dateVente = jourDeSeance(ajouterMois(dateAchat, 12), min, max)
  return {
    dateAchat,
    quantite: '1',
    coursAchat: enLangue(cours),
    // Moins d'un an avant l'échéance : on garde le titre par défaut.
    garder: !max || dateVente >= max,
    dateVente,
    coursVente: enLangue(cours),
    // null : pas encore touché, le taux proposé par l'API s'applique (et s'affiche dans le champ).
    tauxSdb: null,
    tauxTva: null,
    tauxBr: null,
  }
}

/** Taux en texte saisissable (0.3 → « 0,30 » en français). */
export const tauxEnSaisie = (valeur, langue) => {
  const texte = Number(valeur).toFixed(2)
  return langue === 'fr' ? texte.replace('.', ',') : texte
}

/** Vérifie la saisie ; rend { demande } (paramètres de l'API) ou { erreurs } par champ. */
export function verifierSaisie(saisie) {
  const erreurs = {}
  const quantite = lireNombreSaisi(saisie.quantite)
  const coursAchat = lireNombreSaisi(saisie.coursAchat)
  if (!saisie.dateAchat) erreurs.dateAchat = true
  if (!Number.isInteger(quantite) || quantite < 1) erreurs.quantite = true
  if (coursAchat === null || coursAchat <= 0) erreurs.coursAchat = true

  let dateVente
  let coursVente
  if (!saisie.garder) {
    coursVente = lireNombreSaisi(saisie.coursVente)
    dateVente = saisie.dateVente
    if (!dateVente || (saisie.dateAchat && dateVente <= saisie.dateAchat)) erreurs.dateVente = true
    if (coursVente === null || coursVente <= 0) erreurs.coursVente = true
  }

  const taux = {}
  for (const cle of ['tauxSdb', 'tauxTva', 'tauxBr']) {
    if (String(saisie[cle] ?? '').trim() === '') continue
    const valeur = lireNombreSaisi(saisie[cle])
    if (valeur === null || valeur < 0) erreurs[cle] = true
    else taux[cle] = valeur
  }

  if (Object.keys(erreurs).length) return { erreurs }
  return {
    demande: {
      quantite,
      dateAchat: saisie.dateAchat,
      coursAchat,
      ...(saisie.garder ? {} : { dateVente, coursVente }),
      ...taux,
    },
  }
}

/**
 * Les lignes d'un achat ou d'une vente : montant brut, coupon couru, chaque frais (la part COSUMAF en « dont »,
 * la commission BR à la vente seulement), puis le total payé ou reçu.
 * @returns {{ libelle: string, valeur: string, type?: 'dont'|'total' }[]}
 */
export function lignesOperation(operation, sens, sim, p) {
  const { t, montant, pourcent } = p
  const vente = sens === 'vente'
  const signe = (v) => (vente ? `− ${montant(v, 0)}` : montant(v, 0))
  const f = operation.frais
  return [
    { libelle: t('sim.brut', { q: p.nombre(sim.quantite, 0), cours: pourcent(operation.cours) }), valeur: montant(operation.montantBrut) },
    { libelle: t('sim.cc'), valeur: vente ? `+ ${montant(operation.couponCouru)}` : montant(operation.couponCouru) },
    { libelle: t('sim.sdb', { taux: pourcent(sim.taux.commissionSdb) }), valeur: signe(f.commissionSdb) },
    { libelle: t('sim.tva', { taux: pourcent(sim.taux.tvaSurSdb) }), valeur: signe(f.tvaSurSdb) },
    { libelle: t('sim.bvmac', { taux: pourcent(sim.taux.commissionBvmac) }), valeur: signe(f.commissionBvmac) },
    { libelle: t('sim.cosumaf', { taux: pourcent(sim.taux.partCosumaf, 0) }), valeur: montant(f.dontCosumaf, 0), type: 'dont' },
    ...(vente ? [{ libelle: t('sim.br', { taux: pourcent(sim.taux.commissionBrVente) }), valeur: signe(f.commissionBr) }] : []),
    { libelle: t('sim.fraisTotal'), valeur: signe(f.total), type: 'sous-total' },
    { libelle: vente ? t('sim.recu') : t('sim.paye'), valeur: montant(operation.total), type: 'total' },
  ]
}

/** Les échéances perçues pendant la détention (coupon, remboursement, ou les deux). */
export function lignesFlux(sim, p) {
  const { t, montant, date } = p
  if (!sim.flux.length) return [{ libelle: t('sim.aucunFlux'), valeur: '—' }]
  return sim.flux.map((f) => ({
    libelle: f.capital > 0 && f.coupon > 0
      ? t('sim.couponEtRemb', { date: date(f.datePaiement) })
      : f.capital > 0
        ? t('sim.remb', { date: date(f.datePaiement) })
        : t('sim.coupon', { date: date(f.datePaiement) }),
    valeur: montant(f.total),
  }))
}

/** Le bilan : payé, reçu, gain (signé) et rendement net par an. */
export function lignesBilan(sim, p) {
  const { t, montant, pourcent, nombre } = p
  // Espace insécable : le signe ne se sépare jamais du montant.
  const gain = `${sim.gain >= 0 ? '+' : '−'} ${montant(Math.abs(sim.gain))}`
  return [
    { cle: 'decaisse', libelle: t('sim.decaisse'), valeur: montant(sim.decaisse) },
    { cle: 'encaisse', libelle: t('sim.encaisse'), valeur: montant(sim.encaisse) },
    { cle: 'gain', libelle: t('sim.gain'), valeur: gain, positif: sim.gain >= 0 },
    {
      cle: 'rendement',
      libelle: t('sim.rendement'),
      valeur: pourcent(sim.rendementNetAnnuel),
      detail: t('sim.duree', { jours: nombre(sim.joursDetention, 0) }),
    },
  ]
}
