import { ArrowRight } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { Grille } from '../mise-en-page/MiseEnPage'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'

/** Exemple affiché dans les petits écrans (marqué « Exemple ») : 100 titres à 1 000 FCFA, à la date du jour. */
const EXEMPLE = { quantite: 100, cours: 1000, date: new Date().toISOString().slice(0, 10) }

/** Le cadre d'un petit écran : un libellé en haut, et la pastille « Exemple » si besoin. */
function EcranMini({ libelle, exemple, children }) {
  return (
    <div className="w-full max-w-72 rounded-xl border border-bordure bg-surface p-3 text-[0.8125rem] shadow-douce">
      <div className="mb-2 flex items-center justify-between gap-2 text-[0.6875rem] font-semibold tracking-wide text-texte-2 uppercase">
        <span>{libelle}</span>
        {exemple && (
          <span className="rounded-full border border-bordure px-1.5 text-[0.625rem] font-bold tracking-normal normal-case">
            {exemple}
          </span>
        )}
      </div>
      {children}
    </div>
  )
}

/** Étape 1 : la liste des titres, la deuxième ligne est choisie. */
function EcranChoisir() {
  const { t } = usePreferences()
  const lignes = [
    { nom: 'SEMC', type: t('etapes.ecran.action') },
    { nom: 'SOCAPALM', type: t('etapes.ecran.action'), choisi: true },
    { nom: `${t('etapes.ecran.obligation')} …`, type: t('etapes.ecran.obligation') },
  ]
  return (
    <EcranMini libelle={t('etapes.ecran.titres')}>
      <ul className="space-y-0.5">
        {lignes.map(({ nom, type, choisi }) => (
          <li
            key={nom}
            className={`flex items-center justify-between rounded-lg px-2 py-1.5 ${choisi ? 'bg-action/10 ring-2 ring-action' : ''}`}
          >
            <b className="font-semibold">{nom}</b>
            <span className="rounded-full bg-voile px-2 text-[0.6875rem] text-texte-2">{type}</span>
          </li>
        ))}
      </ul>
    </EcranMini>
  )
}

/** Étape 2 : le formulaire de l'ordre (date, quantité, cours), la quantité est en cours de saisie. */
function EcranSaisir() {
  const p = usePreferences()
  const { t } = p
  const champs = [
    { libelle: t('etapes.ecran.date'), valeur: p.date(EXEMPLE.date) },
    { libelle: t('etapes.ecran.quantite'), valeur: p.nombre(EXEMPLE.quantite, 0), actif: true },
    { libelle: t('etapes.ecran.cours'), valeur: p.montant(EXEMPLE.cours, 0) },
  ]
  return (
    <EcranMini libelle={t('etapes.ecran.ordre')} exemple={t('etapes.ecran.exemple')}>
      {champs.map(({ libelle, valeur, actif }) => (
        <div
          key={libelle}
          className={`mb-1.5 flex justify-between rounded-lg border px-2 py-1.5 ${actif ? 'border-action ring-2 ring-action/30' : 'border-bordure'}`}
        >
          <span className="text-texte-2">{libelle}</span>
          <b className="chiffres">{valeur}</b>
        </div>
      ))}
      <div className="rounded-lg bg-action py-1.5 text-center font-bold text-sur-action">{t('etapes.ecran.calculer')}</div>
    </EcranMini>
  )
}

/** Étape 3 : le résultat, le montant total puis le détail de son calcul. */
function EcranLire() {
  const p = usePreferences()
  const { t } = p
  const brut = EXEMPLE.quantite * EXEMPLE.cours
  return (
    <EcranMini libelle={t('etapes.ecran.resultat')} exemple={t('etapes.ecran.exemple')}>
      <p className="chiffres mt-0.5 mb-2 font-titre text-lg font-extrabold">
        {t('etapes.ecran.total', { montant: p.montant(brut, 0) })}
      </p>
      <div className="chiffres flex justify-between border-t border-dashed border-bordure py-1 text-texte-2">
        <span>
          {p.nombre(EXEMPLE.quantite, 0)} × {p.nombre(EXEMPLE.cours, 0)}
        </span>
        <b className="text-texte">{p.nombre(brut, 0)}</b>
      </div>
      <div className="flex justify-between border-t border-dashed border-bordure py-1 text-texte-2">
        <span>{t('etapes.ecran.frais')}</span>
        <b className="text-texte">…</b>
      </div>
    </EcranMini>
  )
}

const ETAPES = [
  { Ecran: EcranChoisir, titre: 'etapes.1', texte: 'etapes.1.texte' },
  { Ecran: EcranSaisir, titre: 'etapes.2', texte: 'etapes.2.texte' },
  { Ecran: EcranLire, titre: 'etapes.3', texte: 'etapes.3.texte' },
]

/** Fait défiler jusqu'à la liste des titres, où commence tout calcul. */
function allerALaListe() {
  document.getElementById('liste')?.scrollIntoView({ behavior: 'smooth', block: 'start' })
}

/**
 * « En 3 étapes » : pour chaque étape, un petit écran lisible qui ressemble au vrai (avec de vrais libellés),
 * son numéro, un titre court et une phrase simple. Un bouton mène à la liste des titres.
 */
export default function EtapesIllustrees() {
  const { t } = usePreferences()
  return (
    <>
      <p className="-mt-2 mb-6 text-texte-2">{t('etapes.sous')}</p>
      <Grille colonnes={3} as="ol">
        {ETAPES.map(({ Ecran, titre, texte }, i) => (
          <Carte as="li" key={titre} sansMarge className="apparition flex flex-col overflow-hidden" style={{ '--rang': i }}>
            <div aria-hidden="true" className="flex min-h-48 items-center justify-center sm:h-60 border-b border-bordure bg-voile p-5">
              <Ecran />
            </div>
            <div className="flex gap-4 p-6">
              <span
                aria-hidden="true"
                className="chiffres grid size-8 shrink-0 place-items-center rounded-full bg-orange font-titre text-sm font-bold text-[#14213D]"
              >
                {i + 1}
              </span>
              <div className="min-w-0">
                <h3 className="font-semibold">
                  <span className="sr-only">{i + 1}. </span>
                  {t(titre)}
                </h3>
                <p className="mt-1 text-sm text-texte-2">{t(texte)}</p>
              </div>
            </div>
          </Carte>
        ))}
      </Grille>
      <Bouton variante="action" icone={ArrowRight} onClick={allerALaListe} className="mt-6 w-full flex-row-reverse sm:w-auto">
        {t('etapes.cta')}
      </Bouton>
    </>
  )
}
