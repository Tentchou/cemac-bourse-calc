import { useEffect } from 'react'
import { adresseCanonique, poserBalise, titreDocument } from './referencement'

/**
 * Le titre, la description et l'adresse canonique de la page affichée, pour l'onglet et pour Google (qui lit
 * la page après l'exécution du JavaScript). indexer : faux pour la page introuvable (« noindex »).
 */
export function useReferencement({ titre, description, indexer = true }) {
  useEffect(() => {
    document.title = titreDocument(titre)
    if (description)
      poserBalise(document, {
        selecteur: 'meta[name="description"]',
        creer: () => Object.assign(document.createElement('meta'), { name: 'description' }),
        attribut: 'content',
        valeur: description,
      })
    poserBalise(document, {
      selecteur: 'link[rel="canonical"]',
      creer: () => Object.assign(document.createElement('link'), { rel: 'canonical' }),
      attribut: 'href',
      valeur: indexer ? adresseCanonique(window.location.origin, window.location.pathname) : null,
    })
    poserBalise(document, {
      selecteur: 'meta[name="robots"]',
      creer: () => Object.assign(document.createElement('meta'), { name: 'robots' }),
      attribut: 'content',
      valeur: indexer ? null : 'noindex',
    })
  }, [titre, description, indexer])
}
