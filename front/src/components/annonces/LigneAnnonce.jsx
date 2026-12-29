import { ChevronRight } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { moisCourt } from '../../i18n/format'
import { Lien } from '../../routeur/Routeur'
import { cheminAnnonce, direAnnonce, jourAnnonce } from './annonces'

/** Le type d'une annonce, en couleur : orange pour un paiement, bleu sinon. */
export function TypeAnnonce({ categorie }) {
  const { t } = usePreferences()
  return <span className={`font-semibold ${categorie === 'Paiement' ? 'text-orange-texte' : 'text-action'}`}>{t(`annonces.categorie.${categorie}`)}</span>
}

/** Une ligne du fil : le jour, le type, le titre et une phrase. Toute la ligne ouvre l'annonce. */
export default function LigneAnnonce({ annonce }) {
  const preferences = usePreferences()
  const dite = direAnnonce(annonce, preferences)
  const { titre, texte } = dite.court ?? dite
  const jour = jourAnnonce(annonce)
  return (
    <li>
      <Lien
        vers={cheminAnnonce(annonce)}
        className="group grid grid-cols-[2.75rem_minmax(0,1fr)_auto] items-center gap-x-3 rounded-lg py-4 focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none sm:grid-cols-[4rem_minmax(0,1fr)_auto] sm:gap-x-4"
      >
        <time dateTime={jour} className="text-center">
          <span className="chiffres block font-titre text-xl leading-none font-extrabold sm:text-2xl">{Number(jour.slice(8))}</span>
          <span className="mt-1 block text-xs text-texte-2">{moisCourt(preferences.langue, jour)}</span>
        </time>
        <span className="min-w-0">
          <span className="block text-xs"><TypeAnnonce categorie={annonce.categorie} /></span>
          <span lang={dite.langue} className="mt-0.5 block font-titre leading-snug font-bold break-words transition-colors group-hover:text-action sm:text-lg">{titre}</span>
          <span lang={dite.langue} className="mt-0.5 line-clamp-2 text-sm leading-relaxed break-words text-texte-2">{texte}</span>
        </span>
        {dite.image ? (
          <img src={dite.image} alt="" loading="lazy" className="size-16 rounded-xl bg-voile object-cover sm:size-20" />
        ) : (
          <ChevronRight aria-hidden="true" className="size-5 text-texte-2 transition-transform group-hover:translate-x-0.5" strokeWidth={1.75} />
        )}
      </Lien>
    </li>
  )
}
