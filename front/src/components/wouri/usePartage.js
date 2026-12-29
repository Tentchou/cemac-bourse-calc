import { useSyncExternalStore } from 'react'
import { lirePartage, suivrePartage } from './partage'

/** L'état partagé entre Wouri et le guide de la fiche ; le composant se redessine quand il change. */
export const usePartage = () => useSyncExternalStore(suivrePartage, lirePartage)
