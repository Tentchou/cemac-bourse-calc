import { ArrowLeftRight, Download, GraduationCap, Hash, Percent, Play, Tag } from 'lucide-react'
import { useState } from 'react'
import { calculsService, useRequete } from '../../../services'
import { usePreferences } from '../../../contexte/Preferences'
import { Section } from '../../mise-en-page/MiseEnPage'
import Bascule from '../../ui/Bascule'
import Bouton from '../../ui/Bouton'
import Carte from '../../ui/Carte'
import Champ from '../../ui/Champ'
import { aujourdhui } from '../../ui/date/dates'
import ChampDate from '../../ui/date/ChampDate'
import { MessageErreur } from '../../ui/Etats'
import { SqueletteResultat } from '../../ui/Squelettes'
import { lignesBilan, lignesFlux, lignesOperation, saisieInitiale, tauxEnSaisie, verifierSaisie } from './simulation'

/** Une liste « libellé · montant » : la part COSUMAF en retrait, les totaux en gras. */
function Lignes({ lignes }) {
  return (
    <dl className="chiffres divide-y divide-bordure text-sm">
      {lignes.map((l) => (
        <div
          key={l.libelle}
          className={`flex items-baseline justify-between gap-3 py-2 ${l.type === 'dont' ? 'pl-4 text-xs text-texte-2' : ''} ${
            l.type === 'total' ? 'font-bold text-base' : l.type === 'sous-total' ? 'font-semibold' : ''
          }`}
        >
          <dt className="min-w-0">{l.libelle}</dt>
          <dd className="shrink-0 whitespace-nowrap">{l.valeur}</dd>
        </div>
      ))}
    </dl>
  )
}

function Bloc({ titre, sousTitre, children, className = '' }) {
  return (
    <Carte className={`apparition ${className}`}>
      <h3 className="text-base font-semibold">{titre}</h3>
      {sousTitre && <p className="mt-1 text-xs text-texte-2">{sousTitre}</p>}
      <div className="mt-3">{children}</div>
    </Carte>
  )
}

/**
 * Simulation pédagogique d'une obligation : un achat, les échéances perçues, puis une revente (ou la garde
 * jusqu'à l'échéance), avec chaque date (négociation, règlement) et chaque frais. L'API fait tout le calcul ;
 * le PDF est fait dans le navigateur. Ce n'est ni un conseil, ni une offre de vente : c'est dit partout.
 */
export default function SimulationObligation({ titre }) {
  const p = usePreferences()
  const { t, langue, pourcent, date } = p
  const bornes = { min: titre.obligation?.dateJouissance ?? null, max: titre.obligation?.dateEcheance ?? null }
  const [saisie, setSaisie] = useState(() => saisieInitiale(titre, langue))
  const [demande, setDemande] = useState(() => verifierSaisie(saisieInitiale(titre, langue)).demande)
  const [erreurs, setErreurs] = useState({})
  const [pdf, setPdf] = useState({ envoi: false, erreur: false })

  const frais = useRequete((signal) => calculsService.fraisBourse(signal), [])
  const simulation = useRequete((signal) => calculsService.simulation(titre.id, demande, signal), [titre.id, demande])

  // Un taux pas encore touché affiche celui proposé par l'API ; vide, il n'est pas envoyé (même taux appliqué).
  const defauts = frais.donnees
  const PROPOSES = { tauxSdb: 'commissionSdb', tauxTva: 'tvaSurSdb', tauxBr: 'commissionBrVente' }
  const valeurTaux = (cle) => saisie[cle] ?? (defauts ? tauxEnSaisie(defauts[PROPOSES[cle]], langue) : '')

  const maj = (cle) => (e) => setSaisie((s) => ({ ...s, [cle]: e.target.value }))

  function simuler(evenement) {
    evenement.preventDefault()
    const resultat = verifierSaisie(saisie)
    setErreurs(resultat.erreurs ?? {})
    if (resultat.demande) setDemande(resultat.demande)
  }

  async function telecharger() {
    setPdf({ envoi: true, erreur: false })
    try {
      const { telechargerPdfSimulation } = await import('./pdfSimulation')
      await telechargerPdfSimulation(simulation.donnees, titre.nom, p, aujourdhui())
      setPdf({ envoi: false, erreur: false })
    } catch {
      setPdf({ envoi: false, erreur: true })
    }
  }

  const sim = simulation.donnees
  const taux = sim?.taux ?? defauts
  const estompe = simulation.chargement && sim ? 'opacity-50' : ''
  const dates = (o) => t('sim.reglement', { nego: date(o.dateNegociation), regl: date(o.dateReglement) })

  return (
    <Section id="simulation" titre={t('sim.titre')} icone={ArrowLeftRight} aide={t('sim.aide')}>
      <div role="note" className="mb-4 flex items-start gap-3 rounded-2xl border border-bordure bg-voile px-4 py-3 text-sm">
        <GraduationCap aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-action" strokeWidth={1.75} />
        <p>
          <span className="font-semibold">{t('sim.edu.titre')}.</span> {t('sim.edu.texte')}
        </p>
      </div>

      <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[360px_minmax(0,1fr)]">
        <Carte as="form" noValidate onSubmit={simuler} className="apparition grid gap-4 lg:sticky lg:top-24">
          <h3 className="text-base font-semibold">{t('sim.achat')}</h3>
          <ChampDate
            libelle={t('sim.dateNego')}
            valeur={saisie.dateAchat}
            onChange={(iso) => setSaisie((s) => ({ ...s, dateAchat: iso }))}
            min={bornes.min}
            max={bornes.max}
            joursOuvres
            erreur={erreurs.dateAchat ? t('date.invalide') : null}
            required
          />
          <Champ
            libelle={t('calc.quantite')}
            icone={Hash}
            inputMode="numeric"
            value={saisie.quantite}
            onChange={maj('quantite')}
            unite={t('unite.titres')}
            erreur={erreurs.quantite ? '≥ 1' : null}
            required
          />
          <Champ
            libelle={t('sim.cours')}
            icone={Tag}
            inputMode="decimal"
            value={saisie.coursAchat}
            onChange={maj('coursAchat')}
            unite="%"
            erreur={erreurs.coursAchat ? '> 0' : null}
            required
          />

          <h3 className="mt-2 text-base font-semibold">{t('sim.ensuite')}</h3>
          <Bascule
            libelle={t('sim.choix')}
            valeur={saisie.garder ? 'garder' : 'revendre'}
            onChange={(v) => setSaisie((s) => ({ ...s, garder: v === 'garder' }))}
            options={[
              { valeur: 'revendre', libelle: t('sim.revendre') },
              { valeur: 'garder', libelle: t('sim.garder') },
            ]}
          />
          {!saisie.garder && (
            <>
              <ChampDate
                libelle={t('sim.dateVente')}
                valeur={saisie.dateVente}
                onChange={(iso) => setSaisie((s) => ({ ...s, dateVente: iso }))}
                min={saisie.dateAchat || bornes.min}
                max={bornes.max}
                joursOuvres
                erreur={erreurs.dateVente ? t('sim.dateVente.erreur') : null}
                required
              />
              <Champ
                libelle={t('sim.coursVente')}
                icone={Tag}
                inputMode="decimal"
                value={saisie.coursVente}
                onChange={maj('coursVente')}
                unite="%"
                erreur={erreurs.coursVente ? '> 0' : null}
                required
              />
            </>
          )}

          <h3 className="mt-2 text-base font-semibold">{t('sim.frais')}</h3>
          {taux && (
            <p className="text-sm text-texte-2">
              {t('sim.frais.resume', {
                sdb: pourcent(taux.commissionSdb),
                tva: pourcent(taux.tvaSurSdb),
                bvmac: pourcent(taux.commissionBvmac),
                cosumaf: pourcent(taux.partCosumaf, 0),
                br: pourcent(taux.commissionBrVente),
              })}
            </p>
          )}
          <details className="group rounded-2xl border border-bordure px-4 py-3" open={Boolean(erreurs.tauxSdb || erreurs.tauxTva || erreurs.tauxBr) || undefined}>
            <summary className="cursor-pointer text-sm font-semibold text-action">{t('sim.frais.modifier')}</summary>
            <div className="mt-3 grid gap-4">
              <Champ
                libelle={t('sim.tauxSdb')}
                icone={Percent}
                inputMode="decimal"
                value={valeurTaux('tauxSdb')}
                onChange={maj('tauxSdb')}
                unite="%"
                aide={defauts ? t('sim.tauxSdb.aide', { max: pourcent(defauts.commissionSdbMaximum) }) : null}
                erreur={erreurs.tauxSdb ? t('sim.taux.erreur') : null}
              />
              <Champ
                libelle={t('sim.tauxTva')}
                icone={Percent}
                inputMode="decimal"
                value={valeurTaux('tauxTva')}
                onChange={maj('tauxTva')}
                unite="%"
                aide={t('sim.tauxTva.aide')}
                erreur={erreurs.tauxTva ? t('sim.taux.erreur') : null}
              />
              <Champ
                libelle={t('sim.tauxBr')}
                icone={Percent}
                inputMode="decimal"
                value={valeurTaux('tauxBr')}
                onChange={maj('tauxBr')}
                unite="%"
                aide={t('sim.tauxBr.aide')}
                erreur={erreurs.tauxBr ? t('sim.taux.erreur') : null}
              />
              {defauts && (
                <p className="text-xs text-texte-2">
                  {t('sim.bvmacFixe', { taux: pourcent(defauts.commissionBvmac), cosumaf: pourcent(defauts.partCosumaf, 0) })}
                </p>
              )}
            </div>
          </details>

          <Bouton type="submit" variante="action" icone={Play} chargement={simulation.chargement} className="mt-2 w-full">
            {t('sim.lancer')}
          </Bouton>
        </Carte>

        <div className="min-w-0 space-y-4" aria-live="polite">
          {simulation.erreur && <MessageErreur erreur={simulation.erreur} onReessayer={simulation.recharger} />}

          {!simulation.erreur && !sim && (
            <>
              <SqueletteResultat principal />
              <SqueletteResultat />
            </>
          )}

          {!simulation.erreur && sim && (
            <div className={`space-y-4 transition-opacity duration-250 ${estompe}`}>
              <Bloc titre={t('sim.resAchat')} sousTitre={dates(sim.achat)}>
                <Lignes lignes={lignesOperation(sim.achat, 'achat', sim, p)} />
              </Bloc>
              <Bloc titre={t('sim.pendant')}>
                <Lignes lignes={lignesFlux(sim, p)} />
              </Bloc>
              {sim.vente ? (
                <Bloc titre={t('sim.resVente')} sousTitre={dates(sim.vente)}>
                  <Lignes lignes={lignesOperation(sim.vente, 'vente', sim, p)} />
                </Bloc>
              ) : (
                <Bloc titre={t('sim.resGarde')}>
                  <p className="text-sm text-texte-2">{t('sim.garde.info', { date: date(sim.dateFin) })}</p>
                </Bloc>
              )}

              <Carte accent className="apparition">
                <h3 className="text-base font-semibold">{t('sim.bilan')}</h3>
                <dl className="chiffres mt-3 grid grid-cols-2 gap-2.5">
                  {lignesBilan(sim, p).map((l) => (
                    <div key={l.cle} className="rounded-2xl bg-voile px-3.5 py-3">
                      <dt className="text-xs text-texte-2">{l.libelle}</dt>
                      <dd className={`mt-1 font-titre text-lg font-bold sm:text-xl ${l.positif === false ? 'text-erreur' : l.positif ? 'text-action' : ''}`}>
                        {l.valeur}
                      </dd>
                      {l.detail && <dd className="text-xs text-texte-2">{l.detail}</dd>}
                    </div>
                  ))}
                </dl>
                <p className="mt-3 text-xs text-texte-2">{t('sim.rendement.aide')}</p>
                <Bouton variante="action" icone={Download} onClick={telecharger} chargement={pdf.envoi} disabled={pdf.envoi} className="mt-4 w-full">
                  {t('sim.pdf')}
                </Bouton>
                {pdf.erreur && (
                  <p role="alert" className="mt-2 text-sm text-erreur">
                    {t('sim.pdf.erreur')}
                  </p>
                )}
              </Carte>
            </div>
          )}
        </div>
      </div>
    </Section>
  )
}
