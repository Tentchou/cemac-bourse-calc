import { Download } from 'lucide-react'
import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import GestesIphone from './GestesIphone'
import { useInstallation } from './useInstallation'

/** « Installer l'application » dans le menu du téléphone : reste là même si la carte de l'accueil a été fermée. */
export default function EntreeInstallation({ onChoix }) {
  const { t } = usePreferences()
  const { mode, installer } = useInstallation()
  const [gestes, setGestes] = useState(false)
  if (!mode) return null

  const choisir = () => {
    onChoix()
    if (mode === 'iphone') setGestes(true)
    else installer()
  }

  return (
    <>
      <button
        type="button"
        onClick={choisir}
        className="mt-2 inline-flex h-12 w-full items-center gap-2 rounded-full bg-action/10 px-4 text-left text-sm font-medium text-action focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
      >
        <Download aria-hidden="true" className="size-5" strokeWidth={1.75} />
        {t('installer.menu')}
      </button>
      <GestesIphone ouvert={gestes} onFermer={() => setGestes(false)} />
    </>
  )
}
