import { Info } from 'lucide-react'
import { useId, useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'

/**
 * Le petit « i » à côté d'un mot difficile : un appui déplie une phrase d'explication, sans quitter la page.
 * sujet : le mot expliqué (pour les lecteurs d'écran). Le texte s'affiche sous la ligne qui contient le bouton.
 */
export function useInfoBulle(sujet, texte) {
  const { t } = usePreferences()
  const [ouvert, setOuvert] = useState(false)
  const id = useId()
  const bouton = (
    <button
      type="button"
      aria-expanded={ouvert}
      aria-controls={id}
      aria-label={t('marche.info', { sujet })}
      onClick={() => setOuvert((o) => !o)}
      className={`inline-grid size-6 shrink-0 place-items-center rounded-full border transition-colors duration-150 focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none ${
        ouvert ? 'border-action bg-action/10 text-action' : 'border-bordure text-texte-2 hover:text-texte'
      }`}
    >
      <Info aria-hidden="true" className="size-3.5" strokeWidth={2.25} />
    </button>
  )
  const bulle = (
    <p id={id} hidden={!ouvert} className="mt-2 rounded-xl bg-voile px-3 py-2 text-sm leading-relaxed text-texte">
      {texte}
    </p>
  )
  return { bouton, bulle }
}
