/** Le visiteur a demandé moins d'animations sur son appareil. */
export const moinsDAnimations = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false
