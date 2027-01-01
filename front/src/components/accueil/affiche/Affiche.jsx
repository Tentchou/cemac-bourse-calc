import { useEffect, useMemo, useRef, useState } from 'react'
import { usePreferences } from '../../../contexte/Preferences'
import { marcheService, useRequete } from '../../../services'
import { aujourdhui } from '../../ui/date/dates'
import AfficheVoeux from '../../voeux/AfficheVoeux'
import { anneeDesVoeux } from '../../voeux/voeux'
import { GLISSEMENT, PERIODE, afficheParDefaut, suivant } from './regles'
import FicheAffiche from './FicheAffiche'
import { imageAffiche } from './images'
import { moinsDAnimations } from './mouvement'

/**
 * L'affiche de l'accueil : quelques titres de la cote défilent seuls, un toutes les 7 secondes, sans cadre ni bouton.
 * Le paysage se fond dans la page ; devant, les chiffres du dernier bulletin.
 *
 * Le défilement attend quand la souris ou le doigt est posé dessus, quand le lien a le focus, quand l'affiche sort de
 * l'écran ou que l'onglet est caché. Il ne démarre pas si le visiteur a demandé moins d'animations. Au doigt, on glisse.
 *
 * Pendant les vœux de bonne année, une vue de plus passe en premier.
 *
 * Tant que l'API n'a pas répondu (ou si elle ne répond pas), on voit l'ECMR de la page Méthodes. idParDefaut : son titre.
 */
export default function Affiche({ idParDefaut }) {
  const { t } = usePreferences()
  const { donnees } = useRequete((signal) => marcheService.affiche(signal), [])
  const [annee] = useState(() => anneeDesVoeux(aujourdhui()))
  const vues = useMemo(() => {
    const titres = donnees?.length ? donnees : afficheParDefaut(idParDefaut)
    return annee ? [{ isin: 'voeux', annee }, ...titres] : titres
  }, [donnees, idParDefaut, annee])

  const ref = useRef(null)
  const depart = useRef(null)
  const [{ indice, precedent }, setPosition] = useState({ indice: 0, precedent: null })
  const [pose, setPose] = useState(false)
  const [visible, setVisible] = useState(true)
  const nombre = vues.length
  const courant = Math.min(indice, nombre - 1)
  const aller = (pas) => setPosition(({ indice: i }) => ({ indice: suivant(i, pas, nombre), precedent: i }))

  useEffect(() => {
    let dansLEcran = true
    const noter = () => setVisible(dansLEcran && !document.hidden)
    const observateur = new IntersectionObserver(([entree]) => {
      dansLEcran = entree.isIntersecting
      noter()
    })
    observateur.observe(ref.current)
    document.addEventListener('visibilitychange', noter)
    return () => {
      observateur.disconnect()
      document.removeEventListener('visibilitychange', noter)
    }
  }, [])

  useEffect(() => {
    if (nombre < 2 || pose || !visible || moinsDAnimations()) return undefined
    const minuterie = setTimeout(() => setPosition(({ indice: i }) => ({ indice: suivant(i, 1, nombre), precedent: i })), PERIODE)
    return () => clearTimeout(minuterie)
  }, [courant, nombre, pose, visible])

  const lacher = (e) => {
    if (e.pointerType === 'mouse') return
    const ecart = depart.current === null ? 0 : e.clientX - depart.current
    depart.current = null
    setPose(false)
    if (nombre > 1 && Math.abs(ecart) > GLISSEMENT) aller(ecart < 0 ? 1 : -1)
  }

  const etat = (i) => (i === courant ? 'affiche-la' : i === precedent ? 'affiche-part' : '')
  // Seuls le titre montré, le suivant (chargé d'avance) et celui qui sort ont leur image.
  const utile = (i) => i === courant || i === precedent || i === suivant(courant, 1, nombre)

  return (
    <div
      ref={ref}
      role="group"
      aria-label={t('affiche.nom')}
      className="affiche"
      onPointerEnter={(e) => e.pointerType === 'mouse' && setPose(true)}
      onPointerLeave={(e) => e.pointerType === 'mouse' && setPose(false)}
      onPointerDown={(e) => {
        if (e.pointerType === 'mouse') return
        depart.current = e.clientX
        setPose(true)
      }}
      onPointerUp={lacher}
      onPointerCancel={() => {
        depart.current = null
        setPose(false)
      }}
      onFocus={(e) => e.target.matches(':focus-visible') && setPose(true)}
      onBlur={() => setPose(false)}
    >
      <div aria-hidden="true" className="affiche-decor">
        <div className="affiche-fond">
          {vues.map((titre, i) => (
            <div key={titre.isin} className={`affiche-vue ${etat(i)}`}>
              {utile(i) && <img src={imageAffiche(titre)} alt="" width="1400" height="1027" decoding="async" draggable="false" />}
            </div>
          ))}
          <div className="affiche-voile" />
        </div>
      </div>

      {/* Toutes les fiches occupent la même case : la hauteur est celle de la plus grande, la page ne bouge jamais. */}
      <div className="affiche-piste">
        {vues.map((vue, i) => (
          <div key={vue.isin} className={`affiche-titre ${vue.annee ? 'affiche-titre-voeux' : ''} ${etat(i)}`} inert={i !== courant}>
            {vue.annee ? <AfficheVoeux annee={vue.annee} /> : <FicheAffiche titre={vue} actif={i === courant} />}
          </div>
        ))}
      </div>
    </div>
  )
}
