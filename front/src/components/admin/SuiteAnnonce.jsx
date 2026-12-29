import { Bold, Heading2, Image, List, Table2 } from 'lucide-react'
import { useLayoutEffect, useRef } from 'react'
import { CORPS_MAX, inserer } from '../../admin/annonces'
import { usePreferences } from '../../contexte/Preferences'
import ZoneTexte from '../ui/ZoneTexte'

const FORMES = [['titre', Heading2], ['gras', Bold], ['liste', List], ['tableau', Table2]]
const BOUTON = 'inline-flex h-10 items-center gap-1.5 rounded-full border border-bordure px-3 text-sm text-texte-2 transition-colors hover:border-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none'

/** La suite d'une annonce : un grand champ et ses boutons de mise en forme. nombreImages : un bouton par image à placer. */
export default function SuiteAnnonce({ libelle, valeur, onChange, nombreImages, langue }) {
  const { t } = usePreferences()
  const zone = useRef(null)
  const choix = useRef(null)

  // Après un bouton, le texte à remplacer est choisi, prêt à être écrit.
  useLayoutEffect(() => {
    if (!choix.current) return
    zone.current.focus()
    zone.current.setSelectionRange(...choix.current)
    choix.current = null
  })

  function mettre(forme, image) {
    const { selectionStart, selectionEnd } = zone.current
    const { texte, debut, fin } = inserer(valeur, selectionStart, selectionEnd, forme, image)
    if (texte.length > CORPS_MAX) return
    choix.current = [debut, fin]
    onChange(texte)
  }

  return (
    <div>
      <ZoneTexte ref={zone} libelle={libelle} lang={langue} rows={10} maxLength={CORPS_MAX} value={valeur} onChange={(e) => onChange(e.target.value)} />
      <div className="mt-2 flex flex-wrap gap-2">
        {FORMES.map(([forme, Icone]) => (
          <button key={forme} type="button" onClick={() => mettre(forme)} className={BOUTON}>
            <Icone aria-hidden="true" className="size-4" strokeWidth={1.75} />
            {t(`admin.annonces.forme.${forme}`)}
          </button>
        ))}
        {Array.from({ length: nombreImages }, (_, i) => (
          <button key={i} type="button" onClick={() => mettre('image', i + 1)} className={BOUTON}>
            <Image aria-hidden="true" className="size-4" strokeWidth={1.75} />
            {t('admin.annonces.forme.image', { n: i + 1 })}
          </button>
        ))}
      </div>
    </div>
  )
}
