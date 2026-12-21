import { X } from 'lucide-react'
import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import { ETAPES_VISITE, marquerVisiteVue, signalerVisite, visiteAMontrer } from './visite'

/**
 * La visite guidée de l'accueil, à la première visite : 3 bulles qui montrent chacune un endroit de la page
 * (entouré en bleu). « Passer » ou la touche Échap la ferment pour toujours ; elle se relance depuis « Je débute ».
 * La bulle reste en bas de l'écran : lisible au pouce sur téléphone, sans cacher l'élément montré.
 */
export default function VisiteGuidee({ pret }) {
  const { t } = usePreferences()
  const [etape, setEtape] = useState(() => (visiteAMontrer(window.localStorage) ? 0 : null))
  const suivant = useRef(null)

  const fermer = () => {
    marquerVisiteVue(window.localStorage)
    setEtape(null)
  }

  // Montre l'élément de l'étape : défilement doux et contour bleu, retiré à l'étape suivante.
  useLayoutEffect(() => {
    if (etape === null || !pret) return undefined
    const cible = document.querySelector(ETAPES_VISITE[etape].cible)
    if (!cible) return undefined
    cible.classList.add('visite-cible')
    cible.scrollIntoView({ behavior: 'smooth', block: 'center' })
    return () => cible.classList.remove('visite-cible')
  }, [etape, pret])

  // Wouri attend la fin de la visite pour montrer sa bulle (elles occupent le même coin de l'écran).
  const affichee = etape !== null && pret
  useEffect(() => {
    if (!affichee) return undefined
    signalerVisite(true)
    return () => signalerVisite(false)
  }, [affichee])

  useEffect(() => {
    if (etape === null || !pret) return undefined
    suivant.current?.focus({ preventScroll: true })
    const clavier = (e) => {
      if (e.key === 'Escape') fermer()
    }
    window.addEventListener('keydown', clavier)
    return () => window.removeEventListener('keydown', clavier)
  }, [etape, pret])

  if (etape === null || !pret) return null
  const { cle } = ETAPES_VISITE[etape]
  const derniere = etape === ETAPES_VISITE.length - 1

  return (
    <div
      role="dialog"
      aria-modal="false"
      aria-labelledby="visite-titre"
      className="apparition fixed inset-x-3 bottom-3 z-40 mx-auto max-w-md rounded-2xl bg-texte p-5 text-fond shadow-haute sm:bottom-6"
    >
      <div className="flex items-start gap-3">
        <p className="flex-1 text-xs font-semibold tracking-wide uppercase opacity-75">
          {t('visite.etiquette')} · {t('visite.etape', { i: etape + 1, n: ETAPES_VISITE.length })}
        </p>
        <button type="button" onClick={fermer} aria-label={t('visite.passer')} className="-m-1.5 grid size-8 place-items-center rounded-full opacity-75 hover:opacity-100 focus-visible:ring-2 focus-visible:ring-fond focus-visible:outline-none">
          <X aria-hidden="true" className="size-4" strokeWidth={2} />
        </button>
      </div>
      <p id="visite-titre" className="mt-1 font-titre text-lg font-bold">{t(`${cle}.titre`)}</p>
      <p className="mt-1 text-sm leading-relaxed opacity-90">{t(`${cle}.texte`)}</p>
      <div className="mt-4 flex items-center gap-3">
        <span aria-hidden="true" className="flex flex-1 gap-1.5">
          {ETAPES_VISITE.map((e, i) => (
            <span key={e.cle} className={`h-1.5 rounded-full transition-all duration-200 ${i === etape ? 'w-5 bg-fond' : 'w-1.5 bg-fond/40'}`} />
          ))}
        </span>
        <button type="button" onClick={fermer} className="h-10 rounded-full px-3 text-sm font-medium opacity-80 hover:opacity-100">
          {t('visite.passer')}
        </button>
        <Bouton ref={suivant} variante="action" taille="petite" onClick={() => (derniere ? fermer() : setEtape(etape + 1))}>
          {derniere ? t('visite.fin') : t('visite.suivant')}
        </Bouton>
      </div>
    </div>
  )
}
