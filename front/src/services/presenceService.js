import { client } from './http/client'
import { creerSuiviPresence } from './suiviPresence'

/** POST /api/presence, hors barre de chargement et hors message « le service démarre ». */
async function envoyer(visiteur) {
  const reponse = await client.post('presence', { visiteur }, { silencieux: true })
  return reponse.data?.enLigne
}

const sessionOuRien = () => {
  try {
    return globalThis.sessionStorage
  } catch {
    return undefined
  }
}

export const suiviPresence = creerSuiviPresence({
  envoyer,
  page: globalThis.document,
  stockage: sessionOuRien(),
  tirer: () => globalThis.crypto.randomUUID(),
})
