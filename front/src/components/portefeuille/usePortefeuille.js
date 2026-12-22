import { useCallback, useEffect, useState } from 'react'
import { CLE_PORTEFEUILLE, ecrireLignes, enregistrerLigne, lireLignes, retirerLigne } from './portefeuille'

const stockage = () => {
  try {
    return globalThis.localStorage ?? null
  } catch {
    return null
  }
}

/**
 * Les lignes du portefeuille, gardées dans ce navigateur. Une modification faite dans un autre onglet
 * est reprise ici (évènement « storage »), pour ne jamais écraser l'un par l'autre.
 */
export function usePortefeuille() {
  const [lignes, setLignes] = useState(() => lireLignes(stockage()))

  useEffect(() => {
    const suivre = (e) => {
      if (e.key === CLE_PORTEFEUILLE || e.key === null) setLignes(lireLignes(stockage()))
    }
    window.addEventListener('storage', suivre)
    return () => window.removeEventListener('storage', suivre)
  }, [])

  const changer = useCallback((calcul) => {
    setLignes((avant) => {
      const apres = calcul(avant)
      ecrireLignes(stockage(), apres)
      return apres
    })
  }, [])

  const enregistrer = useCallback((ligne) => changer((l) => enregistrerLigne(l, ligne)), [changer])
  const retirer = useCallback((titreId) => changer((l) => retirerLigne(l, titreId)), [changer])

  return { lignes, enregistrer, retirer }
}
