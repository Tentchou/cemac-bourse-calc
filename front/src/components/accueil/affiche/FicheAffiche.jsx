import { ArrowRight } from 'lucide-react'
import { usePreferences } from '../../../contexte/Preferences'
import { decimalesUtiles } from '../../../i18n/format'
import { Lien } from '../../../routeur/Routeur'
import Drapeau from '../../carte/Drapeau'
import { lienCalcul } from './regles'
import Compteur from './Compteur'
import { DessinDividende, DessinPaiements } from './Dessins'

/** Un titre de l'affiche : son prix, deux chiffres, le lien vers le calcul, et un dessin fait avec ses vrais chiffres. */
export default function FicheAffiche({ titre, actif }) {
  const { t, nombre, pourcent, date } = usePreferences()
  const { obligation, action } = titre
  const utile = (v) => nombre(v, decimalesUtiles(v))
  const prix = obligation ? obligation.prixPleinCoupon : titre.cours
  const lien = lienCalcul(titre)

  const chiffres = obligation
    ? [
        [t('res.actuariel'), pourcent(obligation.rendementActuariel), true],
        [t('affiche.cours'), pourcent(titre.cours)],
      ]
    : [
        [t('affiche.rendement'), pourcent(action.rendementBrut), true],
        [t('affiche.dividende', { annee: action.exercice }), utile(action.dividendeBrut)],
      ]

  return (
    <>
      <p className="affiche-nom">
        <Drapeau code={titre.pays} className="h-4" />
        {titre.nom}
      </p>
      <p className="affiche-doux mt-1.5 text-sm">{titre.emetteur}</p>

      <p className="affiche-doux mt-6 text-[0.9375rem] lg:mt-8">{obligation ? t('affiche.payez', { n: obligation.quantite }) : t('affiche.une')}</p>
      <p className="affiche-montant chiffres">
        <Compteur valeur={prix} actif={actif} format={(v) => nombre(v, decimalesUtiles(prix))} />
        <small>{t('affiche.unite')}</small>
      </p>
      <p className="affiche-detail affiche-doux chiffres">
        {obligation ? (
          <>
            {t('comp.pied')} <b>{utile(obligation.prixPiedCoupon)}</b>
            <br />
            {t('comp.couru')} <b>{utile(obligation.couponCouru)}</b>
          </>
        ) : (
          t('affiche.cours.aide')
        )}
      </p>

      <dl className="mt-5 flex gap-8">
        {chiffres.map(([libelle, valeur, fort]) => (
          <div key={libelle}>
            <dt className="affiche-doux text-[0.8125rem]">{libelle}</dt>
            <dd className={`affiche-chiffre chiffres ${fort ? 'affiche-orange' : ''}`}>{valeur}</dd>
          </div>
        ))}
      </dl>

      {/* La place du lien est gardée quand il n'est pas encore connu : rien ne saute. */}
      <p className="mt-4 h-11">
        {lien && (
          <Lien vers={lien} className="affiche-lien">
            <span>{t('apercu.voir')}</span>
            <ArrowRight aria-hidden="true" className="size-[1.125rem]" strokeWidth={2} />
          </Lien>
        )}
      </p>
      <p className="affiche-doux text-xs">{t('affiche.date', { date: date(titre.dateSeance) })}</p>

      {obligation ? <DessinPaiements paiements={obligation.paiements} actif={actif} /> : <DessinDividende rendement={action.rendementBrut} />}
    </>
  )
}
