import {
  ArrowRight,
  BookA,
  Calculator,
  ChartNoAxesCombined,
  Check,
  Coins,
  Footprints,
  GraduationCap,
  Landmark,
  LayoutList,
  Search,
  ShieldAlert,
  Signpost,
} from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import { relancerVisite } from '../../components/accueil/visite'
import { actionLaMoinsChere, filtrerLexique, fraisAchat, nominalCourant } from '../../components/debuter/guide'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Bouton from '../../components/ui/Bouton'
import Carte from '../../components/ui/Carte'
import LienInstitution from '../../components/ui/LienInstitution'
import { Forme } from '../../components/ui/Squelettes'
import { usePreferences } from '../../contexte/Preferences'
import { LEXIQUE } from '../../i18n/debuter'
import { useReferencement } from '../../referencement/useReferencement'
import { useRoute } from '../../routeur/Routeur'
import { calculsService, titresService, useRequete } from '../../services'

const EXEMPLE_ACHAT = 100_000

const SOMMAIRE = [
  { id: 'deux-facons', cle: 'debuter.nav1' },
  { id: 'combien', cle: 'debuter.nav2' },
  { id: 'acheter', cle: 'debuter.nav3' },
  { id: 'mots', cle: 'debuter.nav4' },
  { id: 'attention', cle: 'debuter.nav5' },
]

/** Une carte « action » ou « obligation » : titre, sous-titre, phrase et trois points. */
function CarteType({ icone: Icone, titre, sous, texte, points, exemple }) {
  return (
    <Carte className="flex flex-col gap-3">
      <div className="flex items-center gap-3">
        <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-2xl bg-action/10 text-action">
          <Icone className="size-5" strokeWidth={1.75} />
        </span>
        <div className="min-w-0">
          <h3 className="font-titre text-lg font-bold">{titre}</h3>
          <p className="text-sm text-texte-2">{sous}</p>
        </div>
      </div>
      <p className="leading-relaxed">{texte}</p>
      <ul className="flex flex-col gap-2 text-sm">
        {points.map((p) => (
          <li key={p} className="flex gap-2">
            <Check aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-action" strokeWidth={2.25} />
            {p}
          </li>
        ))}
      </ul>
      {exemple && <p className="chiffres rounded-xl bg-voile px-3 py-2 text-sm">{exemple}</p>}
    </Carte>
  )
}

/** Un chiffre réel du marché (ou son skeleton pendant le chargement). */
function Chiffre({ libelle, valeur, detail }) {
  return (
    <Carte className="p-4 sm:p-5">
      <p className="text-sm text-texte-2">{libelle}</p>
      {valeur == null ? <Forme className="mt-2 h-8 w-32" /> : <p className="chiffres mt-1.5 font-titre text-2xl font-bold">{valeur}</p>}
      {detail && <p className="chiffres mt-1 text-xs text-texte-2">{detail}</p>}
    </Carte>
  )
}

/**
 * « Je débute » : la bourse expliquée en 5 minutes. Deux façons de placer (action, obligation), avec combien
 * commencer (chiffres réels : l'action la moins chère, les frais du barème), acheter en 5 étapes, le lexique
 * (cherchable) et les arnaques. Un sommaire en pilules permet de sauter à une partie.
 */
export default function Debuter() {
  const { t, langue, montant, pourcent, date } = usePreferences()
  const { naviguer } = useRoute()
  useReferencement({ titre: t('seo.debuter.titre'), description: t('seo.debuter.description') })
  const { donnees: titres } = useRequete((signal) => titresService.lister(signal), [])
  const { donnees: frais } = useRequete((signal) => calculsService.fraisBourse(signal), [])
  const [recherche, setRecherche] = useState('')

  const moinsChere = useMemo(() => actionLaMoinsChere(titres), [titres])
  const nominal = useMemo(() => nominalCourant(titres), [titres])
  const exemple = useMemo(() => fraisAchat(frais, EXEMPLE_ACHAT), [frais])
  const mots = useMemo(() => filtrerLexique(LEXIQUE[langue], recherche), [langue, recherche])

  const allerA = (id) => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  // Arrivée avec une ancre (« /debuter#mots ») : on descend à cette partie.
  useEffect(() => {
    const id = window.location.hash.slice(1)
    if (SOMMAIRE.some((x) => x.id === id)) document.getElementById(id)?.scrollIntoView({ block: 'start' })
  }, [])
  const revoirVisite = () => {
    relancerVisite(window.localStorage)
    naviguer('/')
  }

  const etapes = [
    { cle: 'debuter.e1', icone: Landmark, lien: { institution: 'cosumaf', texte: t('debuter.e1.lien') } },
    { cle: 'debuter.e2', icone: Signpost },
    { cle: 'debuter.e3', icone: Calculator, lien: { vers: '/', texte: t('debuter.e3.lien') } },
    { cle: 'debuter.e4', icone: Footprints },
    { cle: 'debuter.e5', icone: Check },
  ]

  return (
    <Page>
      <Section titre={t('debuter.titre')} icone={GraduationCap} aide={t('debuter.aide')} niveau={1}>
        <nav aria-label={t('debuter.sommaire')} className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 [scrollbar-width:none] sm:mx-0 sm:flex-wrap sm:px-0">
          {SOMMAIRE.map(({ id, cle }, i) => (
            <a
              key={id}
              href={`#${id}`}
              onClick={(e) => {
                e.preventDefault()
                allerA(id)
              }}
              className="inline-flex h-10 shrink-0 items-center gap-2 rounded-full border border-bordure bg-surface px-4 text-sm font-medium transition-colors hover:border-action/60 hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none"
            >
              <span aria-hidden="true" className="chiffres grid size-5 place-items-center rounded-full bg-action/10 text-xs font-bold text-action">{i + 1}</span>
              {t(cle)}
            </a>
          ))}
        </nav>
      </Section>

      <Section id="deux-facons" titre={t('debuter.s1')} icone={Coins}>
        <div className="grid gap-4 md:grid-cols-2">
          <CarteType
            icone={ChartNoAxesCombined}
            titre={t('debuter.action')}
            sous={t('debuter.action.sous')}
            texte={t('debuter.action.texte')}
            points={[t('debuter.action.l1'), t('debuter.action.l2'), t('debuter.action.l3')]}
          />
          <CarteType
            icone={Landmark}
            titre={t('debuter.obligation')}
            sous={t('debuter.obligation.sous')}
            texte={t('debuter.obligation.texte')}
            points={[t('debuter.obligation.l1'), t('debuter.obligation.l2'), t('debuter.obligation.l3')]}
            exemple={t('debuter.obligation.exemple')}
          />
        </div>
      </Section>

      <Section id="combien" titre={t('debuter.s2')} icone={Coins}>
        <div className="grid gap-3 sm:grid-cols-3">
          <Chiffre
            libelle={t('debuter.combien.action')}
            valeur={moinsChere ? montant(moinsChere.dernierCours, 0) : titres ? '—' : null}
            detail={moinsChere && t('debuter.combien.action.detail', { nom: moinsChere.nom, date: date(moinsChere.dateDernierCours) })}
          />
          <Chiffre
            libelle={t('debuter.combien.obligation')}
            valeur={nominal ? montant(nominal, 0) : titres ? '—' : null}
            detail={t('debuter.combien.obligation.detail')}
          />
          <Chiffre
            libelle={t('debuter.combien.frais')}
            valeur={exemple ? t('debuter.combien.frais.valeur', { taux: pourcent(exemple.taux, 2) }) : null}
            detail={
              frais &&
              exemple &&
              t('debuter.combien.frais.detail', {
                sdb: pourcent(frais.commissionSdb, 2),
                bvmac: pourcent(frais.commissionBvmac, 2),
                exemple: montant(EXEMPLE_ACHAT, 0),
                frais: montant(exemple.total, 0),
              })
            }
          />
        </div>
        <Bouton vers="/" icone={Calculator} className="mt-4">
          {t('debuter.combien.calculer')}
        </Bouton>
      </Section>

      <Section id="acheter" titre={t('debuter.s3')} icone={Footprints}>
        <ol className="flex flex-col gap-3">
          {etapes.map(({ cle, icone: Icone, lien }, i) => (
            <li key={cle}>
              <Carte className="flex gap-4 p-4 sm:p-5">
                <span aria-hidden="true" className="chiffres grid size-10 shrink-0 place-items-center rounded-full bg-action font-bold text-sur-action">{i + 1}</span>
                <div className="min-w-0 flex-1">
                  <h3 className="flex items-center gap-2 font-titre text-base font-bold">
                    <Icone aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2} />
                    {t(cle)}
                  </h3>
                  <p className="mt-1 text-sm leading-relaxed text-texte-2">{t(`${cle}.texte`)}</p>
                  {lien?.institution && <LienInstitution code={lien.institution} className="mt-3">{lien.texte}</LienInstitution>}
                  {lien?.vers && (
                    <Bouton
                      taille="petite"
                      variante="fantome"
                      className="-ml-3 mt-1 text-action"
                      icone={ArrowRight}
                      vers={lien.vers}
                    >
                      {lien.texte}
                    </Bouton>
                  )}
                </div>
              </Carte>
            </li>
          ))}
        </ol>
      </Section>

      <Section id="mots" titre={t('debuter.s4')} icone={BookA}>
        <label className="mb-4 flex h-12 max-w-md items-center gap-2 rounded-full border border-bordure-champ bg-surface px-4 focus-within:border-action focus-within:ring-4 focus-within:ring-action/15">
          <Search aria-hidden="true" className="size-4 shrink-0 text-texte-2" strokeWidth={1.75} />
          <span className="sr-only">{t('debuter.lexique.chercher')}</span>
          <input
            type="search"
            value={recherche}
            onChange={(e) => setRecherche(e.target.value)}
            placeholder={t('debuter.lexique.chercher')}
            className="min-w-0 flex-1 bg-transparent text-base outline-none placeholder:text-texte-2/80"
          />
        </label>
        {mots.length ? (
          <dl className="grid gap-3 md:grid-cols-2">
            {mots.map(([mot, definition, exempleMot]) => (
              <Carte key={mot} className="p-4">
                <dt className="font-titre font-bold">{mot}</dt>
                <dd className="mt-1 text-sm leading-relaxed">{definition}</dd>
                {exempleMot && <dd className="chiffres mt-1 text-sm text-texte-2">{exempleMot}</dd>}
              </Carte>
            ))}
          </dl>
        ) : (
          <p role="status" className="text-sm text-texte-2">{t('debuter.lexique.vide')}</p>
        )}
      </Section>

      <Section id="attention" titre={t('debuter.s5')} icone={ShieldAlert}>
        <Carte className="border-erreur/40">
          <p className="font-bold">{t('debuter.arnaques.titre')}</p>
          <ul className="mt-3 flex flex-col gap-2 text-sm leading-relaxed">
            {['l1', 'l2', 'l3', 'l4'].map((l) => (
              <li key={l} className="flex gap-2">
                <ShieldAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-erreur" strokeWidth={2} />
                {t(`debuter.arnaques.${l}`)}
              </li>
            ))}
          </ul>
        </Carte>
        <div className="mt-6 flex flex-col gap-3 sm:flex-row">
          <Bouton vers="/" variante="action" icone={LayoutList}>
            {t('debuter.fin')}
          </Bouton>
          <Bouton icone={GraduationCap} onClick={revoirVisite}>
            {t('debuter.visite')}
          </Bouton>
        </div>
        <p className="mt-6 text-xs leading-relaxed text-texte-2">{t('debuter.source')}</p>
      </Section>
    </Page>
  )
}
