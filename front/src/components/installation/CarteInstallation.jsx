import { Download, Share, X } from 'lucide-react'
import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import GestesIphone from './GestesIphone'
import { useInstallation } from './useInstallation'

/** L'invitation de l'accueil, sur téléphone, dès la 2e visite. La croix la ferme pour toujours. */
export default function CarteInstallation() {
  const { t } = usePreferences()
  const { mode, carte, installer, fermerCarte } = useInstallation()
  const [gestes, setGestes] = useState(false)
  if (!carte) return null
  const iphone = mode === 'iphone'

  return (
    <section
      aria-labelledby="installer-titre"
      className="apparition relative rounded-2xl border border-action/45 bg-linear-to-br from-action/15 to-surface p-4"
    >
      <button
        type="button"
        onClick={fermerCarte}
        aria-label={t('installer.fermer')}
        className="absolute top-1 right-1 grid size-11 place-items-center rounded-full text-texte-2 hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
      >
        <X aria-hidden="true" className="size-[1.125rem]" strokeWidth={1.75} />
      </button>
      <div className="flex items-start gap-3.5 pr-8">
        <img src="/favicon.svg" alt="" width="52" height="52" className="size-13 shrink-0" />
        <div className="min-w-0">
          <h2 id="installer-titre" className="font-titre text-base leading-snug font-bold">{t('installer.titre')}</h2>
          <p className="mt-1 text-sm text-texte-2">{t('installer.texte')}</p>
        </div>
      </div>
      <Bouton variante="action" icone={iphone ? Share : Download} className="mt-3.5 w-full" onClick={iphone ? () => setGestes(true) : installer}>
        {t(iphone ? 'installer.gestes.voir' : 'installer.bouton')}
      </Bouton>
      <GestesIphone ouvert={gestes} onFermer={() => setGestes(false)} />
    </section>
  )
}
