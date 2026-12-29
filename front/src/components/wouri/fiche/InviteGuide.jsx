import { useEffect, useRef } from 'react'
import { usePreferences } from '../../../contexte/Preferences'
import Bouton from '../../ui/Bouton'
import AvatarWouri from '../AvatarWouri'
import { noterPartage } from '../partage'
import { useGuide } from './contexteGuide'

/** L'invitation sous l'en-tête de la fiche : Wouri propose d'expliquer les chiffres, sans cacher la page. */
export default function InviteGuide() {
  const { t } = usePreferences()
  const guide = useGuide()
  const bloc = useRef(null)

  useEffect(() => {
    const vue = new IntersectionObserver(([e]) => noterPartage({ invite: e.isIntersecting }))
    vue.observe(bloc.current)
    return () => {
      vue.disconnect()
      noterPartage({ invite: false })
    }
  }, [])

  return (
    <div ref={bloc} className="apparition flex flex-wrap items-center gap-x-3.5 gap-y-3 rounded-2xl border border-action/35 bg-action/7 p-4">
      <AvatarWouri taille="size-11" className="bordure-fine" />
      <div className="min-w-0 flex-[1_1_12rem]">
        <p className="font-semibold">{t('guide.invite')}</p>
        <p className="text-sm text-texte-2">{t('guide.invite.texte')}</p>
      </div>
      <Bouton variante="action" disabled={!guide?.cles.length} onClick={() => guide.ouvrir(guide.cles[0])} className="max-sm:w-full">
        {t('guide.lancer')}
      </Bouton>
    </div>
  )
}
