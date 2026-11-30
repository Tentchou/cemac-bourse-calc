import { LoaderCircle } from 'lucide-react'
import { useSyncExternalStore } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { suiviLenteur } from '../../services'

/**
 * Petit message en bas de l'écran quand le chargement dure plus de 3 s : l'API se réveille
 * (l'hébergeur gratuit la met en veille après 15 minutes sans visite). Il disparaît tout seul
 * dès que les données arrivent. Annoncé poliment aux lecteurs d'écran (role="status").
 */
export default function AvisDemarrage() {
  const { t } = usePreferences()
  const lent = useSyncExternalStore(suiviLenteur.abonner, suiviLenteur.lire)

  return (
    <div role="status" aria-live="polite" className="pointer-events-none fixed inset-x-0 bottom-4 z-[55] flex justify-center px-4">
      {lent && (
        <div className="flex w-full max-w-md items-start gap-3 rounded-2xl bordure-fine bg-surface p-4 text-texte shadow-haute">
          <LoaderCircle aria-hidden="true" strokeWidth={2} className="mt-0.5 size-5 shrink-0 animate-spin text-action" />
          <p className="text-sm">
            <span className="block font-semibold">{t('chargement.demarrage')}</span>
            <span className="mt-0.5 block text-texte-2">{t('chargement.demarrage.detail')}</span>
          </p>
        </div>
      )}
    </div>
  )
}
