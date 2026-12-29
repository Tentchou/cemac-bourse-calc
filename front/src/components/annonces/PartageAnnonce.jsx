import { CircleDashed, Share2 } from 'lucide-react'
import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { partagerImage } from '../marche/imagePartage'
import Bouton from '../ui/Bouton'
import { cheminAnnonce, statutPermis } from './annonces'

/** Partage un lien par le menu du téléphone ; sinon, le copie. Rend 'partage', 'annule' ou 'copie'. */
async function partagerLien(titre, url) {
  if (navigator.share) {
    try {
      await navigator.share({ title: titre, url })
      return 'partage'
    } catch (e) {
      if (e?.name === 'AbortError') return 'annule'
    }
  }
  await navigator.clipboard.writeText(url)
  return 'copie'
}

/** « Mettre en statut » (l'image en hauteur) et « Partager » (le lien de la page). dite : direAnnonce(annonce). */
export default function PartageAnnonce({ annonce, dite, imageSeance }) {
  const { t, langue, date } = usePreferences()
  const [etat, setEtat] = useState(null)
  const [prete, setPrete] = useState(null) // l'image faite, quand le téléphone demande un second toucher
  const imagePrete = prete?.langue === langue ? prete.blob : null
  const adresse = window.location.origin + cheminAnnonce(annonce)

  async function dessiner() {
    const { dessinerStatut } = await import('./imageStatut')
    return dessinerStatut({
      ...dite.statut, categorie: t(`annonces.categorie.${annonce.categorie}`), date: date(annonce.date),
      source: t('annonces.source', { source: dite.source }), photo: dite.image, site: window.location.host, mention: t('marche.image.mention'),
    })
  }

  async function mettreEnStatut() {
    setEtat('encours')
    try {
      const blob = imagePrete ?? (await dessiner())
      // Au second toucher, plus d'attente : si le téléphone refuse encore, l'image est enregistrée.
      const issue = await partagerImage(blob, `annonce-${annonce.date}.jpg`, `${dite.titre}\n${adresse}`, { signalerRefus: !imagePrete })
      setPrete(issue === 'refuse' ? { blob, langue } : null)
      setEtat(issue === 'telecharge' ? 'telecharge' : issue === 'refuse' ? 'prete' : null)
    } catch {
      setEtat('erreur')
    }
  }

  async function partager() {
    try {
      const issue = await partagerLien(dite.titre, adresse)
      setEtat(issue === 'copie' ? 'copie' : null)
    } catch {
      setEtat('erreur')
    }
  }

  return (
    <div>
      <div className="flex flex-wrap gap-2">
        {statutPermis(annonce, imageSeance) && (
          <Bouton taille="petite" icone={CircleDashed} chargement={etat === 'encours'} disabled={etat === 'encours'} onClick={mettreEnStatut} className="h-11 [&_svg]:text-whatsapp">
            {t(imagePrete ? 'annonces.statut.prete' : 'annonces.statut')}
          </Bouton>
        )}
        <Bouton taille="petite" icone={Share2} onClick={partager} className="h-11">{t('annonces.partager')}</Bouton>
      </div>
      {etat && etat !== 'encours' && (
        <p role={etat === 'erreur' ? 'alert' : 'status'} className={`mt-2 text-sm ${etat === 'erreur' ? 'text-erreur' : 'text-texte-2'}`}>{t(`annonces.etat.${etat}`)}</p>
      )}
    </div>
  )
}
