import { Briefcase, Check, LockKeyhole, Plus } from 'lucide-react'
import { useMemo, useState } from 'react'
import { aujourdhui } from '../../components/calendrier/calendrier'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import FormulaireLigne from '../../components/portefeuille/FormulaireLigne'
import LignePortefeuille from '../../components/portefeuille/LignePortefeuille'
import PaiementsPortefeuille from '../../components/portefeuille/PaiementsPortefeuille'
import { calculerPortefeuille, estObligation, LIGNES_MAXIMUM, periodeSuivie } from '../../components/portefeuille/portefeuille'
import QuestionDivision from '../../components/portefeuille/QuestionDivision'
import ResumePortefeuille from '../../components/portefeuille/ResumePortefeuille'
import { usePortefeuille } from '../../components/portefeuille/usePortefeuille'
import Bouton from '../../components/ui/Bouton'
import Carte from '../../components/ui/Carte'
import { MessageErreur } from '../../components/ui/Etats'
import Pastille from '../../components/ui/Pastille'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'
import { calendrierService, titresService, useRequete } from '../../services'

/**
 * « Mon portefeuille », sans compte : le visiteur note ses titres, qui restent dans son navigateur.
 * La page lit la liste publique des titres (dernier cours) et, s'il a des obligations, le calendrier des
 * 12 prochains mois (coupons, remboursements, capital restant). Rien d'autre n'est envoyé ni demandé.
 */
export default function Portefeuille() {
  const { t } = usePreferences()
  useReferencement({ titre: t('seo.portefeuille.titre'), description: t('seo.portefeuille.description') })
  const [jour] = useState(aujourdhui)
  const { lignes, enregistrer, retirer } = usePortefeuille()
  const [formulaire, setFormulaire] = useState(null) // null, ou { initiale } (null : ajout)

  const titresLus = useRequete((signal) => titresService.lister(signal), [])
  const titres = useMemo(
    () => [...(titresLus.donnees ?? [])].sort((a, b) => a.nom.localeCompare(b.nom, 'fr')),
    [titresLus.donnees],
  )

  // Le calendrier n'est demandé que si le portefeuille contient au moins une obligation.
  const idsObligations = new Set(titres.filter(estObligation).map((x) => x.id))
  const aDesObligations = lignes.some((l) => idsObligations.has(l.titreId))
  const calendrierLu = useRequete((signal) => (aDesObligations ? calendrierService.paiements(periodeSuivie(jour), signal) : null), [jour, aDesObligations])

  const calcul = useMemo(
    () => calculerPortefeuille(lignes, titres, calendrierLu.donnees?.paiements ?? [], jour),
    [lignes, titres, calendrierLu.donnees, jour],
  )

  const erreur = titresLus.erreur ?? calendrierLu.erreur
  const recharger = titresLus.erreur ? titresLus.recharger : calendrierLu.recharger
  const enChargement = (titresLus.chargement && !titresLus.donnees) || (aDesObligations && calendrierLu.chargement && !calendrierLu.donnees)

  const ouvrirAjout = () => setFormulaire({ initiale: null })
  const fermer = () => setFormulaire(null)
  const valider = (ligne) => {
    enregistrer(ligne)
    fermer()
  }

  const formulaireOuvert = formulaire && titres.length > 0 && (
    <FormulaireLigne
      key={formulaire.initiale?.titreId ?? 'ajout'}
      titres={titres}
      dejaPresents={new Set(lignes.map((l) => l.titreId))}
      initiale={formulaire.initiale}
      onEnregistrer={valider}
      onAnnuler={fermer}
    />
  )

  return (
    <Page>
      <Section titre={t('pf.titre')} icone={Briefcase} aide={t('pf.aide')} niveau={1}>
        <p className="-mt-2 mb-6 inline-flex items-start gap-2 rounded-2xl bg-whatsapp/12 px-3.5 py-2 text-sm font-semibold text-whatsapp sm:items-center sm:rounded-full">
          <LockKeyhole aria-hidden="true" className="mt-0.5 size-4 shrink-0 sm:mt-0" strokeWidth={2.25} />
          {t('pf.prive')}
        </p>

        {erreur ? (
          <MessageErreur erreur={erreur} onReessayer={recharger} />
        ) : lignes.length === 0 && !formulaire ? (
          <Carte className="apparition flex flex-col items-center gap-4 border-dashed py-10 text-center">
            <Pastille icone={Briefcase} ton="action" taille="grande" />
            <div className="max-w-md">
              <h2 className="font-titre text-xl font-bold">{t('pf.vide.titre')}</h2>
              <p className="mt-1 text-sm text-texte-2">{t('pf.vide.texte')}</p>
            </div>
            <ul className="flex flex-col gap-2 text-left text-sm">
              {['pf.vide.1', 'pf.vide.2', 'pf.vide.3'].map((cle) => (
                <li key={cle} className="flex items-start gap-2">
                  <Check aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-whatsapp" strokeWidth={2.5} />
                  {t(cle)}
                </li>
              ))}
            </ul>
            <Bouton variante="action" icone={Plus} onClick={ouvrirAjout} disabled={titres.length === 0}>
              {t('pf.ajouter')}
            </Bouton>
          </Carte>
        ) : enChargement ? (
          <div className="flex flex-col gap-4">
            <Forme className="h-36 w-full rounded-2xl" />
            {[0, 1, 2].map((i) => (
              <Forme key={i} className="h-24 w-full rounded-2xl" />
            ))}
          </div>
        ) : (
          <div className="apparition flex flex-col gap-6">
            {calcul.details.filter((d) => d.division).map((d) => (
              <QuestionDivision key={d.ligne.titreId} detail={d} onReponse={enregistrer} />
            ))}

            {lignes.length > 0 && !calcul.aRepondre && <ResumePortefeuille calcul={calcul} nombreLignes={lignes.length} />}

            <div className="grid items-start gap-6 lg:grid-cols-[1.45fr_1fr]">
              <section aria-labelledby="pf-titres" className="min-w-0">
                <header className="mb-3 flex min-h-10 items-center justify-between gap-2">
                  <h2 id="pf-titres" className="font-titre text-lg font-bold">{t('pf.mes-titres')}</h2>
                  {!formulaire && lignes.length < LIGNES_MAXIMUM && (
                    <Bouton variante="action" taille="petite" icone={Plus} onClick={ouvrirAjout}>
                      {t('pf.ajouter')}
                    </Bouton>
                  )}
                </header>
                {formulaire && !formulaire.initiale && <div className="mb-3">{formulaireOuvert}</div>}
                <ul className="flex flex-col gap-2">
                  {calcul.details.map((d) =>
                    formulaire?.initiale?.titreId === d.ligne.titreId ? (
                      <li key={d.ligne.titreId}>{formulaireOuvert}</li>
                    ) : (
                      <LignePortefeuille
                        key={d.ligne.titreId}
                        detail={d}
                        onModifier={(ligne) => setFormulaire({ initiale: ligne })}
                        onRetirer={retirer}
                      />
                    ),
                  )}
                </ul>
              </section>

              {lignes.length > 0 && <PaiementsPortefeuille paiements={calcul.paiements} />}
            </div>
          </div>
        )}

        <p className="mt-6 rounded-2xl bg-voile px-4 py-3 text-sm text-texte-2">{t('pf.explication')}</p>
      </Section>
    </Page>
  )
}
