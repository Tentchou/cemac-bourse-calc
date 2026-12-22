import { CalendarDays, ChevronRight } from 'lucide-react'
import { useState } from 'react'
import {
  aujourdhui,
  joursEntre,
  paiementsDeLaPeriode,
  parMois,
  periodeDemandee,
  prochainPaiement,
  quantiteSaisie,
} from '../../components/calendrier/calendrier'
import Drapeau from '../../components/carte/Drapeau'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Carte from '../../components/ui/Carte'
import Champ from '../../components/ui/Champ'
import { EtatVide, MessageErreur } from '../../components/ui/Etats'
import Pilules from '../../components/ui/Pilules'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { moisAnnee, moisCourt } from '../../i18n/format'
import { useReferencement } from '../../referencement/useReferencement'
import { Lien } from '../../routeur/Routeur'
import { calendrierService, useRequete } from '../../services'

const PERIODES_AFFICHEES = ['mois', 'trimestre', 'semestre', 'annee']

/** Un montant en FCFA : sans décimales s'il tombe juste, sinon au centime (145,83). */
const montantPaiement = (p, v) => p.montant(v, Number.isInteger(Math.round(v * 100) / 100) ? 0 : 2)

/** Le petit calendrier : le jour en grand, le mois au-dessus. */
function PageCalendrier({ iso, langue }) {
  return (
    <span aria-hidden="true" className="w-18 shrink-0 overflow-hidden rounded-2xl border border-bordure bg-surface text-center shadow-douce">
      <span className="block bg-action py-0.5 text-xs font-bold text-sur-action uppercase">{moisCourt(langue, iso)}</span>
      <span className="chiffres block py-1.5 font-titre text-3xl font-extrabold">{Number(iso.slice(8))}</span>
    </span>
  )
}

/** Une ligne de paiement : la date, le titre et son pays, le coupon, le remboursement, le total. Mène à la fiche. */
function LignePaiement({ paiement: x, quantite, jour }) {
  const p = usePreferences()
  const { t, langue } = p
  const verse = x.datePaiement < jour
  return (
    <li>
      <Lien
        vers={`/titres/${x.titreId}`}
        className={`group grid grid-cols-[3rem_1fr] items-center gap-x-3 gap-y-1 rounded-2xl border border-bordure bg-surface p-3 transition-[border-color,transform] duration-150 ease-douce hover:-translate-y-px hover:border-action focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none sm:grid-cols-[3.5rem_1fr_auto] sm:gap-x-4 sm:px-4 ${verse ? 'opacity-60' : ''}`}
      >
        <span className={`row-span-2 rounded-xl py-1.5 text-center sm:row-span-1 ${verse ? 'border border-dashed border-bordure' : 'bg-voile'}`}>
          <span className="chiffres block font-titre text-xl leading-tight font-extrabold">{Number(x.datePaiement.slice(8))}</span>
          <span className="block text-[0.6875rem] font-bold text-texte-2 uppercase">{moisCourt(langue, x.datePaiement)}</span>
        </span>
        <span className="min-w-0">
          <span className="block font-semibold">
            <Drapeau code={x.pays} className="mr-1.5 inline-block h-3.5 align-[-2px]" />
            {x.titre}
            {verse && <span className="ml-1.5 text-xs font-bold whitespace-nowrap text-whatsapp">✓ {t('cal.verse')}</span>}
          </span>
          <span className="mt-1.5 flex flex-wrap gap-1.5">
            <span className="chiffres rounded-full bg-action/10 px-2 py-0.5 text-xs font-semibold text-action">
              {t('cal.coupon')} {montantPaiement(p, x.couponParTitre * quantite)}
            </span>
            {x.capitalParTitre > 0 && (
              <span className="chiffres rounded-full bg-orange/15 px-2 py-0.5 text-xs font-semibold text-orange-texte">
                {t('cal.capital')} {montantPaiement(p, x.capitalParTitre * quantite)}
              </span>
            )}
            {x.dernierPaiement && (
              <span className="rounded-full bg-whatsapp/12 px-2 py-0.5 text-xs font-semibold text-whatsapp">{t('cal.dernier')}</span>
            )}
          </span>
        </span>
        <span className="col-start-2 flex items-baseline gap-1.5 sm:col-start-3 sm:flex-col sm:items-end sm:gap-0">
          <span className="chiffres font-titre text-lg font-extrabold">{montantPaiement(p, x.totalParTitre * quantite)}</span>
          <span className="flex items-center gap-1 text-xs text-texte-2">
            {t('cal.total')}
            <ChevronRight aria-hidden="true" className="hidden size-3.5 sm:inline" strokeWidth={2} />
          </span>
        </span>
      </Lien>
    </li>
  )
}

/**
 * « Calendrier des paiements » : les coupons et remboursements à venir de toutes les obligations, mois par mois.
 * En haut, le prochain jour de paiement. La quantité multiplie tous les montants (l'API rend les montants pour un titre).
 * Une seule requête pour douze mois ; changer de période ne recharge rien.
 */
export default function Calendrier() {
  const p = usePreferences()
  const { t, langue, dateLongue } = p
  useReferencement({ titre: t('seo.calendrier.titre'), description: t('seo.calendrier.description') })
  const [jour] = useState(aujourdhui)
  const [periode, setPeriode] = useState('semestre')
  const [saisie, setSaisie] = useState('1')
  const quantite = quantiteSaisie(saisie)
  const { donnees: r, erreur, chargement, recharger } = useRequete((signal) => calendrierService.paiements(periodeDemandee(jour), signal), [jour])

  const tous = r?.paiements ?? []
  const prochain = prochainPaiement(tous, jour)
  const mois = parMois(paiementsDeLaPeriode(tous, jour, periode))

  return (
    <Page>
      <Section titre={t('cal.titre')} icone={CalendarDays} aide={t('cal.aide')} niveau={1}>
        {erreur ? (
          <MessageErreur erreur={erreur} onReessayer={recharger} />
        ) : chargement && !r ? (
          <div className="flex flex-col gap-3">
            <Forme className="h-28 w-full rounded-2xl" />
            {[0, 1, 2, 3].map((i) => (
              <Forme key={i} className="h-20 w-full rounded-2xl" />
            ))}
          </div>
        ) : !prochain ? (
          <EtatVide icone={CalendarDays} titre={t('cal.vide')} texte={t('cal.vide.aide')} />
        ) : (
          <div className="apparition flex flex-col gap-6">
            <Carte className="flex flex-col gap-3 bg-gradient-to-br from-action/12 to-surface p-5 sm:flex-row sm:items-center sm:gap-5">
              <PageCalendrier iso={prochain.date} langue={langue} />
              <div className="min-w-0">
                <p className="text-xs font-bold tracking-wide text-action uppercase">
                  {t('cal.prochain')} · {t(joursAvant(joursEntre(jour, prochain.date)), { n: joursEntre(jour, prochain.date) })}
                </p>
                <p className="mt-0.5 font-titre text-xl font-bold first-letter:uppercase">{dateLongue(prochain.date)}</p>
                <p className="text-sm text-texte-2">
                  {t(prochain.paiements.length === 1 ? 'cal.nombre.1' : 'cal.nombre.n', { n: prochain.paiements.length })}
                </p>
              </div>
            </Carte>

            <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
              <Champ
                libelle={t('cal.quantite')}
                unite={t('cal.titres')}
                type="number"
                inputMode="numeric"
                min={1}
                max={1_000_000}
                value={saisie}
                onChange={(e) => setSaisie(e.target.value)}
                className="w-full sm:w-56"
              />
              <Pilules
                libelle={t('cal.periode')}
                valeur={periode}
                onChange={setPeriode}
                options={PERIODES_AFFICHEES.map((cle) => ({ valeur: cle, libelle: t(`cal.periode.${cle}`) }))}
              />
            </div>

            {mois.map((m) => (
              <section key={m.mois} aria-labelledby={`mois-${m.mois}`}>
                <header className="mb-3 flex items-baseline justify-between gap-2 border-b border-bordure px-1 pb-2">
                  <h2 id={`mois-${m.mois}`} className="font-titre text-lg font-bold first-letter:uppercase">
                    {moisAnnee(langue, m.mois)}
                  </h2>
                  <span className="text-sm text-texte-2">{t(m.paiements.length === 1 ? 'cal.paiements.1' : 'cal.paiements.n', { n: m.paiements.length })}</span>
                </header>
                <ul className="flex flex-col gap-2">
                  {m.paiements.map((x) => (
                    <LignePaiement key={`${x.titreId}-${x.datePaiement}`} paiement={x} quantite={quantite} jour={jour} />
                  ))}
                </ul>
              </section>
            ))}

            <p className="rounded-2xl bg-voile px-4 py-3 text-sm text-texte-2">{t('cal.explication')}</p>
          </div>
        )}
      </Section>
    </Page>
  )
}

/** La clé du texte « aujourd'hui / demain / dans N jours ». */
function joursAvant(n) {
  return n === 0 ? 'cal.dans.0' : n === 1 ? 'cal.dans.1' : 'cal.dans.n'
}
