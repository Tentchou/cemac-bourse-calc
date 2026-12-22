import { Minus, TrendingDown, TrendingUp } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'

/** Un gain ou une perte en FCFA, avec son sens écrit (flèche et signe), pas seulement sa couleur. */
export default function Gain({ valeur, grand = false }) {
  const { montant } = usePreferences()
  const arrondi = Math.round(valeur)
  const [Icone, ton, signe] =
    arrondi > 0
      ? [TrendingUp, 'bg-whatsapp/12 text-whatsapp', '+']
      : arrondi < 0
        ? [TrendingDown, 'bg-erreur/10 text-erreur', '−']
        : [Minus, 'bg-voile text-texte-2', '']
  return (
    <span
      className={`chiffres inline-flex items-center gap-1.5 rounded-full font-semibold whitespace-nowrap ${ton} ${grand ? 'px-3 py-1.5 text-lg' : 'px-2.5 py-0.5 text-sm'}`}
    >
      <Icone aria-hidden="true" className={grand ? 'size-5' : 'size-4'} strokeWidth={2} />
      {signe}
      {montant(Math.abs(arrondi), 0)}
    </span>
  )
}
