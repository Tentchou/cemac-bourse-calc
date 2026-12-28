import { Banknote, ChartNoAxesCombined, LayoutList, Lightbulb, Map as IconeCarte, Search, X } from 'lucide-react'
import { useMemo, useState } from 'react'
import { titresService, useRequete } from '../../services'
import BandeauAccueil from '../../components/accueil/BandeauAccueil'
import EtapesIllustrees from '../../components/accueil/EtapesIllustrees'
import Portes from '../../components/accueil/Portes'
import VisiteGuidee from '../../components/accueil/VisiteGuidee'
import CarteInstallation from '../../components/installation/CarteInstallation'
import CarteCemac from '../../components/carte/CarteCemac'
import Drapeau from '../../components/carte/Drapeau'
import { PAYS_CEMAC } from '../../components/carte/drapeaux'
import { OBLIGATION } from '../../components/methodes/exemples'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import ListeTitres, { colonnesTitres } from '../../components/titres/ListeTitres'
import { filtrerTitres } from '../../components/titres/filtrerTitres'
import Pagination from '../../components/ui/pagination/Pagination'
import { lirePage, lireTaille, paginer } from '../../components/ui/pagination/paginer'
import Bascule from '../../components/ui/Bascule'
import Bouton from '../../components/ui/Bouton'
import { EtatVide, MessageErreur } from '../../components/ui/Etats'
import Pilules from '../../components/ui/Pilules'
import { SqueletteTableau } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'
import { Lien, useRoute } from '../../routeur/Routeur'

// Nombre de lignes choisi par le visiteur : simple confort, mémorisé si le stockage le permet.
const CLE_LIGNES = 'cbc-lignes-titres'
function tailleMemorisee() {
  try {
    return lireTaille(localStorage.getItem(CLE_LIGNES))
  } catch {
    return lireTaille(null)
  }
}

/**
 * L'accueil : bandeau (recherche, chiffres clés, aperçu d'un calcul), deux portes (« Je débute », « Le marché
 * aujourd'hui »), carte des 6 pays, liste filtrable, 3 étapes. À la première visite, une visite guidée en 3 bulles.
 * Un seul appel (la liste des titres) alimente les chiffres, la carte et le tableau ; chacun a
 * son skeleton à sa place pendant le chargement.
 */
export default function Accueil() {
  const preferences = usePreferences()
  const { t } = preferences
  useReferencement({ titre: t('seo.accueil.titre'), description: t('seo.accueil.description') })
  const { donnees: titres, erreur, chargement, recharger } = useRequete((signal) => titresService.lister(signal), [])
  const [texte, setTexte] = useState('')
  const [type, setType] = useState('tous')
  const [pays, setPays] = useState(null)
  const [taille, setTaille] = useState(tailleMemorisee)

  // La page est dans l'adresse (?page=2) : le retour depuis une fiche revient au même endroit.
  const { parametres, naviguer } = useRoute()
  const pageDemandee = lirePage(parametres.get('page'))
  const allerALaPage = (n) => naviguer(n > 1 ? `/?page=${n}` : '/', { remplacer: true })

  const liste = useMemo(() => titres ?? [], [titres])
  const comptes = useMemo(() => Object.fromEntries(PAYS_CEMAC.map((code) => [code, liste.filter((x) => x.pays === code).length])), [liste])
  const visibles = useMemo(() => filtrerTitres(liste, { texte, type, pays }), [liste, texte, type, pays])
  const pagination = useMemo(() => paginer(visibles, pageDemandee, taille), [visibles, pageDemandee, taille])
  const filtre = texte || type !== 'tous' || pays

  const allerALaListe = () => document.getElementById('liste')?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  // Tout changement de filtre ramène à la première page.
  const filtrer = (changer) => (valeur) => {
    changer(valeur)
    if (pageDemandee > 1) allerALaPage(1)
  }
  const effacer = () => {
    setTexte('')
    setType('tous')
    setPays(null)
    if (pageDemandee > 1) allerALaPage(1)
  }
  const changerPage = (n) => {
    allerALaPage(n)
    allerALaListe()
  }
  const changerTaille = (n) => {
    setTaille(n)
    try {
      localStorage.setItem(CLE_LIGNES, String(n))
    } catch {
      /* stockage indisponible : le choix vaut pour la visite */
    }
    if (pageDemandee > 1) allerALaPage(1)
  }

  const chiffres = [
    { cle: 'obligations', valeur: liste.filter((x) => x.typeTitre === 'Obligation').length },
    { cle: 'actions', valeur: liste.filter((x) => x.typeTitre === 'Action').length },
    { cle: 'pays', valeur: PAYS_CEMAC.length },
  ]
  const titreExemple = liste.find((x) => x.isin === OBLIGATION.isin)

  return (
    <Page>
      <BandeauAccueil
        texte={texte}
        onTexte={filtrer(setTexte)}
        onChercher={allerALaListe}
        chiffres={chiffres}
        chargement={chargement}
        lienExemple={
          titreExemple
            ? `/titres/${titreExemple.id}?date=${OBLIGATION.dateNegociation}&quantite=${OBLIGATION.quantite}&cours=${OBLIGATION.cours}`
            : null
        }
      />

      <div className="flex flex-col gap-3">
        <Portes />
        <CarteInstallation />
      </div>
      <VisiteGuidee pret={Boolean(titres)} />

      {/* Carte des 6 pays */}
      <Section id="carte" titre={t('carte.titre')} icone={IconeCarte} aide={t('carte.aide')}>
        <CarteCemac
          comptes={comptes}
          chargement={chargement}
          valeur={pays}
          onChange={(code) => {
            filtrer(setPays)(code)
            if (code) allerALaListe()
          }}
        />
      </Section>

      {/* Liste des titres */}
      <Section
        id="liste"
        titre={t('liste.titre')}
        icone={LayoutList}
        aide={chargement ? t('liste.chargement') : visibles.length === 1 ? t('liste.nombre.1') : t('liste.nombre', { n: visibles.length })}
        actions={
          <Bascule
            libelle={t('col.type')}
            valeur={type}
            onChange={filtrer(setType)}
            options={[
              { valeur: 'tous', libelle: t('filtre.tous') },
              { valeur: 'Obligation', libelle: t('filtre.obligations'), icone: Banknote },
              { valeur: 'Action', libelle: t('filtre.actions'), icone: ChartNoAxesCombined },
            ]}
          />
        }
      >
        <Pilules
          className="mb-4"
          libelle={t('filtre.pays')}
          valeur={pays}
          onChange={filtrer(setPays)}
          options={[null, ...PAYS_CEMAC].map((code) => ({
            valeur: code,
            libelle: code ? t(`pays.${code}`) : t('filtre.tous'),
            prefixe: code ? <Drapeau code={code} /> : null,
          }))}
        />
        {erreur ? (
          <MessageErreur erreur={erreur} onReessayer={recharger} />
        ) : chargement && !titres ? (
          <SqueletteTableau colonnes={colonnesTitres(preferences)} lignes={5} lienLigne />
        ) : visibles.length === 0 ? (
          <EtatVide
            icone={Search}
            titre={t('liste.vide')}
            texte={t('liste.vide.aide')}
            action={
              filtre && (
                <Bouton taille="petite" icone={X} onClick={effacer}>
                  {t('liste.effacer')}
                </Bouton>
              )
            }
          />
        ) : (
          <>
            <ListeTitres titres={pagination.lignes} className="apparition" />
            <Pagination etat={pagination} taille={taille} onPage={changerPage} onTaille={changerTaille} />
            <p className="mt-4 text-sm leading-6 text-texte-2">
              {t('liste.differe')}{' '}
              <Lien vers="/debuter#mots" className="font-semibold text-action underline-offset-4 hover:underline">
                {t('liste.differe.lien')}
              </Lien>
            </p>
          </>
        )}
      </Section>

      {/* En 3 étapes */}
      <Section id="etapes" titre={t('etapes.titre')} icone={Lightbulb}>
        <EtapesIllustrees />
      </Section>
    </Page>
  )
}
