import { client } from './http/client'

/**
 * Wouri, l'assistante. Requêtes « silencieuses » : le panneau montre lui-même qu'il attend (trois points),
 * sans la barre de chargement du site.
 */
export const wouriService = {
  /** Wouri allumée ou non, et les questions qui restent aujourd'hui au visiteur. */
  etat: async (visiteur, signal) => (await client.get('wouri/etat', { params: { visiteur }, signal, silencieux: true })).data,

  /** La réponse (statut, texte, liens, questions restantes). */
  poser: async ({ visiteur, question, langue, historique }, signal) =>
    (await client.post('wouri/questions', { visiteur, question, langue, historique }, { signal, silencieux: true })).data,
}
