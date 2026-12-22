import { usePreferences } from '../../contexte/Preferences'
import Carte from '../ui/Carte'
import Gain from './Gain'

/** Le résumé en trois chiffres : la valeur (avec la part actions / obligations), ce qui va être versé, le gain. */
export default function ResumePortefeuille({ calcul, nombreLignes }) {
  const { t, montant, pourcent, dateLongue } = usePreferences()
  const { total, totalActions, aRecevoir, gain, dateCours } = calcul
  const partActions = total > 0 ? Math.round((totalActions / total) * 100) : 0
  const partObligations = total > 0 ? 100 - partActions : 0

  return (
    <Carte className="grid gap-6 bg-gradient-to-br from-action/12 to-surface p-5 sm:p-6 lg:grid-cols-[1.3fr_1fr_1fr]">
      <div className="min-w-0">
        <p className="text-xs font-bold tracking-wide text-action uppercase">{t('pf.valeur')}</p>
        <p className="chiffres mt-1 font-titre text-[1.75rem] leading-tight font-extrabold sm:text-[2rem]">{montant(total, 0)}</p>
        <p className="mt-1 text-sm text-texte-2">
          {dateCours && `${t('pf.seance', { date: dateLongue(dateCours) })} · `}
          {t(nombreLignes === 1 ? 'pf.titres.1' : 'pf.titres.n', { n: nombreLignes })}
        </p>
        {total > 0 && (
          <>
            <div aria-hidden="true" className="mt-3 flex h-2 overflow-hidden rounded-full bg-voile">
              <span className="bg-orange" style={{ width: `${partActions}%` }} />
              <span className="bg-action" style={{ width: `${partObligations}%` }} />
            </div>
            <p className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-xs text-texte-2">
              <span className="inline-flex items-center gap-1.5">
                <span aria-hidden="true" className="size-2 rounded-full bg-orange" />
                {t('pf.actions')} <b className="chiffres text-texte">{pourcent(partActions, 0)}</b>
              </span>
              <span className="inline-flex items-center gap-1.5">
                <span aria-hidden="true" className="size-2 rounded-full bg-action" />
                {t('pf.obligations')} <b className="chiffres text-texte">{pourcent(partObligations, 0)}</b>
              </span>
            </p>
          </>
        )}
      </div>

      <div className="min-w-0">
        <p className="text-xs font-bold tracking-wide text-texte-2 uppercase">{t('pf.recevoir')}</p>
        <p className="chiffres mt-1 font-titre text-2xl font-extrabold">{montant(aRecevoir, 0)}</p>
        <p className="mt-1 text-sm text-texte-2">{t('pf.recevoir.aide')}</p>
      </div>

      <div className="min-w-0">
        <p className="text-xs font-bold tracking-wide text-texte-2 uppercase">{t('pf.gain')}</p>
        {gain == null ? (
          <p className="mt-2 text-sm text-texte-2">{t('pf.gain.aucun')}</p>
        ) : (
          <>
            <p className="mt-2">
              <Gain valeur={gain} grand />
            </p>
            <p className="mt-1.5 text-sm text-texte-2">{t('pf.gain.aide')}</p>
          </>
        )}
      </div>
    </Carte>
  )
}
