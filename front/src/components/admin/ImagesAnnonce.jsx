import { ArrowDown, ArrowUp, ImagePlus, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { adresseImageAdmin, deplacer, IMAGES_MAX, LEGENDE_MAX, reduireImage } from '../../admin/annonces'
import { usePreferences } from '../../contexte/Preferences'
import CadreImage from '../annonces/CadreImage'

const ROND = 'grid size-10 shrink-0 place-items-center rounded-full text-texte-2 transition-colors hover:bg-voile hover:text-texte disabled:opacity-30 focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none'

/** Les images d'une annonce, cinq au plus : les ajouter (plusieurs à la fois), les ranger, les légender, les retirer. */
export default function ImagesAnnonce({ images, onChange, erreur, onErreur }) {
  const { t } = usePreferences()
  const [survol, setSurvol] = useState(false)
  const fichiers = useRef(null)
  const place = IMAGES_MAX - images.length

  async function ajouter(choisis) {
    const pris = [...choisis].slice(0, place)
    if (!pris.length) return
    const lues = await Promise.allSettled(pris.map(reduireImage))
    const neuves = lues.filter((l) => l.status === 'fulfilled').map((l) => ({ dataUrl: l.value, legende: '' }))
    onChange([...images, ...neuves].slice(0, IMAGES_MAX))
    if (neuves.length < pris.length) onErreur('admin.annonces.err.image')
    else if (choisis.length > place) onErreur('admin.annonces.err.images')
  }

  return (
    <div>
      <p className="mb-2 flex items-baseline justify-between text-sm font-medium">
        {t('admin.annonces.f.images')}
        <span className="chiffres text-xs font-normal text-texte-2">{images.length} / {IMAGES_MAX}</span>
      </p>
      {images.length > 0 && (
        <ul className="mb-3 divide-y divide-bordure rounded-2xl border border-bordure">
          {images.map((image, i) => (
            <li key={image.id ?? image.dataUrl} className="flex flex-wrap items-center gap-x-3 gap-y-2 p-3">
              <CadreImage src={adresseImageAdmin(image)} alt={t('admin.annonces.image.n', { n: i + 1 })} className="size-16 shrink-0 rounded-xl" />
              <div className="min-w-0 flex-1 basis-40">
                <p className="text-xs text-texte-2">{t(i ? 'admin.annonces.image.n' : 'admin.annonces.image.premiere', { n: i + 1 })}</p>
                <input
                  value={image.legende}
                  maxLength={LEGENDE_MAX}
                  aria-label={t('admin.annonces.image.legende', { n: i + 1 })}
                  placeholder={t('admin.annonces.image.legende.exemple')}
                  onChange={(e) => onChange(images.map((x, j) => (j === i ? { ...x, legende: e.target.value } : x)))}
                  className="mt-1 h-10 w-full rounded-xl border border-bordure-champ bg-surface px-3 text-base outline-none focus:border-action focus:ring-4 focus:ring-action/15"
                />
              </div>
              <div className="ml-auto flex">
                <button type="button" className={ROND} disabled={i === 0} aria-label={t('admin.annonces.image.monter', { n: i + 1 })} onClick={() => onChange(deplacer(images, i, -1))}><ArrowUp aria-hidden="true" className="size-4" /></button>
                <button type="button" className={ROND} disabled={i === images.length - 1} aria-label={t('admin.annonces.image.descendre', { n: i + 1 })} onClick={() => onChange(deplacer(images, i, 1))}><ArrowDown aria-hidden="true" className="size-4" /></button>
                <button type="button" className={ROND} aria-label={t('admin.annonces.image.retirerN', { n: i + 1 })} onClick={() => onChange(images.filter((_, j) => j !== i))}><Trash2 aria-hidden="true" className="size-4" /></button>
              </div>
            </li>
          ))}
        </ul>
      )}
      {place > 0 && (
        <button
          type="button"
          onClick={() => fichiers.current?.click()}
          onDragOver={(e) => { e.preventDefault(); setSurvol(true) }}
          onDragLeave={() => setSurvol(false)}
          onDrop={(e) => { e.preventDefault(); setSurvol(false); ajouter(e.dataTransfer.files) }}
          className={`flex w-full flex-col items-center gap-1 rounded-2xl border border-dashed px-4 py-5 text-center text-sm text-texte-2 transition-colors hover:border-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none ${survol ? 'border-action bg-action/8' : 'border-bordure-champ'}`}
        >
          <ImagePlus aria-hidden="true" className="size-6" strokeWidth={1.75} />
          {t(images.length ? 'admin.annonces.image.ajouter' : 'admin.annonces.image.choisir')}
          <span className="text-xs">{t('admin.annonces.image.aide')}</span>
        </button>
      )}
      <input ref={fichiers} type="file" multiple accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => { ajouter([...e.target.files]); e.target.value = '' }} />
      {erreur && <p role="alert" className="mt-2 text-xs text-erreur">{t(erreur)}</p>}
    </div>
  )
}
