import { lire } from './http/client'

/** Les annonces publiées et automatiques (lecture publique), la plus récente d'abord, celle à la une en tête. */
export const annoncesService = {
  lister: (signal) => lire('annonces', { signal }),
}
