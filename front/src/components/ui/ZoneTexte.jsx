import { CircleAlert } from 'lucide-react'
import { useId } from 'react'

/** Texte sur plusieurs lignes, au gabarit de Champ, avec le compte des caractères quand maxLength est donné. */
export default function ZoneTexte({ libelle, erreur, className = '', value = '', maxLength, rows = 4, ...zone }) {
  const id = useId()
  return (
    <div className={`min-w-0 ${className}`}>
      <label htmlFor={id} className="mb-2 block text-sm font-medium text-texte">{libelle}</label>
      <textarea
        id={id}
        rows={rows}
        value={value}
        maxLength={maxLength}
        aria-invalid={erreur ? true : undefined}
        aria-describedby={erreur ? `${id}-aide` : undefined}
        className={`block w-full resize-y rounded-2xl border bg-surface px-4 py-3 text-base leading-relaxed text-texte outline-none transition-[border-color,box-shadow] duration-150 ease-douce ${
          erreur ? 'border-erreur ring-4 ring-erreur/12' : 'border-bordure-champ hover:border-texte-2 focus:border-action focus:ring-4 focus:ring-action/15'
        }`}
        {...zone}
      />
      <p className="mt-2 flex items-start gap-1.5 text-xs leading-5 text-texte-2">
        {erreur && (
          <span id={`${id}-aide`} className="flex items-start gap-1.5 text-erreur">
            <CircleAlert aria-hidden="true" className="mt-0.5 size-3.5 shrink-0" strokeWidth={2} />
            {erreur}
          </span>
        )}
        {maxLength && <span className="chiffres ml-auto">{value.length} / {maxLength}</span>}
      </p>
    </div>
  )
}
