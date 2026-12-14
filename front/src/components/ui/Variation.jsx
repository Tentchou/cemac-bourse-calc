import { Minus, TrendingDown, TrendingUp } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'

/**
 * Une variation en %, avec son sens écrit (flèche et signe), pas seulement sa couleur : vert si elle monte,
 * rouge si elle baisse, gris si rien ne bouge. pastille : sur un fond teinté (listes, tuiles).
 */
export default function Variation({ valeur, pastille = false, className = '' }) {
  const { pourcent } = usePreferences()
  if (valeur === null || valeur === undefined) return <span className="text-texte-2">—</span>
  const arrondi = Math.round(valeur * 100) / 100
  const [Icone, ton, fond, signe] =
    arrondi > 0
      ? [TrendingUp, 'text-whatsapp', 'bg-whatsapp/12', '+']
      : arrondi < 0
        ? [TrendingDown, 'text-erreur', 'bg-erreur/10', '−']
        : [Minus, 'text-texte-2', 'bg-voile', '']
  return (
    <span
      className={`chiffres inline-flex items-center gap-1.5 font-semibold whitespace-nowrap ${ton} ${pastille ? `rounded-full px-2.5 py-1 text-sm ${fond}` : ''} ${className}`}
    >
      <Icone aria-hidden="true" className="size-4 shrink-0" strokeWidth={2} />
      {signe}
      {pourcent(Math.abs(arrondi), 2)}
    </span>
  )
}
