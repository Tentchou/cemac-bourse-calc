import { lire } from './http/client'

/** Le marché (lecture publique). */
export const marcheService = {
  /** Le résumé d'une séance (AAAA-MM-JJ) ; sans date, la dernière séance. */
  seance: (date, signal) => lire('marche/seance', { parametres: { date }, signal }),
}
