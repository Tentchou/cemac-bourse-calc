import { usePreferences } from '../../../contexte/Preferences'
import { barres, points } from './regles'
import Compteur from './Compteur'

/** Obligation : ce que l'acheteur reçoit chaque année, une barre par année (capital, puis coupon posé dessus). */
export function DessinPaiements({ paiements, actif }) {
  const { t, nombre } = usePreferences()
  const entier = (v) => nombre(v, 0)
  return (
    <div className="affiche-dessin">
      <p className="affiche-legende">{t('affiche.recu')}</p>
      <p className="affiche-cles">
        <span><i className="affiche-coupon" />{t('affiche.coupon')}</span>
        <span><i />{t('affiche.capital')}</span>
      </p>
      <ul className="affiche-barres chiffres">
        {barres(paiements).map((b, i) => (
          <li key={b.annee} style={{ '--i': i }}>
            <b><Compteur valeur={b.total} actif={actif} format={entier} attente={700 + i * 110} duree={750} /></b>
            <span aria-hidden="true" className="affiche-barre">
              <i className="affiche-coupon" style={{ height: b.coupon }} />
              <i style={{ height: b.capital }} />
            </span>
            <em>{b.annee}</em>
          </li>
        ))}
      </ul>
    </div>
  )
}

/** Action : 100 points pour 100 FCFA placés, ceux du dividende allumés. */
export function DessinDividende({ rendement }) {
  const { t, nombre } = usePreferences()
  return (
    <div className="affiche-dessin">
      <p className="affiche-legende">{t('affiche.points', { v: nombre(rendement, 2) })}</p>
      <div className="affiche-points" aria-hidden="true">
        {points(rendement).map((part, i) => (
          // --c : le rang dans la vague (colonne, puis ligne) ; --i : le rang d'allumage.
          <i key={i} style={{ '--c': (i % 20) + Math.floor(i / 20) * 2, '--i': i }} className={part === 1 ? 'affiche-plein' : undefined}>
            {part > 0 && part < 1 && <u style={{ right: `${(1 - part) * 100}%` }} />}
          </i>
        ))}
      </div>
    </div>
  )
}
