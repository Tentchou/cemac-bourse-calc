import { Share } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import Panneau from '../ui/Panneau'

const GESTES = ['installer.geste.1', 'installer.geste.2', 'installer.geste.3']

/** iPhone : Apple ne permet pas de bouton direct, on montre les 3 gestes. */
export default function GestesIphone({ ouvert, onFermer }) {
  const { t } = usePreferences()
  return (
    <Panneau bas ouvert={ouvert} onFermer={onFermer} titre={t('installer.gestes')} libelleFermer={t('installer.gestes.fermer')}>
      <ol className="flex flex-col gap-4">
        {GESTES.map((cle, i) => (
          <li key={cle} className="flex items-center gap-3 text-[0.9375rem]">
            <span aria-hidden="true" className="grid size-7 shrink-0 place-items-center rounded-full bg-action text-sm font-bold text-sur-action">
              {i + 1}
            </span>
            <span>
              {t(cle)}
              {i === 0 && (
                <>
                  <Share aria-hidden="true" className="ml-1.5 inline size-5 align-text-bottom text-action" strokeWidth={1.75} />
                  <span className="block text-sm text-texte-2">{t('installer.geste.1.aide')}</span>
                </>
              )}
            </span>
          </li>
        ))}
      </ol>
      <p className="mt-4 border-t border-bordure pt-3 text-sm text-texte-2">{t('installer.gestes.portefeuille')}</p>
    </Panneau>
  )
}
