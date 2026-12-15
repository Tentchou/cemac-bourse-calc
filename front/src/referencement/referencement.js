// Ce que chaque page publique dit aux moteurs de recherche : son titre, sa description, son adresse canonique
// (sans les paramètres : /titres/{id}?quantite=… est la même page que /titres/{id}) et, pour la page
// introuvable, « noindex ». Logique pure, testée dans referencement.test.js.

export const NOM_SITE = 'CEMAC Bourse Calc'

/** Le titre de l'onglet et des résultats Google : « Page · CEMAC Bourse Calc », ou le nom du site seul. */
export const titreDocument = (titre) => (titre ? `${titre} · ${NOM_SITE}` : NOM_SITE)

/** L'adresse canonique : l'origine et le chemin, sans paramètres ni « / » final (sauf l'accueil). */
export function adresseCanonique(origine, chemin) {
  const propre = chemin.length > 1 ? chemin.replace(/\/+$/, '') : '/'
  return `${origine}${propre || '/'}`
}

/** Pose (ou retire) une balise <meta name=…> ou <link rel=…> dans <head>. valeur null : retirée. */
export function poserBalise(document, { selecteur, creer, attribut, valeur }) {
  let balise = document.head.querySelector(selecteur)
  if (valeur == null) {
    balise?.remove()
    return
  }
  if (!balise) {
    balise = creer()
    document.head.append(balise)
  }
  balise.setAttribute(attribut, valeur)
}
