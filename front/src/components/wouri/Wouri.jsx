import { X } from 'lucide-react'
import { useCallback, useEffect, useRef, useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { useRoute } from '../../routeur/Routeur'
import { wouriService } from '../../services'
import { EVENEMENT_VISITE, visiteOuverte } from '../accueil/visite'
import AvatarWouri from './AvatarWouri'
import PanneauWouri from './PanneauWouri'
import { EVENEMENT_OUVRIR, noterPartage } from './partage'
import { usePartage } from './usePartage'
import { ROLES, STATUTS, amorceAMontrer, historiquePourApi, identifiantVisiteur, marquerAmorceVue } from './conversation'

/** Wouri demande son état un peu après l'affichage de la page : la page d'abord, l'assistante ensuite. */
const DELAI_ETAT = 2_000

/** Bulles d'accueil (1re visite) : le bonjour, puis deux questions prêtes ; un clic sur une question la pose. */
const BULLES_AMORCE = [
  { id: 'bonjour' },
  { id: 'acheter', question: 'wouri.idee.3' },
  { id: 'seance', question: 'wouri.idee.1' },
]

/**
 * Pages où les bulles d'accueil restent cachées : elles couvriraient les montants ou le contact (la fiche a son invitation).
 * Rien n'est marqué « vu » : le visiteur les verra sur une autre page.
 */
const PAGES_SANS_BULLES = ['calendrier', 'portefeuille', 'annonces', 'annonce', 'apropos', 'fiche']

/** Sur l'accueil, les bulles attendent que le visiteur ait dépassé le bandeau : elles couvriraient l'affiche et la recherche. */
const PAGE_BANDEAU = 'accueil'
const HAUTEUR_ENTETE = 64

/** Durée de l'animation de sortie d'une bulle (cbc-wouri-sortie). */
const DUREE_SORTIE = 300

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
  const { route } = useRoute()
  const [bandeauPasse, setBandeauPasse] = useState(false)
  const bullesPermises = !PAGES_SANS_BULLES.includes(route.page) && (route.page !== PAGE_BANDEAU || bandeauPasse)
  const { guide, invite, fiche } = usePartage()
  const [etat, setEtat] = useState(null)
  const [ouvert, setOuvert] = useState(false)
  const [amorces, setAmorces] = useState([])
  const [sorties, setSorties] = useState([])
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
        if (lu?.actif && amorceAMontrer(s)) setAmorces(BULLES_AMORCE.map((b) => b.id))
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

  useEffect(() => {
    const bandeau = route.page === PAGE_BANDEAU && document.querySelector('[data-bandeau]')
    if (!bandeau) return undefined
    const observateur = new IntersectionObserver(([entree]) => setBandeauPasse(!entree.isIntersecting), { rootMargin: `-${HAUTEUR_ENTETE}px 0px 0px` })
    observateur.observe(bandeau)
    return () => {
      observateur.disconnect()
      setBandeauPasse(false)
    }
  }, [route.page])

  // Le guide de la fiche doit savoir s'il peut proposer de poser une question, et il peut ouvrir le panneau.
  useEffect(() => noterPartage({ actif: Boolean(etat?.actif) }), [etat?.actif])
  useEffect(() => {
    const suivre = () => {
      marquerAmorceVue(stockageLocal())
      setAmorces([])
      setOuvert(true)
    }
    document.addEventListener(EVENEMENT_OUVRIR, suivre)
    return () => document.removeEventListener(EVENEMENT_OUVRIR, suivre)
  }, [])

  const fermerAmorce = () => {
    marquerAmorceVue(stockageLocal())
    setAmorces([])
  }

  // Une croix ne ferme que sa bulle (après son animation de sortie) ; la dernière fermée, l'accueil ne revient plus.
  const fermerBulle = (id) => {
    setSorties((s) => [...s, id])
    setTimeout(() => {
      setSorties((s) => s.filter((x) => x !== id))
      setAmorces((a) => {
        const reste = a.filter((x) => x !== id)
        if (reste.length === 0) marquerAmorceVue(stockageLocal())
        return reste
      })
    }, DUREE_SORTIE)
  }

  const ouvrir = () => {
    fermerAmorce()
    setOuvert(true)
  }

  // Une question prête : Wouri s'ouvre et la pose (elle compte dans les questions du jour, s'il en reste).
  const poserIdee = (question) => {
    ouvrir()
    if (etat?.questionsRestantes !== 0) envoyer(question)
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
      const r = await wouriService.poser({ visiteur: identifiant(), question, langue, historique, titreId: fiche?.id })
      setMessages((m) => [...m, { id: ++suivant.current, role: ROLES.wouri, texte: r.texte, liens: r.liens, statut: r.statut }])
      setEtat((e) => ({ ...e, actif: r.statut !== STATUTS.pause, questionsRestantes: r.questionsRestantes }))
    } catch (erreur) {
      const texte = erreur?.type === 'limite' ? t('wouri.erreur.vite') : erreur?.message && erreur.type === 'refus' ? erreur.message : t('wouri.erreur')
      setMessages((m) => [...m, { id: ++suivant.current, role: ROLES.wouri, texte, statut: STATUTS.indisponible }])
    } finally {
      setAttente(false)
    }
  }

  // L'explication d'un chiffre occupe le même coin : Wouri revient, avec sa conversation, quand elle se ferme.
  if (guide || (!etat?.actif && !ouvert)) return null

  return (
    <>
      {!ouvert && !visite && !invite && (
        <div className="fixed right-4 bottom-4 z-30 flex flex-col items-end gap-2.5">
          {bullesPermises && amorces.length > 0 && (
            <div role="status" className="flex flex-col items-end gap-2">
              {BULLES_AMORCE.filter((b) => amorces.includes(b.id)).map(({ id, question }, rang) => (
                <div
                  key={id}
                  style={{ '--rang': rang }}
                  className={`wouri-verre relative max-w-68 rounded-2xl rounded-br-md text-sm leading-snug text-texte ${question ? 'wouri-question' : ''} ${sorties.includes(id) ? 'wouri-sortie' : ''}`}
                >
                  {question ? (
                    <button
                      type="button"
                      onClick={() => poserIdee(t(question))}
                      aria-label={t('wouri.amorce.poser', { question: t(question) })}
                      className="block w-full rounded-2xl rounded-br-md py-2.5 pr-10 pl-3.5 text-left font-semibold focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
                    >
                      {t(question)}
                      <span aria-hidden="true" className="ml-1 text-action">→</span>
                    </button>
                  ) : (
                    <p className="py-2.5 pr-10 pl-3.5">
                      <span className="block font-semibold">{t('wouri.bonjour')} 👋</span>
                      <span className="mt-0.5 block text-[0.8125rem] text-texte-2">{t('wouri.amorce')}</span>
                    </p>
                  )}
                  <button
                    type="button"
                    onClick={() => fermerBulle(id)}
                    aria-label={t('wouri.amorce.fermer')}
                    className="absolute top-1.5 right-1.5 grid size-6 place-items-center rounded-full bg-texte/10 text-texte-2 hover:bg-texte/20 hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
                  >
                    <X aria-hidden="true" className="size-3.5" />
                  </button>
                </div>
              ))}
            </div>
          )}
          <button ref={bulle} type="button" onClick={ouvrir} aria-haspopup="dialog"
            className="wouri-bouton flex h-14 items-center gap-2 rounded-full bg-action pr-5 pl-2 font-semibold text-sur-action focus-visible:ring-2 focus-visible:ring-action focus-visible:ring-offset-2 focus-visible:outline-none">
            <AvatarWouri enLigne />
            {t('wouri.demander')}
          </button>
        </div>
      )}
      {ouvert && (
        <PanneauWouri etat={etat} messages={messages} attente={attente} idees={fiche?.idees} onEnvoyer={envoyer} onFermer={fermer} onLien={surLien} />
      )}
    </>
  )
}
