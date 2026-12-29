import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { usePreferences } from '../../../contexte/Preferences'
import { EVENEMENT_OUVRIR, noterPartage } from '../partage'
import { ContexteGuide } from './contexteGuide'
import { etapesFiche, ideesFiche } from './explications'
import PanneauGuide from './PanneauGuide'

/** La place laissée au-dessus du chiffre montré : l'en-tête du site (64 px) et un peu d'air. */
const DECALAGE = 80

/**
 * Entoure la fiche d'un titre : les blocs lui donnent leurs chiffres (useChiffresGuide), et leurs « ? » ouvrent
 * l'explication (PointGuide). Rien n'est demandé à l'API ni à l'IA : le guide marche même quand Wouri est en pause.
 */
export default function GuideFiche({ titre, children }) {
  const preferences = usePreferences()
  const [chiffres, setChiffres] = useState({})
  const [cle, setCle] = useState(null)
  const origine = useRef(null)

  const etapes = useMemo(() => etapesFiche(titre, chiffres, preferences), [titre, chiffres, preferences])
  const rang = etapes.findIndex((e) => e.cle === cle)
  const ouvert = rang >= 0

  const recevoir = useCallback((nom, valeur) => setChiffres((c) => (c[nom] === valeur ? c : { ...c, [nom]: valeur })), [])
  const ouvrir = useCallback((nouvelle) => {
    // Le bouton touché retrouve le focus à la fermeture.
    origine.current ??= document.activeElement
    setCle(nouvelle)
  }, [])
  const fermer = useCallback(() => {
    setCle(null)
    origine.current?.focus?.({ preventScroll: true })
    origine.current = null
  }, [])

  useEffect(() => noterPartage({ guide: ouvert }), [ouvert])
  useEffect(() => noterPartage({ fiche: { id: titre.id, idees: ideesFiche(titre, chiffres) } }), [titre, chiffres])
  useEffect(() => () => noterPartage({ guide: false, fiche: null }), [])

  // Le chiffre expliqué se place en haut de l'écran : le panneau, en bas, ne le cache jamais.
  useEffect(() => {
    const cible = cle && document.querySelector(`[data-guide="${cle}"]`)
    if (!cible) return
    const calme = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    window.scrollTo({ top: cible.getBoundingClientRect().top + window.scrollY - DECALAGE, behavior: calme ? 'auto' : 'smooth' })
  }, [cle])

  const valeur = useMemo(() => ({ cle, cles: etapes.map((e) => e.cle), ouvrir, recevoir }), [cle, etapes, ouvrir, recevoir])

  const poserQuestion = () => {
    fermer()
    document.dispatchEvent(new Event(EVENEMENT_OUVRIR))
  }

  return (
    <ContexteGuide.Provider value={valeur}>
      {children}
      {ouvert &&
        createPortal(
          <PanneauGuide etapes={etapes} rang={rang} onAller={(i) => setCle(etapes[i].cle)} onFermer={fermer} onQuestion={poserQuestion} />,
          document.body,
        )}
    </ContexteGuide.Provider>
  )
}
