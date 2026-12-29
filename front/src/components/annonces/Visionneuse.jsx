import { ChevronLeft, ChevronRight, X } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { usePreferences } from '../../contexte/Preferences'

const ROND = 'grid size-11 place-items-center rounded-full bg-white/15 text-white transition-colors hover:bg-white/30 focus-visible:ring-2 focus-visible:ring-white focus-visible:outline-none'
const GLISSE = 50

/**
 * Les images en grand, une à la fois : flèches, clavier ou glissement du doigt ; Échap, la croix ou le fond ferment.
 * images : [{ src, legende }]. rang : l'image montrée. onChanger(rang), onFermer().
 */
export default function Visionneuse({ images, rang, onChanger, onFermer }) {
  const { t } = usePreferences()
  const fenetre = useRef(null)
  const depart = useRef(null)
  const image = images[rang]
  const plusieurs = images.length > 1
  const aller = (pas) => onChanger((rang + pas + images.length) % images.length)

  useEffect(() => {
    const defilement = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    fenetre.current?.showModal()
    return () => {
      document.body.style.overflow = defilement
    }
  }, [])

  return (
    <dialog
      ref={fenetre}
      aria-label={t('annonces.image.grande')}
      onClose={onFermer}
      onClick={(e) => { if (!e.target.closest('img, button')) fenetre.current.close() }}
      onKeyDown={(e) => { if (plusieurs && e.key === 'ArrowRight') aller(1); else if (plusieurs && e.key === 'ArrowLeft') aller(-1) }}
      onTouchStart={(e) => { depart.current = e.touches.length === 1 ? e.touches[0].clientX : null }}
      onTouchEnd={(e) => {
        const ecart = depart.current == null ? 0 : e.changedTouches[0].clientX - depart.current
        if (plusieurs && Math.abs(ecart) > GLISSE) aller(ecart < 0 ? 1 : -1)
      }}
      className="fixed inset-0 m-0 h-dvh max-h-none w-screen max-w-none bg-transparent p-0 text-white backdrop:bg-[#0a1020]/96"
    >
      <div className="flex h-full flex-col">
        <div className="flex items-center justify-between p-3">
          <span className="chiffres pl-2 text-sm" aria-live="polite">{plusieurs && `${rang + 1} / ${images.length}`}</span>
          <button type="button" aria-label={t('annonces.image.fermer')} onClick={() => fenetre.current.close()} className={ROND}><X aria-hidden="true" className="size-5" /></button>
        </div>
        <div className="relative flex min-h-0 flex-1 items-center justify-center px-3 sm:px-20">
          <img key={image.src} src={image.src} alt={image.legende ?? ''} className="max-h-full max-w-full rounded-lg object-contain" />
          {plusieurs && (
            <>
              <button type="button" aria-label={t('annonces.image.precedente')} onClick={() => aller(-1)} className={`${ROND} absolute left-3 max-sm:bg-black/45`}><ChevronLeft aria-hidden="true" className="size-5" /></button>
              <button type="button" aria-label={t('annonces.image.suivante')} onClick={() => aller(1)} className={`${ROND} absolute right-3 max-sm:bg-black/45`}><ChevronRight aria-hidden="true" className="size-5" /></button>
            </>
          )}
        </div>
        <p className="mx-auto min-h-14 max-w-2xl p-4 text-center text-sm text-white/85">{image.legende}</p>
      </div>
    </dialog>
  )
}
