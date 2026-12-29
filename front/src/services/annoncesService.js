import { lire } from './http/client'

/** Les annonces publiées et automatiques (lecture publique), la plus récente d'abord, celle à la une en tête. */
export const annoncesService = {
  lister: (signal) => lire('annonces', { signal }),

  /** Une annonce écrite, entière : sa suite et toutes ses images. */
  lire: (id, signal) => lire(`annonces/${encodeURIComponent(id)}`, { signal }),
}
