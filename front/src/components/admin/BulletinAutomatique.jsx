import { RefreshCw, Upload } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { lancerImportAutomatique, lireImportAutomatique } from '../../api/admin'
import { estReussie, resumerPassage, STATUTS_SEANCE } from '../../admin/bulletinAuto'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Etiquette from '../ui/Etiquette'

/**
 * Encadré « Bulletin du site BVMAC » de la page Cours : l'état du dernier passage automatique, et
 * « Lancer maintenant » pour un passage sans attendre l'heure (mêmes règles côté API, 5 séances au plus).
 * Une séance « à vérifier » s'ouvre, déjà analysée, dans l'import manuel (onVerifier). Une séance au lien faux
 * (le site annonce le PDF d'une autre séance) ne se récupère pas : on dépose le bon PDF (onDeposer).
 */
export default function BulletinAutomatique({ onImporte, onVerifier, onDeposer, onSessionExpiree }) {
  const p = usePreferences()
  const { t } = p
  const [rapport, setRapport] = useState(undefined) // undefined : lecture · null : aucun passage
  const [enCours, setEnCours] = useState(false)
  const [erreur, setErreur] = useState(null)
  // Lu une fois à l'ouverture de la page : le rappel du parent peut changer à chaque rendu.
  const expiree = useRef(onSessionExpiree)
  useEffect(() => {
    expiree.current = onSessionExpiree
  })

  useEffect(() => {
    const controleur = new AbortController()
    lireImportAutomatique(controleur.signal)
      .then(setRapport)
      .catch((e) => {
        if (e.name === 'AbortError') return
        if (e.statut === 401) expiree.current()
        setRapport(null)
      })
    return () => controleur.abort()
  }, [])

  async function lancer() {
    setEnCours(true)
    setErreur(null)
    try {
      const nouveau = await lancerImportAutomatique()
      setRapport(nouveau)
      const compter = (statut) => nouveau.seances.filter((s) => s.statut === statut).length
      const importees = compter(STATUTS_SEANCE.importee) + compter(STATUTS_SEANCE.importeeAvecEcart)
      const syntheses = compter(STATUTS_SEANCE.syntheseAjoutee)
      const messages = [importees && t('admin.auto.importees', { n: importees }), syntheses && t('admin.auto.syntheses', { n: syntheses })].filter(Boolean)
      if (messages.length) onImporte(messages.join(' '))
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setErreur(e.message)
    } finally {
      setEnCours(false)
    }
  }

  const resume = resumerPassage(rapport)
  const quand = resume && (resume.aujourdhui ? t('admin.auto.aujourdhui', { heure: resume.heure }) : t('admin.auto.le', { date: p.date(resume.jour), heure: resume.heure }))

  return (
    <Carte as="section" aria-labelledby="titre-bulletin-auto" className="mb-4 !p-4 sm:!p-5">
      <div className="flex flex-wrap items-start gap-3">
        <div className="min-w-0 flex-[1_1_14rem]">
          <h2 id="titre-bulletin-auto" className="text-base font-bold">
            {t('admin.auto.titre')}
          </h2>
          <p className="mt-0.5 text-sm text-texte-2">{t('admin.auto.aide')}</p>
        </div>
        <Bouton taille="petite" variante="action" icone={RefreshCw} onClick={lancer} chargement={enCours} disabled={enCours} className="max-sm:w-full">
          {enCours ? t('admin.auto.encours') : t('admin.auto.lancer')}
        </Bouton>
      </div>

      <p className="mt-3 text-sm text-texte-2" aria-live="polite">
        {rapport === undefined
          ? t('admin.auto.lecture')
          : !resume
            ? t('admin.auto.jamais')
            : [
                t('admin.auto.dernier', { quand }),
                resume.rienDeNouveau && t('admin.auto.rien'),
                resume.derniereSeance && t('admin.auto.base', { date: p.date(resume.derniereSeance) }),
              ]
                .filter(Boolean)
                .join(' · ')}
      </p>

      {(erreur || resume?.erreur) && (
        <p role="alert" className="mt-2 rounded-xl border border-erreur/30 bg-erreur/8 px-3 py-2 text-sm">
          {erreur ?? resume.erreur}
        </p>
      )}

      {resume?.seances.length > 0 && (
        <ul className="mt-3 flex flex-col divide-y divide-bordure border-t border-bordure">
          {resume.seances.map((s) => {
            const ok = estReussie(s.statut)
            const avecEcart = s.statut === STATUTS_SEANCE.importeeAvecEcart
            const lienFaux = s.statut === STATUTS_SEANCE.lienFaux
            const etiquette = s.statut === STATUTS_SEANCE.syntheseAjoutee ? 'admin.auto.synthese' : avecEcart ? 'admin.auto.importeeEcart' : ok ? 'admin.auto.importee' : lienFaux ? 'admin.auto.lienFaux' : 'admin.auto.averifier'
            return (
              <li key={s.dateSeance} className="flex flex-wrap items-center gap-x-3 gap-y-1.5 py-2.5 text-sm">
                <span className="font-medium">{t('admin.auto.seance', { date: p.date(s.dateSeance) })}</span>
                <Etiquette ton={ok && !avecEcart ? 'action' : 'orange'} point>
                  {t(etiquette)}
                </Etiquette>
                {avecEcart && <span className="basis-full text-texte-2">{s.detail}</span>}
                {!ok && (
                  <>
                    {s.detail && <span className="basis-full text-texte-2">{s.detail}</span>}
                    {lienFaux ? (
                      <Bouton taille="petite" icone={Upload} onClick={onDeposer}>
                        {t('admin.auto.deposer')}
                      </Bouton>
                    ) : (
                      <Bouton taille="petite" onClick={() => onVerifier(s.dateSeance)}>
                        {t('admin.auto.verifier')}
                      </Bouton>
                    )}
                  </>
                )}
              </li>
            )
          })}
        </ul>
      )}
    </Carte>
  )
}
