import { createContext, useContext, useEffect } from 'react'

/** { cle, cles, ouvrir(cle), recevoir(nom, valeur) } ; null hors d'une fiche. */
export const ContexteGuide = createContext(null)

export const useGuide = () => useContext(ContexteGuide)

/** Un bloc de la fiche donne ses chiffres au guide dès qu'il les a (nom : voir explications.js). */
export function useChiffresGuide(nom, valeur) {
  const recevoir = useGuide()?.recevoir
  useEffect(() => {
    recevoir?.(nom, valeur ?? null)
  }, [recevoir, nom, valeur])
}
