import { traits } from './voeux'

const ORANGE = 'var(--cbc-orange)'
const CLAIR = 'var(--affiche-orange)'
const BLEU = 'var(--affiche-capital-2)'
const BLANC = '#fff'

const FEUX = [
  { x: 200, y: 108, rayon: 92, nombre: 26, couleurs: [ORANGE, CLAIR, BLANC], attente: 0 },
  { x: 66, y: 78, rayon: 54, nombre: 18, couleurs: [BLEU, BLANC], attente: -1.5 },
  { x: 336, y: 72, rayon: 58, nombre: 18, couleurs: [CLAIR, BLANC, BLEU], attente: -3 },
]

/** Trois feux d'artifice dessinés qui s'ouvrent à tour de rôle (immobiles si le visiteur a demandé moins d'animations). Décoratif. */
export default function FeuxArtifice() {
  return (
    <svg viewBox="0 0 400 210" fill="none" aria-hidden="true" className="voeux-feux">
      {FEUX.map(({ x, y, rayon, nombre, couleurs, attente }) => (
        <g key={x} transform={`translate(${x} ${y})`}>
          <g className="voeux-feu" strokeLinecap="round" style={{ animationDelay: `${attente}s` }}>
            {traits(rayon, nombre).map(({ de, a, pointe }, i) => {
              const couleur = couleurs[i % couleurs.length]
              return (
                <g key={i}>
                  <path d={`M${de.join(' ')} L${a.join(' ')}`} style={{ stroke: couleur }} strokeWidth={rayon / 40} />
                  <circle cx={pointe[0]} cy={pointe[1]} r={rayon / 34} style={{ fill: couleur }} />
                </g>
              )
            })}
          </g>
        </g>
      ))}
    </svg>
  )
}
