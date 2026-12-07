import { lire } from './http/client'

const id = (valeur) => encodeURIComponent(valeur)

/**
 * Les calculs publics. Dates au format ISO « AAAA-MM-JJ » ; cours en % du nominal pour une
 * obligation, en FCFA pour une action.
 */
export const calculsService = {
  /** Prix pied de coupon, coupon couru et prix plein coupon. */
  couponCouru: (titreId, { dateNegociation, quantite, cours }, signal) =>
    lire(`obligations/${id(titreId)}/coupon-couru`, { parametres: { dateNegociation, quantite, cours }, signal }),

  /** Rendement courant et rendement actuariel, avec le détail des flux. */
  rendement: (titreId, { dateNegociation, cours }, signal) =>
    lire(`obligations/${id(titreId)}/rendement`, { parametres: { dateNegociation, cours }, signal }),

  /** Les échéances que l'acheteur percevra (ou l'échéancier complet, sans date). */
  echeancier: (titreId, { quantite, dateNegociation }, signal) =>
    lire(`obligations/${id(titreId)}/echeancier`, { parametres: { quantite, dateNegociation }, signal }),

  /**
   * Simulation pédagogique achat puis revente (sans dateVente : gardé jusqu'à l'échéance), frais compris.
   * Les taux SDB, TVA et BR vides ne sont pas envoyés : l'API applique ceux paramétrés.
   */
  simulation: (titreId, demande, signal) => lire(`obligations/${id(titreId)}/simulation`, { parametres: demande, signal }),

  /** Les taux de frais de bourse proposés par défaut (SDB, TVA, BVMAC dont COSUMAF, BR à la vente). */
  fraisBourse: (signal) => lire('frais-bourse', { signal }),

  /** Rendement du dividende d'une action au cours donné. */
  rendementDividende: (titreId, { cours }, signal) =>
    lire(`actions/${id(titreId)}/rendement-dividende`, { parametres: { cours }, signal }),
}
