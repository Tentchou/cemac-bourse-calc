import { useEffect, useState } from 'react'
import { moinsDAnimations } from './mouvement'

/**
 * Un nombre qui compte jusqu'à sa valeur quand son titre arrive, et s'arrête sur le chiffre exact.
 * Un lecteur d'écran n'entend que la valeur finale.
 */
export default function Compteur({ valeur, actif, format, attente = 300, duree = 1100 }) {
  const [part, setPart] = useState(1)
  useEffect(() => {
    if (!actif || moinsDAnimations()) return undefined
    const debut = performance.now() + attente
    const avancer = (maintenant) => {
      const p = Math.min(Math.max((maintenant - debut) / duree, 0), 1)
      setPart(p === 1 ? 1 : 1 - (1 - p) ** 4)
      if (p < 1) image = requestAnimationFrame(avancer)
    }
    let image = requestAnimationFrame(avancer)
    return () => cancelAnimationFrame(image)
  }, [actif, valeur, attente, duree])
  return (
    <>
      <span aria-hidden="true">{format(actif && part < 1 ? valeur * part : valeur)}</span>
      <span className="sr-only">{format(valeur)}</span>
    </>
  )
}
