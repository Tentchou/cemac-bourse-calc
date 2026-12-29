import { Maximize2 } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { decouperPhrase } from './corps'

function Phrase({ texte }) {
  return decouperPhrase(texte).map((m, i) =>
    m.lien ? (
      <a key={i} href={m.lien} target="_blank" rel="noopener noreferrer" className="font-medium break-words text-action underline underline-offset-2 hover:text-texte">{m.texte}</a>
    ) : m.gras ? (
      <strong key={i} className="font-semibold text-texte">{m.texte}</strong>
    ) : (
      m.texte
    ),
  )
}

/** Une image de l'annonce, entière à sa vraie forme ; un toucher l'agrandit. */
export function ImageAnnonce({ image, onAgrandir, eager = false, className = '' }) {
  const { t } = usePreferences()
  return (
    <figure className={className}>
      <button type="button" onClick={onAgrandir} aria-label={t('annonces.image.agrandir')} className="group relative mx-auto block w-fit max-w-full overflow-hidden rounded-2xl focus-visible:ring-2 focus-visible:ring-action focus-visible:ring-offset-2 focus-visible:ring-offset-fond focus-visible:outline-none">
        <img src={image.src} alt={image.legende ?? ''} loading={eager ? 'eager' : 'lazy'} className="max-h-[34rem] w-auto max-w-full bg-voile" />
        <span aria-hidden="true" className="absolute right-3 bottom-3 grid size-9 place-items-center rounded-full bg-[#14213d]/80 text-white transition-transform group-hover:scale-110"><Maximize2 className="size-4" /></span>
      </button>
      {image.legende && <figcaption className="mt-2 text-center text-sm text-texte-2">{image.legende}</figcaption>}
    </figure>
  )
}

/** Vrai si toute la colonne porte des chiffres : elle s'aligne alors à droite. */
const deChiffres = (lignes, c) => lignes.length > 0 && lignes.every((l) => /^[+\-−≈]?\s?\d/.test(l[c] ?? ''))

function TableauAnnonce({ entete, lignes }) {
  const alignes = entete.map((_, c) => c > 0 && deChiffres(lignes, c))
  const cote = (c) => (alignes[c] ? 'text-right' : 'text-left')
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-[0.9375rem] text-texte">
        <thead>
          <tr className="border-b border-bordure-champ">
            {entete.map((e, c) => <th key={c} scope="col" className={`py-2.5 text-sm font-semibold ${c ? 'pl-4' : ''} ${cote(c)}`}>{e}</th>)}
          </tr>
        </thead>
        <tbody>
          {lignes.map((l, i) => (
            <tr key={i} className="border-b border-bordure">
              {entete.map((_, c) => (
                <td key={c} className={`py-3 align-top ${c ? 'pl-4' : ''} ${cote(c)} ${alignes[c] ? 'chiffres whitespace-nowrap' : ''} ${c && c === entete.length - 1 ? 'font-semibold' : ''}`}><Phrase texte={l[c] ?? ''} /></td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Les blocs de decouperCorps, mis en page. images : [{ src, legende }] ; onAgrandir(rang) ouvre une image. */
export default function CorpsAnnonce({ blocs, images, langue, onAgrandir }) {
  return (
    <div lang={langue} className="flex flex-col gap-5 text-[1.0625rem] leading-[1.7] break-words text-texte-2">
      {blocs.map((b, i) => {
        if (b.type === 'titre') return <h2 key={i} className="mt-4 text-xl font-bold text-texte sm:text-2xl"><Phrase texte={b.texte} /></h2>
        if (b.type === 'liste')
          return (
            <ul key={i} className="flex list-disc flex-col gap-2 pl-5 marker:text-action">
              {b.points.map((p, j) => <li key={j}><Phrase texte={p} /></li>)}
            </ul>
          )
        if (b.type === 'tableau') return <TableauAnnonce key={i} {...b} />
        if (b.type === 'image') {
          const image = images[b.numero - 1]
          return image ? <ImageAnnonce key={i} image={image} onAgrandir={() => onAgrandir(b.numero - 1)} className="my-2" /> : null
        }
        return <p key={i} className="whitespace-pre-line"><Phrase texte={b.texte} /></p>
      })}
    </div>
  )
}
