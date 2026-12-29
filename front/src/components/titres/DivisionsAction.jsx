import { ExternalLink, Split } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'

/** Ce qui s'est passé, en deux phrases : l'action a été divisée, et la valeur totale n'a pas changé. */
export default function DivisionsAction({ divisions }) {
  const { t, dateLongue } = usePreferences()
  if (!divisions?.length) return null
  return divisions.map((d) => (
    <section key={d.dateEffet} className="apparition mb-2 flex gap-3 rounded-2xl border border-action/35 bg-action/8 p-4 sm:p-5">
      <Split aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-action" strokeWidth={2} />
      <div className="min-w-0">
        <h2 className="text-base font-bold">{t('fiche.division.titre', { facteur: d.facteur, date: dateLongue(d.dateEffet) })}</h2>
        <p className="mt-1 text-sm text-texte-2">{t('fiche.division.texte', { facteur: d.facteur })}</p>
        <a
          href={d.lienAvis}
          target="_blank"
          rel="noreferrer"
          className="mt-2 inline-flex items-center gap-1.5 rounded text-sm font-semibold text-action hover:underline focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
        >
          {t('fiche.division.avis')}
          <ExternalLink aria-hidden="true" className="size-3.5" strokeWidth={2} />
        </a>
      </div>
    </section>
  ))
}
