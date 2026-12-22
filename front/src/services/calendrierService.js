import { lire } from './http/client'

/** Le calendrier des paiements des obligations (lecture publique). */
export const calendrierService = {
  /** Coupons et remboursements de toutes les obligations, pour un titre, entre deux dates « AAAA-MM-JJ » incluses. */
  paiements: ({ du, au }, signal) => lire('calendrier', { parametres: { du, au }, signal }),
}
