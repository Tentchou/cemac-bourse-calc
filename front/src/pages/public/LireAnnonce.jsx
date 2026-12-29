import { ArrowLeft, ChevronRight, ExternalLink } from 'lucide-react'
import { useEffect, useState } from 'react'
import { adresseImage, direAnnonce, jourAnnonce, lireAdresse } from '../../components/annonces/annonces'
import { decouperCorps, imagesPlacees, minutesLecture } from '../../components/annonces/corps'
import CorpsAnnonce, { ImageAnnonce } from '../../components/annonces/CorpsAnnonce'
import LigneAnnonce, { TypeAnnonce } from '../../components/annonces/LigneAnnonce'
import PartageAnnonce from '../../components/annonces/PartageAnnonce'
import Visionneuse from '../../components/annonces/Visionneuse'
import { Page } from '../../components/mise-en-page/MiseEnPage'
import { MessageErreur } from '../../components/ui/Etats'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'
import { Lien, useRoute } from '../../routeur/Routeur'
import { annoncesService, TYPES_ERREUR, useRequete } from '../../services'

const A_LIRE_AUSSI = 3

/** Un accès à une autre page du site : la fiche du titre, la séance, le calendrier. */
function Acces({ vers, libelle, aide }) {
  return (
    <Lien vers={vers} className="flex items-center justify-between gap-3 rounded-2xl border border-bordure bg-surface px-4 py-3.5 transition-colors hover:border-action focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
      <span className="min-w-0">
        <span className="block font-semibold break-words">{libelle}</span>
        {aide && <span className="mt-0.5 block text-sm text-texte-2">{aide}</span>}
      </span>
      <ChevronRight aria-hidden="true" className="size-5 shrink-0 text-texte-2" strokeWidth={1.75} />
    </Lien>
  )
}

/**
 * La page d'une annonce : résumé, suite, images, source, puis le partage. Écrite : son texte entier est demandé à
 * l'API, et son résumé s'affiche dès que la liste est là. Faite par le site : tout vient de la liste ; si elle n'y est
 * plus (une vieille séance), la page du site dont elle parle s'ouvre à la place.
 */
export default function LireAnnonce({ adresse }) {
  const preferences = usePreferences()
  const { t, dateLongue } = preferences
  const { naviguer } = useRoute()
  const { cle, id, repli } = lireAdresse(adresse) ?? {}
  const liste = useRequete((signal) => annoncesService.lister(signal), [])
  const entiere = useRequete((signal) => (id ? annoncesService.lire(id, signal) : null), [id])
  const [grande, setGrande] = useState(null)

  const annonces = liste.donnees?.annonces ?? []
  const deLaListe = annonces.find((a) => a.cle === cle)
  const e = entiere.donnees
  const annonce = e ? { cle, categorie: e.categorie, date: e.date, redigee: { ...e, imageId: e.images[0]?.id } } : deLaListe
  const dite = annonce && direAnnonce(annonce, preferences)
  const perdue = Boolean(repli && liste.donnees && !deLaListe)
  const erreur = !cle ? { type: TYPES_ERREUR.introuvable } : id ? entiere.erreur : liste.erreur

  useReferencement({ titre: dite?.titre ?? t('seo.annonces.titre'), description: dite?.texte, indexer: Boolean(id) && !erreur })
  useEffect(() => {
    if (perdue) naviguer(repli, { remplacer: true })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [perdue, repli])

  const retour = (
    <Lien vers="/annonces" className="inline-flex min-h-11 w-fit items-center gap-2 rounded-full text-sm font-semibold text-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
      <ArrowLeft aria-hidden="true" className="size-4" strokeWidth={2} />
      {t('annonces.retour')}
    </Lien>
  )

  if (!annonce) {
    return (
      <Page>
        <div className="flex flex-col gap-4">
          {retour}
          {erreur ? (
            <MessageErreur erreur={erreur} cles={{ introuvable: 'annonces.introuvable' }} onReessayer={erreur.type === TYPES_ERREUR.introuvable ? undefined : id ? entiere.recharger : liste.recharger} />
          ) : (
            <>
              <Forme className="h-10 w-3/4 rounded-xl" />
              <Forme className="h-20 w-full max-w-2xl rounded-2xl" />
              <Forme className="h-72 w-full max-w-2xl rounded-2xl" />
            </>
          )}
        </div>
      </Page>
    )
  }

  const images = (e?.images ?? []).map((i) => ({ src: adresseImage(i.id), legende: i.legende }))
  const blocs = decouperCorps(dite.corps)
  const placees = imagesPlacees(blocs)
  // La première image va sur le côté, sauf si le texte la place ; celles que le texte ne place pas suivent le texte.
  const couverture = images.length > 0 && !placees.has(1)
  const suivantes = images.map((image, rang) => ({ image, rang })).filter(({ rang }) => rang > 0 && !placees.has(rang + 1))
  const minutes = minutesLecture(dite.corps)
  const autres = annonces.filter((a) => a.cle !== cle).sort((x, y) => (y.categorie === annonce.categorie) - (x.categorie === annonce.categorie)).slice(0, A_LIRE_AUSSI)
  const acces = e?.titreLie
    ? { vers: `/titres/${e.titreLie.id}`, libelle: t('annonces.titreLie', { nom: e.titreLie.nom }), aide: t('annonces.titreLie.aide') }
    : dite.lien?.vers && { vers: dite.lien.vers, libelle: dite.lien.libelle }
  const cote = couverture || acces

  return (
    <Page className="!gap-0">
      {retour}
      <article className={`apparition mt-3 grid gap-x-12 gap-y-6 ${cote ? 'lg:grid-cols-[minmax(0,1fr)_20rem] lg:grid-rows-[auto_1fr]' : ''}`}>
        <header className="min-w-0 max-w-[44rem]">
          <p className="flex flex-wrap items-center gap-x-2.5 text-sm text-texte-2">
            <TypeAnnonce categorie={annonce.categorie} />
            <time dateTime={jourAnnonce(annonce)} className="first-letter:uppercase">{dateLongue(jourAnnonce(annonce))}</time>
            {minutes > 0 && <span>· {t('annonces.minutes', { n: minutes })}</span>}
          </p>
          <h1 lang={dite.langue} className="mt-3 text-[1.75rem] leading-tight font-extrabold text-balance break-words sm:text-4xl">{dite.titre}</h1>
          <p lang={dite.langue} className="mt-4 text-lg leading-relaxed break-words whitespace-pre-line sm:text-xl sm:leading-relaxed">{dite.texte}</p>
        </header>

        {cote && (
          <aside className="flex min-w-0 flex-col gap-4 lg:sticky lg:top-24 lg:col-start-2 lg:row-span-2 lg:row-start-1 lg:self-start">
            {couverture && <ImageAnnonce image={images[0]} eager onAgrandir={() => setGrande(0)} className="max-lg:[&_img]:max-h-[26rem] lg:[&_button]:w-full lg:[&_img]:max-h-none lg:[&_img]:w-full" />}
            {acces && <div className={couverture ? 'max-lg:hidden' : ''}><Acces {...acces} /></div>}
          </aside>
        )}

        <div className="flex min-w-0 max-w-[44rem] flex-col gap-6">
          {blocs.length > 0 && (
            <>
              {dite.langueCorps && !dite.langue && <p className="text-sm text-texte-2 italic">{t('annonces.suiteFrancais')}</p>}
              <CorpsAnnonce blocs={blocs} images={images} langue={dite.langueCorps} onAgrandir={setGrande} />
            </>
          )}
          {dite.noms && (
            <ul className="divide-y divide-bordure border-t border-bordure">
              {dite.noms.map((nom, i) => <li key={`${nom}-${i}`} className="py-3 font-medium break-words">{nom}</li>)}
            </ul>
          )}
          {id && entiere.chargement && !e && <Forme className="h-40 w-full rounded-2xl" />}
          {id && entiere.erreur && annonce.redigee.suite && <MessageErreur erreur={entiere.erreur} onReessayer={entiere.recharger} />}
          {suivantes.length > 0 && (
            <div className={`grid items-start gap-4 ${suivantes.length > 1 ? 'sm:grid-cols-2' : ''}`}>
              {suivantes.map(({ image, rang }) => <ImageAnnonce key={image.src} image={image} onAgrandir={() => setGrande(rang)} />)}
            </div>
          )}
          {couverture && acces && <div className="lg:hidden"><Acces {...acces} /></div>}
          <p className="flex flex-wrap items-center gap-x-3 gap-y-1 border-t border-bordure pt-4 text-sm text-texte-2">
            {t('annonces.source', { source: dite.source })}
            {dite.lien?.href && (
              <a href={dite.lien.href} target="_blank" rel="noopener noreferrer" className="inline-flex min-h-8 items-center gap-1.5 font-semibold text-action hover:text-texte">
                {dite.lien.libelle}
                <ExternalLink aria-hidden="true" className="size-3.5" strokeWidth={2} />
              </a>
            )}
          </p>
          <PartageAnnonce annonce={annonce} dite={dite} imageSeance={liste.donnees?.imageSeance ?? false} />
        </div>
      </article>

      {autres.length > 0 && (
        <section className="mt-12 border-t border-bordure pt-6">
          <h2 className="text-xl font-bold">{t('annonces.aussi')}</h2>
          <ul className="mt-1 divide-y divide-bordure">
            {autres.map((a) => <LigneAnnonce key={a.cle} annonce={a} />)}
          </ul>
        </section>
      )}
      <p className="mt-4 border-t border-bordure pt-4 text-xs leading-relaxed text-texte-2">{t('annonces.mention')}</p>
      {grande != null && images[grande] && <Visionneuse images={images} rang={grande} onChanger={setGrande} onFermer={() => setGrande(null)} />}
    </Page>
  )
}
