import { Info, Mail } from 'lucide-react'
import { Page, Section } from '../../components/mise-en-page/MiseEnPage'
import Bouton from '../../components/ui/Bouton'
import Carte from '../../components/ui/Carte'
import { EMAIL_CONTACT, lienEmail } from '../../contexte/contact'
import { usePreferences } from '../../contexte/Preferences'
import { useReferencement } from '../../referencement/useReferencement'

function Bloc({ titre, children }) {
  return (
    <Carte as="section" className="p-5">
      <h2 className="mb-2 font-titre text-lg font-bold">{titre}</h2>
      <div className="flex flex-col gap-2 leading-7">{children}</div>
    </Carte>
  )
}

function Liste({ cles, t, className = '' }) {
  return (
    <ul className={`flex list-disc flex-col gap-1.5 pl-5 ${className}`}>
      {cles.map((cle) => (
        <li key={cle}>{t(cle)}</li>
      ))}
    </ul>
  )
}

/**
 * « À propos » : pourquoi ce site, qui l'a fait, d'où viennent les chiffres, ce qu'il ne fait pas, les données du
 * visiteur, et comment écrire. Pas de formulaire : le bouton ouvre la messagerie du visiteur.
 */
export default function APropos() {
  const { t } = usePreferences()
  useReferencement({ titre: t('seo.apropos.titre'), description: t('seo.apropos.description') })
  return (
    <Page>
      <Section titre={t('apropos.titre')} icone={Info} aide={t('apropos.aide')} niveau={1}>
        <div className="grid items-start gap-5 lg:grid-cols-[1.5fr_1fr]">
          <div className="flex min-w-0 flex-col gap-3">
            <Bloc titre={t('apropos.pourquoi')}>
              <p>{t('apropos.pourquoi.1')}</p>
              <p>{t('apropos.pourquoi.2')}</p>
            </Bloc>
            <Bloc titre={t('apropos.qui')}>
              <p>
                <strong>{t('apropos.qui.nom')}</strong>
                {t('apropos.qui.texte')}
              </p>
            </Bloc>
            <Bloc titre={t('apropos.chiffres')}>
              <p>{t('apropos.chiffres.1')}</p>
              <p className="font-semibold">{t('apropos.chiffres.2')}</p>
            </Bloc>
            <Bloc titre={t('apropos.pas')}>
              <Liste t={t} cles={['apropos.pas.1', 'apropos.pas.2', 'apropos.pas.3']} />
            </Bloc>
            <Bloc titre={t('apropos.donnees')}>
              <Liste t={t} cles={['apropos.donnees.1', 'apropos.donnees.2', 'apropos.donnees.3']} />
            </Bloc>
          </div>

          <Carte as="section" accent className="p-5">
            <h2 className="font-titre text-lg font-bold">{t('apropos.contact')}</h2>
            <p className="mt-1 mb-4 text-sm leading-6 text-texte-2">{t('apropos.contact.aide')}</p>
            <Bouton variante="action" icone={Mail} href={lienEmail(t('site.nom'))} className="w-full">
              {t('apropos.contact.bouton')}
            </Bouton>
            <p className="mt-2 text-center text-sm break-words text-texte-2 select-all">{EMAIL_CONTACT}</p>
            <div className="mt-4 border-t border-bordure pt-4 text-sm leading-6">
              <h3 className="font-semibold">{t('apropos.erreur')}</h3>
              <p className="mt-1">{t('apropos.erreur.aide')}</p>
              <Liste t={t} cles={['apropos.erreur.1', 'apropos.erreur.2', 'apropos.erreur.3']} className="mt-1" />
            </div>
            <p className="mt-4 text-xs leading-5 text-texte-2">{t('apropos.garde')}</p>
          </Carte>
        </div>
      </Section>
    </Page>
  )
}
