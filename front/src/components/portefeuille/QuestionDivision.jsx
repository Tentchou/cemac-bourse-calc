import { Split } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import { repondreDivision } from './portefeuille'

/**
 * Une action du portefeuille a été divisée : le site ne sait pas si la quantité notée est d'avant ou d'après. Il
 * montre le résultat et demande, une seule fois.
 */
export default function QuestionDivision({ detail, onReponse }) {
  const { t, nombre, prix, date } = usePreferences()
  const { ligne, titre, division } = detail
  const apres = repondreDivision(ligne, division, true)
  const valeurs = { nom: titre.nom, avant: nombre(ligne.quantite, 0), apres: nombre(apres.quantite, 0) }

  return (
    <section aria-label={titre.nom} className="apparition flex flex-col gap-3 rounded-2xl border border-action/35 bg-action/8 p-4 sm:flex-row sm:items-center">
      <Split aria-hidden="true" className="size-5 shrink-0 text-action max-sm:hidden" strokeWidth={2} />
      <div className="min-w-0 flex-1">
        <h3 className="font-semibold">{t('pf.division.titre', { nom: titre.nom, facteur: division.facteur, date: date(division.dateEffet) })}</h3>
        <p className="chiffres mt-1 text-sm text-texte-2">
          {ligne.prix
            ? t('pf.division.texte.prix', { ...valeurs, prixAvant: prix(ligne.prix), prixApres: prix(apres.prix) })
            : t('pf.division.texte', valeurs)}
        </p>
      </div>
      <div className="flex shrink-0 flex-wrap gap-2">
        <Bouton taille="petite" variante="action" onClick={() => onReponse(apres)}>{t('pf.division.oui')}</Bouton>
        <Bouton taille="petite" onClick={() => onReponse(repondreDivision(ligne, division, false))}>{t('pf.division.non')}</Bouton>
      </div>
    </section>
  )
}
