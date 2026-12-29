import { usePreferences } from '../../../contexte/Preferences'
import { useGuide } from './contexteGuide'

/**
 * Le « ? » d'un chiffre que Wouri sait expliquer, et le cadre orange quand elle en parle. À poser dans un bloc `relative`.
 * couvre : tout le bloc se touche ; sinon seulement le coin (le bloc contient déjà un bouton). Rien si le chiffre manque.
 */
export default function PointGuide({ cle, libelle, couvre = false }) {
  const { t } = usePreferences()
  const guide = useGuide()
  if (!cle || !guide?.cles.includes(cle)) return null
  const actif = guide.cle === cle
  return (
    <>
      <span aria-hidden="true" data-guide={cle} className={`pointer-events-none absolute inset-0 rounded-[inherit] ring-inset transition-shadow duration-150 ${actif ? 'ring-3 ring-orange' : ''}`} />
      <button
        type="button"
        onClick={() => guide.ouvrir(cle)}
        aria-label={t('guide.expliquer', { libelle })}
        className={`group/point absolute focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none ${couvre ? 'inset-0 rounded-[inherit]' : 'top-0 right-0 size-11 rounded-full'}`}
      >
        <span
          aria-hidden="true"
          className={`absolute top-2.5 right-2.5 grid size-5.5 place-items-center rounded-full text-xs font-bold transition-colors duration-150 ${actif ? 'bg-orange text-[#14213d]' : 'bg-action/13 text-action group-hover/point:bg-action group-hover/point:text-sur-action'}`}
        >
          ?
        </span>
      </button>
    </>
  )
}
