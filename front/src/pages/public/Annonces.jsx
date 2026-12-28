import { Megaphone } from 'lucide-react'
import { useEffect, useState } from 'react'
import { categoriesPresentes } from '../../components/annonces/annonces'
import CarteAnnonce from '../../components/annonces/CarteAnnonce'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Bouton from '../../components/ui/Bouton'
import { EtatVide, MessageErreur } from '../../components/ui/Etats'
import Pilules from '../../components/ui/Pilules'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'
import { useRoute } from '../../routeur/Routeur'
import { annoncesService, useRequete } from '../../services'

const PAR_PAGE = 10

/**
 * « Annonces » : les nouvelles du marché financier de la CEMAC. Celles du marché, des paiements et des nouveaux
 * titres sont faites par le site ; les autres sont écrites dans l'administration. ?a={cle} ouvre l'annonce partagée.
 */
export default function Annonces() {
  const { t } = usePreferences()
  useReferencement({ titre: t('seo.annonces.titre'), description: t('seo.annonces.description') })
  const { parametres } = useRoute()
  const demandee = parametres.get('a')
  const { donnees, erreur, chargement, recharger } = useRequete((signal) => annoncesService.lister(signal), [])
  const [categorie, setCategorie] = useState(null)
  const [montrees, setMontrees] = useState(PAR_PAGE)

  const annonces = donnees?.annonces ?? []
  const filtrees = categorie ? annonces.filter((a) => a.categorie === categorie) : annonces
  const rang = filtrees.findIndex((a) => a.cle === demandee)
  const visibles = filtrees.slice(0, Math.max(montrees, rang + 1))

  useEffect(() => {
    if (donnees && demandee) document.getElementById(demandee)?.scrollIntoView({ block: 'start' })
  }, [donnees, demandee])

  return (
    <Page>
      <Section titre={t('annonces.titre')} icone={Megaphone} aide={t('annonces.aide')} niveau={1}>
        {erreur ? (
          <MessageErreur erreur={erreur} onReessayer={recharger} />
        ) : chargement && !donnees ? (
          <div className="grid gap-4 md:grid-cols-2">
            {[0, 1, 2, 3].map((i) => <Forme key={i} className="h-60 w-full rounded-2xl" />)}
          </div>
        ) : !annonces.length ? (
          <EtatVide icone={Megaphone} titre={t('annonces.vide')} texte={t('annonces.vide.aide')} />
        ) : (
          <div className="apparition flex flex-col gap-4">
            <Pilules
              libelle={t('annonces.filtre')}
              valeur={categorie}
              onChange={(c) => { setCategorie(c); setMontrees(PAR_PAGE) }}
              options={[{ valeur: null, libelle: t('annonces.toutes') }, ...categoriesPresentes(annonces).map((c) => ({ valeur: c, libelle: t(`annonces.categorie.${c}`) }))]}
            />
            <div className="grid items-start gap-4 md:grid-cols-2">
              {visibles.map((a) => <CarteAnnonce key={a.cle} annonce={a} imageSeance={donnees.imageSeance} choisie={a.cle === demandee} />)}
            </div>
            {filtrees.length > visibles.length && (
              <Bouton className="self-center" onClick={() => setMontrees(visibles.length + PAR_PAGE)}>{t('annonces.plus')}</Bouton>
            )}
            <p className="text-xs leading-relaxed text-texte-2">{t('annonces.mention')}</p>
          </div>
        )}
      </Section>
    </Page>
  )
}
