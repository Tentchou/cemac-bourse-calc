import { Activity, Building2, CalendarDays, CircleDashed, ExternalLink, Landmark, Megaphone, Share2 } from 'lucide-react'
import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { Lien } from '../../routeur/Routeur'
import { partagerImage } from '../marche/imagePartage'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Etiquette from '../ui/Etiquette'
import { adresseAnnonce, direAnnonce, statutPermis } from './annonces'

const ICONES = { Marche: Activity, Paiement: CalendarDays, Societe: Building2, Institution: Landmark, Info: Megaphone }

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

const LIEN = 'inline-flex min-h-8 w-fit items-center gap-1.5 rounded-full text-sm font-semibold text-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none'

/**
 * Une annonce : type et date, titre, texte, lien, source, puis « Mettre en statut » (l'image en hauteur) et
 * « Partager » (le lien). À la une : en grand, l'image à gauche sur ordinateur. choisie : ouverte depuis un lien partagé.
 */
export default function CarteAnnonce({ annonce, imageSeance, choisie = false }) {
  const preferences = usePreferences()
  const { t, dateLongue, date } = preferences
  const [etat, setEtat] = useState(null)
  const [prete, setPrete] = useState(null) // l'image faite, quand le téléphone demande un second toucher
  const dite = direAnnonce(annonce, preferences)
  const { titre, texte, source, lien, image, langue } = dite
  const imagePrete = prete?.langue === preferences.langue ? prete.blob : null
  const aLaUne = Boolean(annonce.redigee?.aLaUne)
  const Icone = ICONES[annonce.categorie] ?? Megaphone
  const categorie = t(`annonces.categorie.${annonce.categorie}`)

  async function dessiner() {
    const { dessinerStatut } = await import('./imageStatut')
    return dessinerStatut({
      ...dite.statut, categorie, date: date(annonce.date), source: t('annonces.source', { source }), photo: image,
      site: window.location.host, mention: t('marche.image.mention'),
    })
  }

  async function mettreEnStatut() {
    setEtat('encours')
    try {
      const blob = imagePrete ?? (await dessiner())
      // Au second toucher, plus d'attente : si le téléphone refuse encore, l'image est enregistrée.
      const issue = await partagerImage(blob, `annonce-${annonce.date}.jpg`, `${titre}\n${adresseAnnonce(annonce, dite, window.location.origin)}`, { signalerRefus: !imagePrete })
      setPrete(issue === 'refuse' ? { blob, langue: preferences.langue } : null)
      setEtat(issue === 'telecharge' ? 'telecharge' : issue === 'refuse' ? 'prete' : null)
    } catch {
      setEtat('erreur')
    }
  }

  async function partager() {
    try {
      const issue = await partagerLien(titre, adresseAnnonce(annonce, dite, window.location.origin))
      setEtat(issue === 'copie' ? 'copie' : null)
    } catch {
      setEtat('erreur')
    }
  }

  return (
    <Carte
      as="article"
      sansMarge
      id={annonce.cle}
      aria-labelledby={`${annonce.cle}-titre`}
      className={`flex scroll-mt-24 flex-col overflow-hidden ${aLaUne ? 'md:col-span-2 md:flex-row' : ''} ${choisie ? 'ring-2 ring-action' : ''}`}
    >
      {image ? (
        <img
          src={image}
          alt=""
          loading={aLaUne ? 'eager' : 'lazy'}
          className={`w-full bg-voile object-cover ${aLaUne ? 'aspect-video md:aspect-auto md:min-h-60 md:w-[44%]' : 'aspect-video'}`}
        />
      ) : (
        aLaUne && (
          <span aria-hidden="true" className="grid min-h-36 place-items-center bg-linear-to-br from-[#1f5bd6] to-[#14213d] text-white md:min-h-60 md:w-[44%]">
            <Icone className="size-16" strokeWidth={1.5} />
          </span>
        )
      )}
      <div className="flex min-w-0 flex-1 flex-col p-4 sm:p-5">
        <p className="flex flex-wrap items-center gap-x-3 gap-y-2 text-xs text-texte-2">
          <Etiquette ton={annonce.categorie === 'Paiement' ? 'orange' : 'action'} icone={Icone}>{categorie}</Etiquette>
          <time dateTime={annonce.date} className="first-letter:uppercase">{dateLongue(annonce.date)}</time>
        </p>
        <h2 id={`${annonce.cle}-titre`} lang={langue} className={`mt-3 font-titre leading-snug font-bold break-words ${aLaUne ? 'text-xl sm:text-2xl' : 'text-lg'}`}>{titre}</h2>
        <p lang={langue} className="mt-1.5 text-[0.9375rem] leading-relaxed break-words whitespace-pre-line text-texte-2">{texte}</p>
        {lien?.vers && <Lien vers={lien.vers} className={`${LIEN} mt-2`}>{lien.libelle} →</Lien>}
        {lien?.href && (
          <a href={lien.href} target="_blank" rel="noopener noreferrer" className={`${LIEN} mt-2`}>
            {lien.libelle}
            <ExternalLink aria-hidden="true" className="size-3.5" strokeWidth={2} />
          </a>
        )}
        <p className="mt-1 mb-4 text-xs text-texte-2">{t('annonces.source', { source })}</p>
        <div className="mt-auto flex flex-wrap gap-2">
          {statutPermis(annonce, imageSeance) && (
            <Bouton variante="whatsapp" taille="petite" icone={CircleDashed} chargement={etat === 'encours'} disabled={etat === 'encours'} onClick={mettreEnStatut} className="h-11 max-sm:flex-1">
              {t(imagePrete ? 'annonces.statut.prete' : 'annonces.statut')}
            </Bouton>
          )}
          <Bouton taille="petite" icone={Share2} onClick={partager} className="h-11">{t('annonces.partager')}</Bouton>
        </div>
        {etat && etat !== 'encours' && (
          <p role={etat === 'erreur' ? 'alert' : 'status'} className={`mt-2 text-sm ${etat === 'erreur' ? 'text-erreur' : 'text-texte-2'}`}>{t(`annonces.etat.${etat}`)}</p>
        )}
      </div>
    </Carte>
  )
}
