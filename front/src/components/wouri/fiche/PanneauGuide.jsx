import { X } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { usePreferences } from '../../../contexte/Preferences'
import Bouton from '../../ui/Bouton'
import AvatarWouri from '../AvatarWouri'
import { usePartage } from '../usePartage'

/**
 * Une explication à la fois : en bas de l'écran sur téléphone, en bas à droite sur ordinateur. La page reste utilisable
 * derrière. À la fin, on peut poser sa propre question à Wouri si elle est allumée. Échap ferme.
 */
export default function PanneauGuide({ etapes, rang, onAller, onFermer, onQuestion }) {
  const { t } = usePreferences()
  const { actif } = usePartage()
  const panneau = useRef(null)
  const corps = useRef(null)
  const etape = etapes[rang]
  const derniere = rang === etapes.length - 1

  useEffect(() => {
    panneau.current?.focus({ preventScroll: true })
  }, [])

  useEffect(() => {
    corps.current?.scrollTo({ top: 0 })
  }, [etape.cle])

  useEffect(() => {
    const clavier = (e) => {
      if (e.key === 'Escape') onFermer()
    }
    window.addEventListener('keydown', clavier)
    return () => window.removeEventListener('keydown', clavier)
  }, [onFermer])

  return (
    <section
      ref={panneau}
      tabIndex={-1}
      role="dialog"
      aria-modal="false"
      aria-labelledby="guide-nom"
      className="apparition fixed inset-x-0 bottom-0 z-40 flex max-h-[62dvh] flex-col rounded-t-2xl border-t border-bordure bg-surface text-texte shadow-haute outline-none sm:inset-x-auto sm:right-4 sm:bottom-4 sm:max-h-[min(520px,70dvh)] sm:w-[400px] sm:rounded-2xl sm:border"
    >
      <header className="flex items-center gap-2.5 border-b border-bordure py-2 pr-1.5 pl-3.5">
        <AvatarWouri taille="size-9" className="bordure-fine" />
        <p id="guide-nom" className="min-w-0 flex-1 leading-tight font-bold">
          Wouri <span className="block text-xs font-medium text-texte-2">{t('guide.sous')}</span>
        </p>
        <button type="button" onClick={onFermer} aria-label={t('guide.fermer')}
          className="grid size-11 place-items-center rounded-full hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
          <X aria-hidden="true" className="size-5" />
        </button>
      </header>

      <div ref={corps} aria-live="polite" className="min-h-0 overflow-y-auto px-4 py-3.5">
        <p className="flex flex-wrap items-baseline justify-between gap-x-3">
          <span className="text-sm font-semibold text-texte-2">{etape.libelle}</span>
          <span className="chiffres font-titre text-xl font-bold text-orange-texte">{etape.valeur}</span>
        </p>
        <p className="mt-2 font-semibold">{etape.titre}</p>
        <p className="mt-1.5 leading-relaxed">{etape.texte}</p>
        {etape.savoir && (
          <p className="mt-2.5 rounded-xl border-l-3 border-orange bg-voile px-3 py-2 text-sm leading-relaxed">
            <b>{t('guide.savoir')}</b> {etape.savoir}
          </p>
        )}
      </div>

      <footer className="flex items-center justify-between gap-2.5 border-t border-bordure px-4 pt-2.5 pb-3.5">
        <Bouton taille="petite" variante="secondaire" disabled={rang === 0} onClick={() => onAller(rang - 1)}>{t('guide.precedent')}</Bouton>
        <span role="img" aria-label={t('guide.position', { i: rang + 1, n: etapes.length })} className="flex gap-1">
          {etapes.map((e, i) => <i key={e.cle} className={`h-1.5 rounded-full transition-all duration-150 ${i === rang ? 'w-4 bg-action' : 'w-1.5 bg-bordure'}`} />)}
        </span>
        <Bouton taille="petite" variante="action" onClick={derniere ? (actif ? onQuestion : onFermer) : () => onAller(rang + 1)}>
          {t(derniere ? (actif ? 'guide.question' : 'guide.terminer') : 'guide.suivant')}
        </Bouton>
      </footer>
    </section>
  )
}
