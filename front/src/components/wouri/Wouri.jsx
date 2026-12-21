import { X } from 'lucide-react'
import { useCallback, useEffect, useRef, useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { wouriService } from '../../services'
import { EVENEMENT_VISITE, visiteOuverte } from '../accueil/visite'
import AvatarWouri from './AvatarWouri'
import PanneauWouri from './PanneauWouri'
import { ROLES, STATUTS, amorceAMontrer, historiquePourApi, identifiantVisiteur, marquerAmorceVue } from './conversation'

/** Wouri demande son état un peu après l'affichage de la page : la page d'abord, l'assistante ensuite. */
const DELAI_ETAT = 2_000

const stockageLocal = () => {
  try {
    return globalThis.localStorage
  } catch {
    return undefined
  }
}

/**
 * La bulle « Demander à Wouri », en bas à droite de toutes les pages publiques, et son panneau. La bulle
 * n'apparaît que si l'administration a allumé Wouri. La conversation vit dans la page : elle reste en changeant
 * de page, et disparaît quand on ferme l'onglet.
 */
export default function Wouri() {
  const { t, langue } = usePreferences()
  const [etat, setEtat] = useState(null)
  const [ouvert, setOuvert] = useState(false)
  const [amorce, setAmorce] = useState(false)
  const [messages, setMessages] = useState([])
  const [attente, setAttente] = useState(false)
  const [visite, setVisite] = useState(visiteOuverte)
  const visiteur = useRef(null)
  const bulle = useRef(null)
  const suivant = useRef(0)

  const identifiant = () => (visiteur.current ??= identifiantVisiteur(stockageLocal(), () => globalThis.crypto.randomUUID()))

  useEffect(() => {
    const controleur = new AbortController()
    const minuterie = setTimeout(async () => {
      try {
        const lu = await wouriService.etat(identifiant(), controleur.signal)
        setEtat(lu)
        const s = stockageLocal()
        if (lu?.actif && amorceAMontrer(s)) setAmorce(true)
      } catch {
        setEtat(null) // API absente : pas de bulle, sans message.
      }
    }, DELAI_ETAT)
    return () => {
      clearTimeout(minuterie)
      controleur.abort()
    }
  }, [])

  // Pendant la visite guidée de l'accueil, la bulle se cache : elles occupent le même coin de l'écran.
  useEffect(() => {
    const suivre = () => setVisite(visiteOuverte())
    document.addEventListener(EVENEMENT_VISITE, suivre)
    suivre()
    return () => document.removeEventListener(EVENEMENT_VISITE, suivre)
  }, [])

  const fermerAmorce = () => {
    marquerAmorceVue(stockageLocal())
    setAmorce(false)
  }

  const ouvrir = () => {
    fermerAmorce()
    setOuvert(true)
  }

  const fermer = useCallback(() => {
    setOuvert(false)
    requestAnimationFrame(() => bulle.current?.focus())
  }, [])

  // Sur téléphone, un lien ferme le panneau (plein écran) pour montrer la page ; sur ordinateur, il reste ouvert.
  const surLien = useCallback(() => {
    if (window.matchMedia?.('(max-width: 639px)').matches) setOuvert(false)
  }, [])

  async function envoyer(question) {
    const visiteurMessage = { id: ++suivant.current, role: ROLES.visiteur, texte: question }
    const historique = historiquePourApi(messages)
    setMessages((m) => [...m, visiteurMessage])
    setAttente(true)
    try {
      const r = await wouriService.poser({ visiteur: identifiant(), question, langue, historique })
      setMessages((m) => [...m, { id: ++suivant.current, role: ROLES.wouri, texte: r.texte, liens: r.liens, statut: r.statut }])
      setEtat((e) => ({ ...e, actif: r.statut !== STATUTS.pause, questionsRestantes: r.questionsRestantes }))
    } catch (erreur) {
      const texte = erreur?.type === 'limite' ? t('wouri.erreur.vite') : erreur?.message && erreur.type === 'refus' ? erreur.message : t('wouri.erreur')
      setMessages((m) => [...m, { id: ++suivant.current, role: ROLES.wouri, texte, statut: STATUTS.indisponible }])
    } finally {
      setAttente(false)
    }
  }

  if (!etat?.actif && !ouvert) return null

  return (
    <>
      {!ouvert && !visite && (
        <div className="fixed right-4 bottom-4 z-30 flex flex-col items-end gap-2.5">
          {amorce && (
            <p role="status" className="apparition relative max-w-60 rounded-2xl rounded-br-sm bg-surface py-2.5 pr-8 pl-3 text-sm leading-snug shadow-haute bordure-fine">
              {t('wouri.amorce')}
              <button type="button" onClick={fermerAmorce} aria-label={t('wouri.amorce.fermer')}
                className="absolute top-1 right-1 grid size-7 place-items-center rounded-full text-texte-2 hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
                <X aria-hidden="true" className="size-4" />
              </button>
            </p>
          )}
          <button ref={bulle} type="button" onClick={ouvrir} aria-haspopup="dialog"
            className="flex h-14 items-center gap-2 rounded-full bg-action pr-5 pl-2 font-semibold text-sur-action shadow-haute transition-transform duration-150 hover:brightness-110 active:scale-[0.97] focus-visible:ring-2 focus-visible:ring-action focus-visible:ring-offset-2 focus-visible:outline-none">
            <AvatarWouri />
            {t('wouri.demander')}
          </button>
        </div>
      )}
      {ouvert && (
        <PanneauWouri etat={etat} messages={messages} attente={attente} onEnvoyer={envoyer} onFermer={fermer} onLien={surLien} />
      )}
    </>
  )
}
