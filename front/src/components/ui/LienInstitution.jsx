import { ArrowUpRight, Landmark } from 'lucide-react'
import beac from '../../assets/institutions/beac.webp'
import bvmac from '../../assets/institutions/bvmac.webp'
import cemac from '../../assets/institutions/cemac.webp'
import cosumaf from '../../assets/institutions/cosumaf.webp'
import { usePreferences } from '../../contexte/Preferences'

const NEUTRE = 'border-bordure bg-surface hover:border-bordure-champ hover:bg-voile'

/**
 * Les institutions du marché : site officiel, logo et teinte de la pilule.
 * Les logos appartiennent aux institutions et servent seulement à reconnaître le lien (mention « pied.logos »).
 * Pour retirer un logo : enlever la ligne « logo », une icône neutre le remplace.
 */
const INSTITUTIONS = {
  bvmac: { sigle: 'BVMAC', url: 'https://www.bvm-ac.org/', logo: bvmac, teinte: 'border-bvmac/45 bg-bvmac/10 hover:border-bvmac hover:bg-bvmac/20' },
  cosumaf: { sigle: 'COSUMAF', url: 'https://www.cosumaf.org/', logo: cosumaf, teinte: 'border-cosumaf/45 bg-cosumaf/10 hover:border-cosumaf hover:bg-cosumaf/20' },
  cemac: { sigle: 'CEMAC', url: 'https://www.cemac.int/', logo: cemac, teinte: NEUTRE },
  beac: { sigle: 'BEAC', url: 'https://www.beac.int/', logo: beac, teinte: NEUTRE },
  // La COBAC n'a pas de site à elle : sa page officielle est sur le site de la BEAC.
  cobac: { sigle: 'COBAC', url: 'https://www.beac.int/supervision-bancaire/la-commission-bancaire/', teinte: NEUTRE },
}

/** Logo sur un rond blanc, lisible en clair comme en sombre. Décoratif : le nom est écrit à côté. */
function LogoInstitution({ logo, className }) {
  return (
    <span aria-hidden="true" className={`grid shrink-0 place-items-center overflow-hidden rounded-full border border-bordure bg-white ${className}`}>
      {logo ? (
        <img src={logo} alt="" width="128" height="128" loading="lazy" decoding="async" className="size-full object-contain" />
      ) : (
        <Landmark className="size-3/5 text-[#4a5568]" strokeWidth={1.75} />
      )}
    </span>
  )
}

/**
 * Lien vers le site officiel d'une institution, avec son logo. S'ouvre dans un nouvel onglet ;
 * le nom complet est donné en info-bulle et aux lecteurs d'écran.
 * code : 'bvmac' | 'cosumaf' | 'cemac' | 'beac' | 'cobac'. role : affiche le rôle (« Bourse », « Régulateur »…).
 * forme : pilule (en ligne) ou ligne (pleine largeur, logo plus grand). children : texte à la place du sigle.
 */
export default function LienInstitution({ code, role = false, forme = 'pilule', className = '', children }) {
  const { t } = usePreferences()
  const { sigle, url, logo, teinte } = INSTITUTIONS[code]
  const nom = t(`institution.${code}`)
  const enLigne = forme === 'ligne'
  const allure = enLigne
    ? 'flex min-h-15 w-full gap-3 rounded-2xl px-3 py-2 text-sm'
    : `inline-flex min-h-10 max-w-full gap-2 rounded-3xl py-1 pr-3.5 pl-1.5 text-[0.8125rem] ${children ? 'text-left' : 'whitespace-nowrap'}`

  return (
    <a
      href={url}
      target="_blank"
      rel="noopener noreferrer"
      title={`${nom} — ${t('institution.site')}`}
      className={`group items-center border font-semibold transition-colors duration-150 ease-douce focus-visible:ring-2 focus-visible:ring-action focus-visible:ring-offset-2 focus-visible:ring-offset-fond focus-visible:outline-none ${children ? 'text-action' : 'text-texte'} ${allure} ${enLigne || children ? NEUTRE : teinte} ${className}`}
    >
      <LogoInstitution logo={logo} className={enLigne ? 'size-10.5' : 'size-7.5'} />
      <span className={`min-w-0 ${enLigne ? 'flex flex-1 flex-col leading-snug' : 'flex items-center gap-1.5'}`}>
        <span>{children ?? sigle}</span>
        {role && <span className={`font-medium text-texte-2 ${enLigne ? 'text-[0.8125rem]' : ''}`}>{t(`institution.${code}.role`)}</span>}
      </span>
      <span className="sr-only">
        {nom}, {t('institution.nouvelOnglet')}
      </span>
      <ArrowUpRight
        aria-hidden="true"
        className="size-3.5 shrink-0 text-texte-2 transition-transform duration-150 ease-douce group-hover:translate-x-0.5 group-hover:-translate-y-0.5 motion-reduce:transition-none"
        strokeWidth={2}
      />
    </a>
  )
}
