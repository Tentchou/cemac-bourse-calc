import { lire } from './http/client'

/** Le marché (lecture publique). */
export const marcheService = {
  /** Le résumé d'une séance (AAAA-MM-JJ) ; sans date, la dernière séance. */
  seance: (date, signal) => lire('marche/seance', { parametres: { date }, signal }),

  /** Les titres qui défilent sur l'accueil, calculés au dernier cours. */
  affiche: (signal) => lire('marche/affiche', { signal }),
}
