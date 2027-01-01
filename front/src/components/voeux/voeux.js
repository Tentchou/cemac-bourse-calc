// Les vœux de bonne année : quand les montrer, et le dessin du feu d'artifice. Fonctions pures, testées dans voeux.test.js.

/** Les vœux en cours : du premier au dernier jour compris, puis ils disparaissent seuls. Pour l'an prochain, changer ces trois valeurs. */
export const VOEUX = { annee: 2027, debut: '2027-01-01', fin: '2027-01-10' }

/** L'année à souhaiter ce jour-là (« AAAA-MM-JJ »), ou null en dehors de la période. */
export const anneeDesVoeux = (jour, voeux = VOEUX) => (jour >= voeux.debut && jour <= voeux.fin ? voeux.annee : null)

/** Un feu d'artifice centré sur 0 : des traits qui partent du centre (un long, un court), chacun avec sa pointe. */
export function traits(rayon, nombre) {
  return Array.from({ length: nombre }, (_, i) => {
    const angle = (i / nombre) * 2 * Math.PI + 0.1
    const longueur = rayon * (i % 2 ? 0.72 : 1)
    const point = (part) => [Math.cos(angle) * longueur * part, Math.sin(angle) * longueur * part].map((v) => Number(v.toFixed(1)))
    return { de: point(0.34), a: point(0.82), pointe: point(1) }
  })
}
