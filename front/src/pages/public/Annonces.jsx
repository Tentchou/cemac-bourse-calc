import { Megaphone } from 'lucide-react'
import { useEffect, useState } from 'react'
import { categoriesPresentes, cheminAnnonce, direAnnonce, parMois } from '../../components/annonces/annonces'
import CadreImage from '../../components/annonces/CadreImage'
import LigneAnnonce, { TypeAnnonce } from '../../components/annonces/LigneAnnonce'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Bouton from '../../components/ui/Bouton'
import { EtatVide, MessageErreur } from '../../components/ui/Etats'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { moisAnnee } from '../../i18n/format'
import { useReferencement } from '../../referencement/useReferencement'
import { Lien, useRoute } from '../../routeur/Routeur'
import { annoncesService, useRequete } from '../../services'

const PAR_PAGE = 12

/** L'annonce à la une : le titre, le résumé et un bouton ; l'image dans un cadre fixe, au-dessus sur téléphone. */
function ALaUne({ annonce }) {
  const preferences = usePreferences()
  const { t, date } = preferences
  const { titre, texte, image, langue } = direAnnonce(annonce, preferences)
  const vers = cheminAnnonce(annonce)
  return (
    <article className={`grid items-center gap-5 border-b border-bordure pb-8 ${image ? 'md:grid-cols-[minmax(0,1fr)_20rem] md:gap-10' : ''}`}>
      {image && (
        <Lien vers={vers} tabIndex={-1} aria-hidden="true" className="block md:order-2">
          <CadreImage src={image} eager className="h-60 rounded-2xl md:h-80" />
        </Lien>
      )}
      <div className="min-w-0">
        <p className="flex flex-wrap items-center gap-x-2.5 text-sm text-texte-2">
          <TypeAnnonce categorie={annonce.categorie} />
          <time dateTime={annonce.date}>{date(annonce.date)}</time>
        </p>
        <h2 lang={langue} className="mt-2 text-2xl leading-tight font-extrabold text-balance break-words sm:text-[2rem]">
          <Lien vers={vers} className="hover:text-action">{titre}</Lien>
        </h2>
        <p lang={langue} className="mt-3 max-w-[60ch] leading-relaxed break-words whitespace-pre-line text-texte-2">{texte}</p>
        <Bouton vers={vers} variante="action" taille="petite" className="mt-5 h-11">{t('annonces.lire')}</Bouton>
      </div>
    </article>
  )
}

function Onglets({ libelle, options, valeur, onChange }) {
  return (
    <div role="group" aria-label={libelle} className="flex gap-6 overflow-x-auto border-b border-bordure [scrollbar-width:none] [&::-webkit-scrollbar]:hidden">
      {options.map((o) => (
        <button
          key={o.valeur ?? 'toutes'}
          type="button"
          aria-pressed={o.valeur === valeur}
          onClick={() => onChange(o.valeur)}
          className={`-mb-px h-11 shrink-0 border-b-[3px] text-[0.9375rem] whitespace-nowrap transition-colors focus-visible:text-action focus-visible:outline-none ${
            o.valeur === valeur ? 'border-action font-semibold text-texte' : 'border-transparent text-texte-2 hover:text-texte'
          }`}
        >
          {o.libelle}
        </button>
      ))}
    </div>
  )
}

/**
 * « Annonces » : les nouvelles du marché financier de la CEMAC. Une seule est à la une ; les autres forment un fil par
 * mois. Celles du marché, des paiements et des nouveaux titres sont faites par le site ; les autres sont écrites dans
 * l'administration. Chacune a sa page (LireAnnonce).
 */
export default function Annonces() {
  const { t, langue } = usePreferences()
  useReferencement({ titre: t('seo.annonces.titre'), description: t('seo.annonces.description') })
  const { parametres, naviguer } = useRoute()
  const ancienne = parametres.get('a') // un lien partagé avant que chaque annonce ait sa page
  const { donnees, erreur, chargement, recharger } = useRequete((signal) => annoncesService.lister(signal), [])
  const [categorie, setCategorie] = useState(null)
  const [montrees, setMontrees] = useState(PAR_PAGE)

  useEffect(() => {
    if (ancienne) naviguer(cheminAnnonce({ cle: ancienne }), { remplacer: true })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [ancienne])

  const annonces = donnees?.annonces ?? []
  const filtrees = categorie ? annonces.filter((a) => a.categorie === categorie) : annonces
  const une = filtrees.find((a) => a.redigee?.aLaUne)
  const autres = filtrees.filter((a) => a !== une)
  const mois = parMois(autres)
  let reste = montrees

  return (
    <Page>
      <Section titre={t('annonces.titre')} aide={t('annonces.aide')} niveau={1}>
        {erreur ? (
          <MessageErreur erreur={erreur} onReessayer={recharger} />
        ) : chargement && !donnees ? (
          <div className="flex flex-col gap-4">
            <Forme className="h-11 w-full rounded-2xl" />
            <Forme className="h-72 w-full rounded-2xl" />
            {[0, 1, 2, 3].map((i) => <Forme key={i} className="h-20 w-full rounded-2xl" />)}
          </div>
        ) : !annonces.length ? (
          <EtatVide icone={Megaphone} titre={t('annonces.vide')} texte={t('annonces.vide.aide')} />
        ) : (
          <div className="apparition flex flex-col gap-7">
            <Onglets
              libelle={t('annonces.filtre')}
              valeur={categorie}
              onChange={(c) => { setCategorie(c); setMontrees(PAR_PAGE) }}
              options={[{ valeur: null, libelle: t('annonces.toutes') }, ...categoriesPresentes(annonces).map((c) => ({ valeur: c, libelle: t(`annonces.categorie.${c}`) }))]}
            />
            {une && <ALaUne annonce={une} />}
            {mois.map((m) => {
              const visibles = m.annonces.slice(0, Math.max(0, reste))
              reste -= m.annonces.length
              return visibles.length > 0 && (
                <section key={m.mois}>
                  <h2 className="text-sm font-semibold text-texte-2 first-letter:uppercase">{moisAnnee(langue, m.mois)}</h2>
                  <ul className="mt-1 divide-y divide-bordure">
                    {visibles.map((a) => <LigneAnnonce key={a.cle} annonce={a} />)}
                  </ul>
                </section>
              )
            })}
            {autres.length > montrees && (
              <Bouton className="self-center" onClick={() => setMontrees(montrees + PAR_PAGE)}>{t('annonces.plus')}</Bouton>
            )}
            <p className="border-t border-bordure pt-4 text-xs leading-relaxed text-texte-2">{t('annonces.mention')}</p>
          </div>
        )}
      </Section>
    </Page>
  )
}
