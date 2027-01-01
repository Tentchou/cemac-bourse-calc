import { ArrowRight } from 'lucide-react'
import { usePreferences } from '../../contexte/Preferences'
import { Lien } from '../../routeur/Routeur'
import Drapeau from '../carte/Drapeau'
import { PAYS_CEMAC } from '../carte/drapeaux'
import FeuxArtifice from './FeuxArtifice'

/** La première vue de l'affiche d'accueil pendant les vœux. */
export default function AfficheVoeux({ annee }) {
  const { t } = usePreferences()
  return (
    <div className="text-center">
      <FeuxArtifice />
      <p className="voeux-haut">
        {t('voeux.titre')} <span className="voeux-annee affiche-orange">{annee}</span>
      </p>
      <p className="mx-auto mt-3 max-w-80 text-[1.0625rem] leading-normal">{t('voeux.phrase')}</p>
      <p className="mt-5 flex justify-center gap-2">
        {PAYS_CEMAC.map((code) => (
          <Drapeau key={code} code={code} className="h-5" />
        ))}
      </p>
      <p className="mt-3">
        <Lien vers="/debuter" className="affiche-lien">
          <span>{t('voeux.lien')}</span>
          <ArrowRight aria-hidden="true" className="size-[1.125rem]" strokeWidth={2} />
        </Lien>
      </p>
    </div>
  )
}
