/** L'adresse publique du site : le seul endroit où elle est écrite. */
export const EMAIL_CONTACT = 'cemacboursecalc@gmail.com'

/** Le lien qui ouvre la messagerie du visiteur, objet déjà rempli. Le site n'envoie et n'enregistre rien. */
export const lienEmail = (objet) => `mailto:${EMAIL_CONTACT}?subject=${encodeURIComponent(objet)}`
