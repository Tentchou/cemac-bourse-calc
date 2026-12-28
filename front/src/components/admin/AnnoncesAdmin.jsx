import { CircleAlert, CircleCheck } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { REGLAGES } from '../../admin/annonces'
import { jourDouala } from '../../admin/bulletinAuto'
import { lireAnnonces, masquerAnnonce, modifierReglagesAnnonces } from '../../api/admin'
import { usePreferences } from '../../contexte/Preferences'
import { direAnnonce } from '../annonces/annonces'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import { MessageErreur } from '../ui/Etats'
import { SqueletteFormulaire } from '../ui/Squelettes'
import FormulaireAnnonce from './FormulaireAnnonce'

/** Une ligne : le titre, sa date et son état, puis un bouton. */
function Ligne({ titre, detail, attenuee, children }) {
  return (
    <li className="flex items-center gap-3 py-3">
      <div className={`min-w-0 flex-1 ${attenuee ? 'opacity-60' : ''}`}>
        <p className="line-clamp-2 text-sm leading-snug font-semibold break-words">{titre}</p>
        <p className="mt-0.5 text-xs text-texte-2">{detail}</p>
      </div>
      {children}
    </li>
  )
}

/**
 * Rubrique « Annonces » (comptes Admin seulement) : écrire une nouvelle de la finance avec sa source et une image, la
 * publier ou la garder en brouillon ; allumer ou éteindre chaque annonce automatique, et en cacher une.
 */
export default function AnnoncesAdmin({ onSessionExpiree }) {
  const p = usePreferences()
  const { t, date } = p
  const [lu, setLu] = useState(undefined) // undefined : lecture · null : échec
  const [version, setVersion] = useState(0)
  const [modifiee, setModifiee] = useState(null)
  const [cleFormulaire, setCleFormulaire] = useState(0)
  const [succes, setSucces] = useState(null)
  const [erreur, setErreur] = useState(null)
  const [occupe, setOccupe] = useState(false)
  const haut = useRef(null)
  const expiree = useRef(onSessionExpiree)
  useEffect(() => {
    expiree.current = onSessionExpiree
  })

  useEffect(() => {
    const controleur = new AbortController()
    lireAnnonces(controleur.signal)
      .then(setLu)
      .catch((e) => {
        if (e.name === 'AbortError') return
        if (e.statut === 401) expiree.current()
        setLu(null)
      })
    return () => controleur.abort()
  }, [version])

  useEffect(() => {
    if (!succes) return undefined
    const minuteur = setTimeout(() => setSucces(null), 6000)
    return () => clearTimeout(minuteur)
  }, [succes])

  /** Ouvre le formulaire sur une annonce, ou vide (null). */
  function ouvrir(annonce) {
    setModifiee(annonce)
    setCleFormulaire((c) => c + 1)
    haut.current?.scrollIntoView({ block: 'start' })
  }

  async function agir(action) {
    if (occupe) return
    setOccupe(true)
    setErreur(null)
    try {
      setSucces((await action()).message)
      setVersion((v) => v + 1)
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setErreur(e.message)
    } finally {
      setOccupe(false)
    }
  }

  return (
    <div ref={haut} className="scroll-mt-32">
      <div className="mb-5">
        <h1 className="text-2xl font-bold sm:text-[1.75rem]">{t('admin.rubrique.annonces')}</h1>
        <p className="mt-1 text-sm text-texte-2">{t('admin.sous-titre.annonces')}</p>
      </div>

      {succes && (
        <p role="status" className="apparition mb-4 flex items-center gap-2 rounded-2xl border border-action/30 bg-action/8 px-4 py-3 text-sm">
          <CircleCheck aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2} />
          {succes}
        </p>
      )}
      {erreur && (
        <p role="alert" className="mb-4 flex items-start gap-2 text-sm text-erreur">
          <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" strokeWidth={2} />
          {erreur}
        </p>
      )}

      {lu === null ? (
        <MessageErreur erreur={{ cle: 'admin.annonces.lectureEchec' }} onReessayer={() => { setLu(undefined); setVersion((v) => v + 1) }} />
      ) : !lu ? (
        <SqueletteFormulaire champs={4} />
      ) : (
        <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
          <FormulaireAnnonce
            key={cleFormulaire}
            annonce={modifiee}
            onSessionExpiree={onSessionExpiree}
            onAnnuler={() => ouvrir(null)}
            onFini={(message) => { ouvrir(null); setErreur(null); setSucces(message); setVersion((v) => v + 1) }}
          />

          <div className="grid gap-4">
            <Carte as="section" aria-labelledby="annonces-ecrites" className="!p-4 sm:!p-6">
              <h2 id="annonces-ecrites" className="text-lg font-semibold">{t('admin.annonces.ecrites')}</h2>
              {lu.redigees.length ? (
                <ul className="mt-2 divide-y divide-bordure">
                  {lu.redigees.map((a) => (
                    <Ligne key={a.id} titre={a.titre} detail={a.publiee ? t('admin.annonces.publieeLe', { date: date(jourDouala(a.publieeLe)) }) : t('admin.annonces.enBrouillon')}>
                      <Bouton taille="petite" onClick={() => ouvrir(a)}>{t('admin.annonces.modifier')}</Bouton>
                    </Ligne>
                  ))}
                </ul>
              ) : (
                <p className="mt-2 text-sm text-texte-2">{t('admin.annonces.ecrites.vide')}</p>
              )}
            </Carte>

            <Carte as="section" aria-labelledby="annonces-auto" className="!p-4 sm:!p-6">
              <h2 id="annonces-auto" className="text-lg font-semibold">{t('admin.annonces.auto')}</h2>
              <p className="mt-1 text-sm text-texte-2">{t('admin.annonces.auto.aide')}</p>
              <ul className="mt-2 divide-y divide-bordure">
                {REGLAGES.map((r) => (
                  <li key={r}>
                    <label className="flex cursor-pointer items-start justify-between gap-4 py-3 text-sm">
                      <span>
                        {t(`admin.annonces.reglage.${r}`)}
                        {r === 'imageSeance' && <span className="mt-0.5 block text-xs text-texte-2">{t('admin.annonces.reglage.imageSeance.aide')}</span>}
                      </span>
                      <input
                        type="checkbox"
                        role="switch"
                        className="mt-0.5 size-5 shrink-0 accent-action"
                        checked={lu.reglages[r]}
                        disabled={occupe}
                        onChange={(e) => agir(() => modifierReglagesAnnonces({ ...lu.reglages, [r]: e.target.checked }))}
                      />
                    </label>
                  </li>
                ))}
              </ul>
              <ul className="divide-y divide-bordure border-t border-bordure">
                {lu.automatiques.map(({ annonce, masquee }) => (
                  <Ligne key={annonce.cle} titre={direAnnonce(annonce, p).titre} attenuee={masquee} detail={`${date(annonce.date)} · ${t(masquee ? 'admin.annonces.cachee' : 'admin.annonces.surLeSite')}`}>
                    <Bouton taille="petite" disabled={occupe} onClick={() => agir(() => masquerAnnonce(annonce.cle, !masquee))}>
                      {t(masquee ? 'admin.annonces.afficher' : 'admin.annonces.cacher')}
                    </Bouton>
                  </Ligne>
                ))}
              </ul>
            </Carte>
          </div>
        </div>
      )}
    </div>
  )
}
