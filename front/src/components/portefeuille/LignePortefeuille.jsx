import { Banknote, ChartNoAxesCombined, Pencil, Trash2 } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { moisCourt } from '../../i18n/format'
import { Lien } from '../../routeur/Routeur'
import Drapeau from '../carte/Drapeau'
import Bouton from '../ui/Bouton'
import Etiquette from '../ui/Etiquette'
import Gain from './Gain'
import { estObligation } from './portefeuille'

/** « 29 mars » : le jour et le mois court. */
const jourMois = (langue, iso) => `${Number(iso.slice(8))} ${moisCourt(langue, iso)}`

/**
 * Une ligne du portefeuille : le titre (lien vers sa fiche), le calcul de sa valeur, puis pour une action le prix
 * payé et le gain (rien tant qu'une division attend sa réponse), pour une obligation le capital restant et le prochain paiement. Modifier et retirer à droite.
 */
export default function LignePortefeuille({ detail, onModifier, onRetirer }) {
  const { t, langue, montant, prix, nombre, pourcent } = usePreferences()
  const { ligne, titre, capital, valeur, gain, division, paiements } = detail
  const nom = titre?.nom ?? '—'
  const obligation = estObligation(titre)
  const prochain = paiements[0]

  let calcul = null
  if (titre?.dernierCours != null) {
    calcul = obligation
      ? capital != null &&
        t('pf.calcul.obligation', {
          quantite: nombre(ligne.quantite, 0),
          cours: pourcent(titre.dernierCours, Number.isInteger(titre.dernierCours) ? 0 : 2),
          capital: montant(capital, 0),
        })
      : !division && `${nombre(ligne.quantite, 0)} × ${prix(titre.dernierCours)}`
  }

  return (
    <li className="grid grid-cols-1 gap-x-4 gap-y-1.5 rounded-2xl border border-bordure bg-surface p-3.5 sm:grid-cols-[1fr_auto] sm:items-center sm:px-4">
      <div className="min-w-0">
        <p className="flex flex-wrap items-center gap-x-2 gap-y-1 font-semibold">
          {titre && <Drapeau code={titre.pays} className="h-3.5 shrink-0" />}
          {titre ? (
            <Lien vers={`/titres/${titre.id}`} className="rounded hover:underline focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
              {nom}
            </Lien>
          ) : (
            <span>{nom}</span>
          )}
          {titre &&
            (obligation ? (
              <Etiquette ton="action" icone={Banknote} className="h-6">{t('type.Obligation')}</Etiquette>
            ) : (
              <Etiquette ton="orange" icone={ChartNoAxesCombined} className="h-6">{t('type.Action')}</Etiquette>
            ))}
        </p>
        {calcul && <p className="chiffres mt-0.5 text-sm text-texte-2">{calcul}</p>}
      </div>
      <p className="chiffres font-titre text-lg font-extrabold sm:text-right">
        {valeur == null ? <span className="text-sm font-medium text-texte-2">{t('pf.valeur-inconnue')}</span> : montant(valeur, 0)}
      </p>

      <div className="mt-1 flex items-center justify-between gap-3 border-t border-dashed border-bordure pt-2 text-sm text-texte-2 sm:col-span-2">
        <div className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-1">
          {!titre ? (
            <span>{t('pf.disparu')}</span>
          ) : obligation ? (
            <span className="flex flex-col gap-0.5">
              {capital != null && <span className="chiffres">{t('pf.capital', { capital: montant(capital, 0) })}</span>}
              <span className="chiffres">
                {prochain
                  ? t('pf.prochain', { date: jourMois(langue, prochain.datePaiement), montant: montant(prochain.montant, 0) })
                  : t('pf.aucun-paiement')}
              </span>
            </span>
          ) : division ? (
            <span className="text-orange-texte">{t('pf.division.attente')}</span>
          ) : ligne.prix ? (
            <>
              <span className="chiffres">{t('pf.paye', { prix: prix(ligne.prix) })}</span>
              {gain != null && <Gain valeur={gain} />}
            </>
          ) : (
            <span>{t('pf.sans-prix')}</span>
          )}
        </div>
        <div className="flex shrink-0 gap-1">
          {titre && (
            <Bouton variante="fantome" taille="icone" icone={Pencil} onClick={() => onModifier(ligne)} aria-label={t('pf.modifier', { nom })} title={t('pf.modifier', { nom })} />
          )}
          <Bouton variante="fantome" taille="icone" icone={Trash2} onClick={() => onRetirer(ligne.titreId)} aria-label={t('pf.retirer', { nom })} title={t('pf.retirer', { nom })} />
        </div>
      </div>
    </li>
  )
}
