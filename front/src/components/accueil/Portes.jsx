import { Activity, ChevronRight, GraduationCap, Megaphone } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { Lien } from '../../routeur/Routeur'

const PORTES = [
  { vers: '/debuter', cle: 'portes.debuter', icone: GraduationCap, visite: 'debuter' },
  { vers: '/marche', cle: 'portes.marche', icone: Activity, visite: 'marche' },
  { vers: '/annonces', cle: 'portes.annonces', icone: Megaphone },
]

/** Les portes d'entrée de l'accueil : « Je débute », « Le marché aujourd'hui » et « Annonces ». Grandes cibles, faciles à toucher. */
export default function Portes() {
  const { t } = usePreferences()
  return (
    <nav aria-label={t('nav.principale')} className="grid gap-3 md:grid-cols-3">
      {PORTES.map(({ vers, cle, icone: Icone, visite }) => (
        <Lien
          key={vers}
          vers={vers}
          data-visite={visite}
          className="group flex min-h-20 items-center gap-4 rounded-2xl border border-bordure bg-surface p-4 transition-[box-shadow,transform,border-color] duration-150 ease-douce hover:-translate-y-0.5 hover:border-action/60 hover:shadow-haute focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
        >
          <span aria-hidden="true" className="grid size-12 shrink-0 place-items-center rounded-2xl bg-action/10 text-action">
            <Icone className="size-6" strokeWidth={1.75} />
          </span>
          <span className="min-w-0 flex-1">
            <span className="block font-titre text-lg font-bold">{t(cle)}</span>
            <span className="block text-sm text-texte-2">{t(`${cle}.aide`)}</span>
          </span>
          <ChevronRight aria-hidden="true" className="size-5 shrink-0 text-texte-2 transition-transform duration-150 group-hover:translate-x-0.5" strokeWidth={1.75} />
        </Lien>
      ))}
    </nav>
  )
}
