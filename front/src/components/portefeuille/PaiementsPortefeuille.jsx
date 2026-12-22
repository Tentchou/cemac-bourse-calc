import { ArrowRight } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { moisCourt } from '../../i18n/format'
import { Lien } from '../../routeur/Routeur'

/** Les prochains coupons et remboursements des obligations du portefeuille (12 mois), montants pour sa quantité. */
export default function PaiementsPortefeuille({ paiements }) {
  const { t, langue, montant } = usePreferences()

  return (
    <section aria-labelledby="pf-paiements" className="min-w-0">
      <header className="mb-3 flex items-baseline justify-between gap-2">
        <h2 id="pf-paiements" className="font-titre text-lg font-bold">{t('pf.paiements')}</h2>
        <span className="text-sm text-texte-2">{t('pf.paiements.periode')}</span>
      </header>
      {paiements.length === 0 ? (
        <p className="rounded-2xl bg-voile px-4 py-3 text-sm text-texte-2">{t('pf.paiements.aucun')}</p>
      ) : (
        <ul className="flex flex-col gap-2">
          {paiements.map((p) => (
            <li key={`${p.titreId}-${p.datePaiement}`} className="grid grid-cols-[2.75rem_1fr_auto] items-center gap-3 rounded-2xl border border-bordure bg-surface px-3 py-2.5">
              <span aria-hidden="true" className="rounded-xl bg-voile py-1 text-center">
                <span className="chiffres block font-titre text-lg leading-tight font-extrabold">{Number(p.datePaiement.slice(8))}</span>
                <span className="block text-[0.625rem] font-bold text-texte-2 uppercase">{moisCourt(langue, p.datePaiement)}</span>
              </span>
              <span className="min-w-0">
                <span className="block truncate text-sm font-semibold">{p.titre}</span>
                <span className="chiffres block text-xs text-texte-2">
                  {t('cal.coupon')} {montant(p.couponParTitre * p.quantite, 0)}
                  {p.capitalParTitre > 0 && ` · ${t('cal.capital')} ${montant(p.capitalParTitre * p.quantite, 0)}`}
                </span>
              </span>
              <span className="chiffres text-right font-titre font-extrabold">{montant(p.montant, 0)}</span>
            </li>
          ))}
        </ul>
      )}
      <Lien vers="/calendrier" className="mt-3 inline-flex items-center gap-1.5 rounded text-sm font-semibold text-action hover:underline focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
        {t('pf.voir-calendrier')}
        <ArrowRight aria-hidden="true" className="size-4" strokeWidth={2} />
      </Lien>
    </section>
  )
}
