import { CircleAlert, ImagePlus, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { LIEN_MAX, reduireImage, saisieAnnonce, SOURCE_MAX, TEXTE_MAX, TITRE_MAX, verifierAnnonce } from '../../admin/annonces'
import { enregistrerAnnonce, supprimerAnnonce } from '../../api/admin'
import { usePreferences } from '../../contexte/Preferences'
import { CATEGORIES } from '../annonces/annonces'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Champ from '../ui/Champ'
import ChampChoix from '../ui/ChampChoix'
import ZoneTexte from '../ui/ZoneTexte'

function Coche({ libelle, erreur, ...entree }) {
  return (
    <div>
      <label className="flex min-h-8 cursor-pointer items-start gap-3 text-sm">
        <input type="checkbox" className="mt-0.5 size-5 shrink-0 accent-action" {...entree} />
        <span>{libelle}</span>
      </label>
      {erreur && <p role="alert" className="mt-1 text-xs text-erreur">{erreur}</p>}
    </div>
  )
}

/** Écrire une annonce, ou en modifier une (annonce). onFini(message) après un enregistrement ; onAnnuler rend l'écran d'ajout. */
export default function FormulaireAnnonce({ annonce, onFini, onAnnuler, onSessionExpiree }) {
  const { t } = usePreferences()
  const [saisie, setSaisie] = useState(() => saisieAnnonce(annonce))
  const [erreurs, setErreurs] = useState({})
  const [message, setMessage] = useState(null)
  const [envoi, setEnvoi] = useState(null) // 'publier', 'brouillon' ou 'supprimer'
  const [confirmation, setConfirmation] = useState(false)
  const [survol, setSurvol] = useState(false)
  const fichier = useRef(null)

  const changer = (champ, valeur) => {
    setSaisie((s) => ({ ...s, [champ]: valeur }))
    setErreurs((e) => ({ ...e, [champ]: undefined }))
  }
  const erreurDe = (champ) => (erreurs[champ] ? t(erreurs[champ]) : undefined)
  const texte = (champ) => ({ value: saisie[champ], onChange: (e) => changer(champ, e.target.value), erreur: erreurDe(champ) })

  async function choisirImage(choisi) {
    if (!choisi) return
    try {
      changer('image', { dataUrl: await reduireImage(choisi) })
      changer('droitImage', false)
    } catch {
      setErreurs((e) => ({ ...e, image: 'admin.annonces.err.image' }))
    }
  }

  async function agir(nom, action) {
    if (envoi) return
    setEnvoi(nom)
    setMessage(null)
    try {
      onFini((await action()).message)
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setMessage(e.message)
      setEnvoi(null)
      setConfirmation(false)
    }
  }

  function enregistrer(publier) {
    const verifie = verifierAnnonce(saisie, publier, annonce)
    if (verifie.erreurs) {
      setErreurs(verifie.erreurs)
      return
    }
    agir(publier ? 'publier' : 'brouillon', () => enregistrerAnnonce(annonce?.id, verifie.commande))
  }

  const apercu = saisie.image?.dataUrl ?? (saisie.image ? `/api/admin/annonces/images/${saisie.image.id}` : null)

  return (
    <Carte as="section" aria-labelledby="annonce-formulaire" className="!p-4 sm:!p-6">
      <h2 id="annonce-formulaire" className="text-lg font-semibold">{t(annonce ? 'admin.annonces.modifier.titre' : 'admin.annonces.nouvelle')}</h2>
      <form noValidate className="mt-4 flex flex-col gap-4" onSubmit={(e) => { e.preventDefault(); enregistrer(true) }}>
        <ChampChoix
          libelle={t('admin.annonces.f.categorie')}
          aide={t(`admin.annonces.categorie.${saisie.categorie}.aide`)}
          options={CATEGORIES.map((c) => ({ valeur: c, libelle: t(`annonces.categorie.${c}`) }))}
          value={saisie.categorie}
          onChange={(e) => changer('categorie', e.target.value)}
        />
        <Champ libelle={t('admin.annonces.f.titre')} maxLength={TITRE_MAX} {...texte('titre')} />
        <ZoneTexte libelle={t('admin.annonces.f.texte')} maxLength={TEXTE_MAX} {...texte('texte')} />
        <Champ libelle={t('admin.annonces.f.source')} aide={t('admin.annonces.f.source.aide')} maxLength={SOURCE_MAX} {...texte('source')} />
        <Champ libelle={t('admin.annonces.f.lienSource')} type="url" inputMode="url" placeholder="https://" maxLength={LIEN_MAX} {...texte('lienSource')} />

        <div>
          <p className="mb-2 text-sm font-medium">{t('admin.annonces.f.image')}</p>
          {apercu ? (
            <div className="relative overflow-hidden rounded-2xl border border-bordure">
              <img src={apercu} alt={t('admin.annonces.image.apercu')} className="aspect-video w-full bg-voile object-cover" />
              <Bouton taille="petite" icone={Trash2} className="absolute right-3 bottom-3" onClick={() => changer('image', null)}>
                {t('admin.annonces.image.retirer')}
              </Bouton>
            </div>
          ) : (
            <button
              type="button"
              onClick={() => fichier.current?.click()}
              onDragOver={(e) => { e.preventDefault(); setSurvol(true) }}
              onDragLeave={() => setSurvol(false)}
              onDrop={(e) => { e.preventDefault(); setSurvol(false); choisirImage(e.dataTransfer.files[0]) }}
              className={`flex w-full flex-col items-center gap-1 rounded-2xl border border-dashed px-4 py-6 text-center text-sm text-texte-2 transition-colors hover:border-action hover:text-texte focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none ${survol ? 'border-action bg-action/8' : 'border-bordure-champ'}`}
            >
              <ImagePlus aria-hidden="true" className="size-6" strokeWidth={1.75} />
              {t('admin.annonces.image.choisir')}
              <span className="text-xs">{t('admin.annonces.image.aide')}</span>
            </button>
          )}
          <input ref={fichier} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => { choisirImage(e.target.files[0]); e.target.value = '' }} />
          {erreurs.image && <p role="alert" className="mt-2 text-xs text-erreur">{t(erreurs.image)}</p>}
        </div>
        {saisie.image?.dataUrl && (
          <Coche libelle={t('admin.annonces.droit')} checked={saisie.droitImage} onChange={(e) => changer('droitImage', e.target.checked)} erreur={erreurDe('droitImage')} />
        )}
        <Coche libelle={t('admin.annonces.aLaUne')} checked={saisie.aLaUne} onChange={(e) => changer('aLaUne', e.target.checked)} />

        <details className="rounded-2xl border border-bordure px-4 py-3" open={Boolean(annonce?.titreEn) || Boolean(erreurs.titreEn || erreurs.texteEn) || undefined}>
          <summary className="cursor-pointer text-sm font-medium">{t('admin.annonces.anglais')}</summary>
          <div className="mt-4 flex flex-col gap-4">
            <Champ libelle={t('admin.annonces.f.titreEn')} lang="en" maxLength={TITRE_MAX} {...texte('titreEn')} />
            <ZoneTexte libelle={t('admin.annonces.f.texteEn')} lang="en" rows={3} maxLength={TEXTE_MAX} {...texte('texteEn')} />
          </div>
        </details>

        {message && (
          <p role="alert" className="flex items-start gap-2 text-sm text-erreur">
            <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" strokeWidth={2} />
            {message}
          </p>
        )}

        {confirmation ? (
          <div role="alert" className="apparition rounded-2xl border border-erreur/30 bg-erreur/8 p-4 text-sm">
            <p className="font-semibold">{t('admin.annonces.supprimer.question')}</p>
            <div className="mt-3 flex flex-wrap gap-2">
              <Bouton taille="petite" disabled={Boolean(envoi)} onClick={() => setConfirmation(false)}>{t('admin.annuler')}</Bouton>
              <Bouton taille="petite" icone={Trash2} chargement={envoi === 'supprimer'} className="border-erreur bg-erreur text-surface hover:brightness-110" onClick={() => agir('supprimer', () => supprimerAnnonce(annonce.id))}>
                {t('admin.supprimer.confirmer')}
              </Bouton>
            </div>
          </div>
        ) : (
          <div className="flex flex-wrap gap-2">
            <Bouton type="submit" variante="action" chargement={envoi === 'publier'} disabled={Boolean(envoi)} className="max-sm:flex-1">
              {t(annonce?.publiee ? 'admin.annonces.enregistrer' : 'admin.annonces.publier')}
            </Bouton>
            <Bouton chargement={envoi === 'brouillon'} disabled={Boolean(envoi)} onClick={() => enregistrer(false)} className="max-sm:flex-1">
              {t(annonce?.publiee ? 'admin.annonces.depublier' : 'admin.annonces.brouillon')}
            </Bouton>
            {annonce && (
              <>
                <Bouton variante="fantome" disabled={Boolean(envoi)} onClick={onAnnuler}>{t('admin.annuler')}</Bouton>
                <Bouton variante="fantome" icone={Trash2} disabled={Boolean(envoi)} onClick={() => setConfirmation(true)} className="text-erreur hover:text-erreur">{t('admin.supprimer')}</Bouton>
              </>
            )}
          </div>
        )}
      </form>
    </Carte>
  )
}
