import { Activity, ChevronLeft, ChevronRight, LayoutList, Share2, TrendingDown, TrendingUp } from 'lucide-react'
import { useState } from 'react'
import { contenuImage, humeur, montantTotal, phraseDuJour, prix, titresEchanges } from '../../components/marche/resume'
import { dessinerImage, partagerImage } from '../../components/marche/imagePartage'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Bouton from '../../components/ui/Bouton'
import Carte from '../../components/ui/Carte'
import { EtatVide, MessageErreur } from '../../components/ui/Etats'
import { useInfoBulle } from '../../components/ui/InfoBulle'
import { Forme, SqueletteStatistiques } from '../../components/ui/Squelettes'
import Variation from '../../components/ui/Variation'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'
import { Lien, useRoute } from '../../routeur/Routeur'
import { marcheService, useRequete } from '../../services'

const DATE_ISO = /^\d{4}-\d{2}-\d{2}$/

const ICONES_HUMEUR = { baisse: TrendingDown, hausse: TrendingUp, calme: Activity, mixte: Activity }
const TONS_HUMEUR = { baisse: 'bg-erreur/10 text-erreur', hausse: 'bg-whatsapp/12 text-whatsapp', calme: 'bg-voile text-texte-2', mixte: 'bg-voile text-texte-2' }

/** Une tuile : un libellé (avec son « i » facultatif), un grand chiffre, une ligne discrète. */
function Tuile({ libelle, info, valeur, detail, ton = '', className = '' }) {
  return (
    <Carte className={`p-4 sm:p-5 ${className}`}>
      <p className="flex items-center gap-2 text-sm text-texte-2">
        {libelle}
        {info?.bouton}
      </p>
      <p className={`chiffres mt-1.5 font-titre text-2xl font-bold sm:text-[1.75rem] ${ton}`}>{valeur}</p>
      {detail && <p className="chiffres mt-1 text-xs text-texte-2">{detail}</p>}
      {info?.bulle}
    </Carte>
  )
}

/** Une ligne de liste qui mène à la fiche du titre. */
function LigneTitre({ id, nom, sous, droite }) {
  return (
    <li>
      <Lien
        vers={`/titres/${id}`}
        className="flex items-center gap-3 rounded-xl px-2 py-3 transition-colors duration-150 hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
      >
        <span className="min-w-0 flex-1">
          <span className="block truncate font-semibold">{nom}</span>
          {sous && <span className="chiffres block text-xs text-texte-2">{sous}</span>}
        </span>
        {droite}
        <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-texte-2" strokeWidth={1.75} />
      </Lien>
    </li>
  )
}

/**
 * « Le marché aujourd'hui » : le résumé d'une séance en mots simples. Une phrase d'abord, quatre chiffres, ce qui a
 * bougé, les plus échangés ; les titres stables sont repliés. Les flèches passent d'une séance à l'autre (?date=).
 * Le bouton « Partager » crée l'image carrée du jour.
 */
export default function Marche() {
  const preferences = usePreferences()
  const { t, montant, nombre, dateLongue } = preferences
  useReferencement({ titre: t('seo.marche.titre'), description: t('seo.marche.description') })
  const { parametres, naviguer } = useRoute()
  const demandee = parametres.get('date')
  const date = demandee && DATE_ISO.test(demandee) ? demandee : null
  const { donnees: r, erreur, chargement, recharger } = useRequete((signal) => marcheService.seance(date, signal), [date])
  const [stablesOuverts, setStablesOuverts] = useState(false)
  const [partage, setPartage] = useState(null)

  const infoMontant = useInfoBulle(t('marche.montant'), t('marche.montant.aide'))
  const infoIndice = useInfoBulle(t('marche.indice'), t('marche.indice.aide'))
  const infoBouge = useInfoBulle(t('marche.aBouge'), t('marche.aBouge.aide'))

  const allerA = (d) => naviguer(d ? `/marche?date=${d}` : '/marche', { remplacer: true })

  async function partager() {
    setPartage('encours')
    try {
      const image = await dessinerImage(contenuImage(r, preferences))
      const issue = await partagerImage(image, `marche-bvmac-${r.dateSeance}.png`, `${t('marche.partage.texte', { date: dateLongue(r.dateSeance) })}\n${window.location.origin}/marche?date=${r.dateSeance}`)
      setPartage(issue === 'telecharge' ? 'telecharge' : null)
    } catch {
      setPartage('erreur')
    }
  }

  if (erreur) {
    return (
      <Page>
        <Section titre={t('marche.titre')} icone={Activity} niveau={1}>
          {erreur.statut === 404 ? (
            <EtatVide
              icone={Activity}
              titre={date ? t('marche.introuvable') : t('marche.vide')}
              texte={date ? t('marche.introuvable.aide') : t('marche.vide.aide')}
              action={date && <Bouton taille="petite" onClick={() => allerA(null)}>{t('marche.allerDerniere')}</Bouton>}
            />
          ) : (
            <MessageErreur erreur={erreur} onReessayer={recharger} />
          )}
        </Section>
      </Page>
    )
  }

  const h = r ? humeur(r) : 'calme'
  const IconeHumeur = ICONES_HUMEUR[h]
  const total = r ? montantTotal(r) : null
  const nbStables = r?.stables.length ?? 0

  return (
    <Page>
      <Section titre={t('marche.titre')} icone={Activity} aide={t('marche.aide')} niveau={1}>
        {/* Navigation entre les séances */}
        <div className="mb-4 flex items-center gap-3">
          <Bouton taille="icone" icone={ChevronLeft} aria-label={t('marche.precedente')} disabled={!r?.precedente} onClick={() => allerA(r.precedente)} />
          <div className="min-w-0 flex-1 text-center">
            <p className="text-xs text-texte-2">{t('marche.seanceDu')}</p>
            {r ? (
              <p className="font-titre text-lg font-bold first-letter:uppercase">
                {dateLongue(r.dateSeance)}
                {r.derniere && <span className="ml-2 inline-block rounded-full bg-action px-2 py-0.5 align-middle text-[0.6875rem] font-bold text-sur-action">{t('marche.derniere')}</span>}
              </p>
            ) : (
              <Forme className="mx-auto mt-1 h-6 w-48" />
            )}
          </div>
          <Bouton taille="icone" icone={ChevronRight} aria-label={t('marche.suivante')} disabled={!r?.suivante} onClick={() => allerA(r.suivante)} />
        </div>

        {chargement && !r ? (
          <div className="flex flex-col gap-4">
            <Forme className="h-24 w-full rounded-2xl" />
            <SqueletteStatistiques nombre={4} />
          </div>
        ) : (
          r && (
            <div className="apparition flex flex-col gap-4">
              {/* La phrase du jour */}
              <Carte role="status" className="p-4 sm:p-5">
                <p className="flex items-center gap-2 text-sm font-bold">
                  <span aria-hidden="true" className={`inline-grid size-7 place-items-center rounded-full ${TONS_HUMEUR[h]}`}>
                    <IconeHumeur className="size-4" strokeWidth={2} />
                  </span>
                  {t(`marche.humeur.${h}`)}
                </p>
                <p className="chiffres mt-2 text-base leading-relaxed sm:text-lg">{phraseDuJour(r, preferences)}</p>
              </Carte>

              {/* Quatre chiffres */}
              <div className="grid grid-cols-2 items-start gap-3 xl:grid-cols-4">
                <Tuile libelle={t('marche.ontMonte')} valeur={`▲ ${r.hausses}`} ton="text-whatsapp" />
                <Tuile libelle={t('marche.ontBaisse')} valeur={`▼ ${r.baisses}`} ton="text-erreur" />
                <Tuile
                  className="col-span-2 sm:col-span-1"
                  libelle={t('marche.montant')}
                  info={infoMontant}
                  valeur={total == null ? montant(r.montantActions, 0) : montant(total, 0)}
                  detail={r.montantObligations == null ? null : t('marche.montant.detail', { actions: montant(r.montantActions, 0), obligations: montant(r.montantObligations, 0) })}
                />
                <Tuile
                  className="col-span-2 sm:col-span-1"
                  libelle={t('marche.indice')}
                  info={infoIndice}
                  valeur={
                    r.indice == null ? (
                      <span className="text-base font-medium text-texte-2">{t('marche.indice.absent')}</span>
                    ) : (
                      <span className="flex flex-wrap items-center gap-3">
                        {nombre(r.indice, 2)}
                        <Variation valeur={r.variationIndice} pastille />
                      </span>
                    )
                  }
                  detail={r.nombreTransactions == null ? null : t('marche.transactions', { n: nombre(r.nombreTransactions, 0) })}
                />
              </div>

              <div className="grid gap-4 lg:grid-cols-2">
                {/* Ce qui a bougé */}
                <Carte className="p-4 sm:p-5">
                  <h2 className="flex items-center gap-2 text-lg font-bold">
                    {t('marche.aBouge')}
                    {infoBouge.bouton}
                  </h2>
                  {infoBouge.bulle}
                  {r.divisions?.length > 0 && (
                    <ul className="mt-2 divide-y divide-bordure border-b border-bordure last:border-b-0">
                      {r.divisions.map((d) => (
                        <LigneTitre
                          key={d.titreId}
                          id={d.titreId}
                          nom={d.nom}
                          sous={t('marche.division.detail', { facteur: d.facteur })}
                          droite={<span className="chiffres shrink-0 rounded-full bg-voile px-2.5 py-1 text-xs font-bold">{t('marche.division', { facteur: d.facteur })}</span>}
                        />
                      ))}
                    </ul>
                  )}
                  {r.mouvements.length ? (
                    <ul className="mt-2 divide-y divide-bordure">
                      {r.mouvements.map((m) => (
                        <LigneTitre
                          key={m.titreId}
                          id={m.titreId}
                          nom={m.nom}
                          sous={`${prix(m.typeTitre, m.avant, preferences)} → ${prix(m.typeTitre, m.apres, preferences)}`}
                          droite={<Variation valeur={m.variation} pastille />}
                        />
                      ))}
                    </ul>
                  ) : (
                    !r.divisions?.length && <p className="mt-2 text-sm text-texte-2">{t('marche.aBouge.vide')}</p>
                  )}
                </Carte>

                {/* Les plus échangés */}
                <Carte className="p-4 sm:p-5">
                  <h2 className="text-lg font-bold">{t('marche.echanges')}</h2>
                  <p className="mt-1 text-sm text-texte-2">{t('marche.echanges.aide')}</p>
                  {r.echanges.length ? (
                    <ul className="mt-2 divide-y divide-bordure">
                      {r.echanges.map((e) => {
                        const volume = titresEchanges(t, e.volume, nombre)
                        return (
                          <LigneTitre
                            key={e.titreId}
                            id={e.titreId}
                            nom={e.nom}
                            sous={e.montant == null ? volume : `${volume} · ${montant(e.montant, 0)}`}
                          />
                        )
                      })}
                    </ul>
                  ) : (
                    <p className="mt-2 text-sm text-texte-2">{t('marche.echanges.vide')}</p>
                  )}
                </Carte>
              </div>

              {/* N'ont pas bougé : repliés */}
              {nbStables > 0 && (
                <Carte className="p-4 sm:p-5">
                  <h2 className="text-lg font-bold">{t('marche.stables')}</h2>
                  <p className="mt-1 text-sm text-texte-2">{t('marche.stables.aide', { n: nbStables })}</p>
                  <button
                    type="button"
                    aria-expanded={stablesOuverts}
                    aria-controls="titres-stables"
                    onClick={() => setStablesOuverts((o) => !o)}
                    className="mt-2 rounded-full text-sm font-semibold text-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
                  >
                    {stablesOuverts ? t('marche.stables.cacher') : t('marche.stables.voir')}
                  </button>
                  <ul id="titres-stables" hidden={!stablesOuverts} className="mt-2 flex flex-wrap gap-2">
                    {r.stables.map((s) => (
                      <li key={s.titreId}>
                        <Lien vers={`/titres/${s.titreId}`} className="inline-flex h-8 items-center rounded-full border border-bordure px-3 text-sm hover:bg-voile">
                          {s.nom}
                        </Lien>
                      </li>
                    ))}
                  </ul>
                </Carte>
              )}

              <div className="flex flex-col gap-3 sm:flex-row">
                <Bouton variante="action" icone={Share2} chargement={partage === 'encours'} onClick={partager} disabled={partage === 'encours'}>
                  {partage === 'encours' ? t('marche.partage.encours') : t('marche.partager')}
                </Bouton>
                <Bouton vers="/" icone={LayoutList}>
                  {t('marche.voirTitres')}
                </Bouton>
              </div>
              {partage === 'telecharge' && <p role="status" className="text-sm text-texte-2">{t('marche.partage.telecharge')}</p>}
              {partage === 'erreur' && <p role="alert" className="text-sm text-erreur">{t('marche.partage.erreur')}</p>}

              <p className="text-xs leading-relaxed text-texte-2">
                {t('marche.source', { numero: r.numeroBulletin ? t('marche.numero', { n: r.numeroBulletin }) : '' })}
              </p>
            </div>
          )
        )}
      </Section>
    </Page>
  )
}
