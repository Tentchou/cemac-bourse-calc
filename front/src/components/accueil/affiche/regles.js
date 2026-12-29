// L'affiche de l'accueil : les règles sans écran (testées dans regles.test.js).
import { OBLIGATION, exempleEcheancier, exemplePrixPlein, exempleRendement } from '../../methodes/exemples.js'

/** Durée d'affichage d'un titre, en millisecondes. */
export const PERIODE = 7000

/** Déplacement du doigt à partir duquel on change de titre (sinon c'est un simple toucher). */
export const GLISSEMENT = 40

/** Hauteur de la plus grande barre, en pixels. */
export const HAUTEUR_BARRES = 88

/** Le titre d'à côté, en boucle. */
export const suivant = (indice, pas, nombre) => (nombre ? (indice + pas + nombre) % nombre : 0)

/**
 * L'affiche montrée tout de suite, avant la réponse de l'API et si elle ne répond pas : l'ECMR de la page Méthodes,
 * à sa vraie séance (20/11/2026). Même forme que GET marche/affiche. `id` : pour le lien, connu avec la liste des titres.
 */
export function afficheParDefaut(id = null) {
  const prix = exemplePrixPlein()
  return [
    {
      id,
      isin: OBLIGATION.isin,
      nom: OBLIGATION.titre,
      emetteur: 'État du Cameroun',
      pays: OBLIGATION.pays,
      cours: OBLIGATION.cours,
      dateSeance: OBLIGATION.dateNegociation,
      obligation: {
        quantite: OBLIGATION.quantite,
        prixPiedCoupon: prix.pied,
        couponCouru: prix.couruTotal,
        prixPleinCoupon: prix.total,
        rendementActuariel: exempleRendement().actuariel,
        paiements: exempleEcheancier()
          .filter((l) => l.date > OBLIGATION.dateReglement)
          .map((l) => ({ annee: Number(l.date.slice(0, 4)), coupon: l.coupon * OBLIGATION.quantite, capital: l.capital * OBLIGATION.quantite })),
      },
      action: null,
    },
  ]
}

/** Les barres des paiements : hauteurs proportionnelles aux montants, la plus grande année remplissant la hauteur. */
export function barres(paiements, hauteur = HAUTEUR_BARRES) {
  const plusGrand = Math.max(...paiements.map((p) => p.coupon + p.capital), 0)
  if (!plusGrand) return []
  return paiements.map((p) => ({
    annee: p.annee,
    total: p.coupon + p.capital,
    coupon: (p.coupon / plusGrand) * hauteur,
    capital: (p.capital / plusGrand) * hauteur,
  }))
}

/** Les 100 points du dividende : la part allumée de chacun, de 0 à 1 (4,79 % : quatre points pleins, un rempli à 79 %). */
export function points(rendement) {
  return Array.from({ length: 100 }, (_, i) => Math.min(Math.max(rendement - i, 0), 1))
}

/** Le lien « Voir ce calcul » : la fiche du titre, avec la même saisie pour une obligation. */
export function lienCalcul({ id, cours, dateSeance, obligation }) {
  if (!id) return null
  return obligation ? `/titres/${id}?date=${dateSeance}&quantite=${obligation.quantite}&cours=${cours}` : `/titres/${id}`
}
