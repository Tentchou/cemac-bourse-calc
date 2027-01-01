import { PartyPopper, X } from 'lucide-react'
import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { aujourdhui } from '../ui/date/dates'
import { anneeDesVoeux } from './voeux'

const cle = (annee) => `cbc-voeux-${annee}`
function dejaFermee(annee) {
  try {
    return localStorage.getItem(cle(annee)) === 'vu'
  } catch {
    return false
  }
}

/**
 * La bande « Bonne année », en haut de toutes les pages pendant les vœux. Fermée, elle ne revient pas.
 * accueil : sur grand écran, l'affiche dit déjà la même chose, la bande y est donc cachée.
 */
export default function BandeVoeux({ accueil }) {
  const { t } = usePreferences()
  const [annee] = useState(() => anneeDesVoeux(aujourdhui()))
  const [fermee, setFermee] = useState(() => dejaFermee(annee))
  if (!annee || fermee) return null

  const fermer = () => {
    setFermee(true)
    try {
      localStorage.setItem(cle(annee), 'vu')
    } catch {
      /* stockage indisponible : fermée pour la visite */
    }
  }

  return (
    <div className={`mx-auto mt-4 w-full max-w-6xl px-4 sm:px-6 ${accueil ? 'lg:hidden' : ''}`}>
      <div className="voeux-bande flex items-center gap-3 rounded-2xl border border-bordure py-2 pr-2 pl-3.5 text-sm">
        <PartyPopper aria-hidden="true" className="size-6 shrink-0 text-orange-texte" strokeWidth={1.75} />
        <p className="min-w-0 flex-1 leading-snug">
          <b className="font-titre font-bold">{t('voeux.bande', { annee })}</b> {t('voeux.merci')}
        </p>
        <button
          type="button"
          onClick={fermer}
          aria-label={t('voeux.fermer')}
          className="grid size-11 shrink-0 cursor-pointer place-items-center rounded-full text-texte-2 transition-colors duration-150 hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
        >
          <X aria-hidden="true" className="size-[1.125rem]" strokeWidth={2} />
        </button>
      </div>
    </div>
  )
}
