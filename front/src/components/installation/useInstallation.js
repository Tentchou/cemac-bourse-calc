import { useSyncExternalStore } from 'react'
import { creerInstallation } from './installation'

// Créé au chargement du site : Android envoie sa demande très tôt, avant l'affichage de la page.
const installation = creerInstallation(window)

/** L'état de l'installation et ses deux actions, partagés par la carte de l'accueil et le menu. */
export function useInstallation() {
  const etat = useSyncExternalStore(installation.abonner, installation.lire)
  return { ...etat, installer: installation.installer, fermerCarte: installation.fermerCarte }
}
