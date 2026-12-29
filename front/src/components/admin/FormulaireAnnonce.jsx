import { CircleAlert, Eye, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { adresseImageAdmin, LIEN_MAX, saisieAnnonce, SOURCE_MAX, suivreImages, TEXTE_MAX, TITRE_MAX, verifierAnnonce } from '../../admin/annonces'
import { enregistrerAnnonce, supprimerAnnonce } from '../../api/admin'
import { usePreferences } from '../../contexte/Preferences'
import { CATEGORIES } from '../annonces/annonces'
import { decouperCorps } from '../annonces/corps'
import CorpsAnnonce, { ImageAnnonce } from '../annonces/CorpsAnnonce'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Champ from '../ui/Champ'
import ChampChoix from '../ui/ChampChoix'
import Panneau from '../ui/Panneau'
import ZoneTexte from '../ui/ZoneTexte'
import { titresService, useRequete } from '../../services'
import ImagesAnnonce from './ImagesAnnonce'
import SuiteAnnonce from './SuiteAnnonce'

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
  const [apercu, setApercu] = useState(false)
  const titres = useRequete((signal) => titresService.lister(signal), [])

  const changer = (champ, valeur) => {
    setSaisie((s) => ({ ...s, [champ]: valeur }))
    setErreurs((e) => ({ ...e, [champ]: undefined }))
  }
  function changerImages(images) {
    setSaisie((s) => ({
      ...s,
      images,
      corps: suivreImages(s.corps, s.images, images),
      corpsEn: suivreImages(s.corpsEn, s.images, images),
      // Une image de plus : le droit de l'utiliser est redemandé.
      droitImage: images.length > s.images.length ? false : s.droitImage,
    }))
    setErreurs((e) => ({ ...e, images: undefined }))
  }
  const erreurDe = (champ) => (erreurs[champ] ? t(erreurs[champ]) : undefined)
  const texte = (champ) => ({ value: saisie[champ], onChange: (e) => changer(champ, e.target.value), erreur: erreurDe(champ) })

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
    const verifie = verifierAnnonce(saisie, publier)
    if (verifie.erreurs) {
      setErreurs(verifie.erreurs)
      return
    }
    agir(publier ? 'publier' : 'brouillon', () => enregistrerAnnonce(annonce?.id, verifie.commande))
  }

  const images = saisie.images.map((i) => ({ src: adresseImageAdmin(i), legende: i.legende }))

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

        <ImagesAnnonce
          images={saisie.images}
          erreur={erreurs.images}
          onChange={changerImages}
          onErreur={(cle) => setErreurs((e) => ({ ...e, images: cle }))}
        />
        {saisie.images.some((i) => i.dataUrl) && (
          <Coche libelle={t('admin.annonces.droit')} checked={saisie.droitImage} onChange={(e) => changer('droitImage', e.target.checked)} erreur={erreurDe('droitImage')} />
        )}
        <SuiteAnnonce libelle={t('admin.annonces.f.corps')} valeur={saisie.corps} onChange={(v) => changer('corps', v)} nombreImages={saisie.images.length} />
        <Champ libelle={t('admin.annonces.f.source')} aide={t('admin.annonces.f.source.aide')} maxLength={SOURCE_MAX} {...texte('source')} />
        <Champ libelle={t('admin.annonces.f.lienSource')} type="url" inputMode="url" placeholder="https://" maxLength={LIEN_MAX} {...texte('lienSource')} />
        <ChampChoix
          libelle={t('admin.annonces.f.titreId')}
          aide={t('admin.annonces.f.titreId.aide')}
          vide={t('admin.annonces.f.titreId.aucun')}
          options={(titres.donnees ?? []).map((x) => ({ valeur: x.id, libelle: x.nom }))}
          value={saisie.titreId}
          onChange={(e) => changer('titreId', e.target.value)}
        />
        <Coche libelle={t('admin.annonces.aLaUne')} checked={saisie.aLaUne} onChange={(e) => changer('aLaUne', e.target.checked)} />

        <details className="rounded-2xl border border-bordure px-4 py-3" open={Boolean(annonce?.titreEn) || Boolean(erreurs.titreEn || erreurs.texteEn) || undefined}>
          <summary className="cursor-pointer text-sm font-medium">{t('admin.annonces.anglais')}</summary>
          <div className="mt-4 flex flex-col gap-4">
            <Champ libelle={t('admin.annonces.f.titreEn')} lang="en" maxLength={TITRE_MAX} {...texte('titreEn')} />
            <ZoneTexte libelle={t('admin.annonces.f.texteEn')} lang="en" rows={3} maxLength={TEXTE_MAX} {...texte('texteEn')} />
            <SuiteAnnonce libelle={t('admin.annonces.f.corpsEn')} langue="en" valeur={saisie.corpsEn} onChange={(v) => changer('corpsEn', v)} nombreImages={saisie.images.length} />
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
            <Bouton icone={Eye} onClick={() => setApercu(true)} className="max-sm:w-full">{t('admin.annonces.apercu')}</Bouton>
            {annonce && (
              <>
                <Bouton variante="fantome" disabled={Boolean(envoi)} onClick={onAnnuler}>{t('admin.annuler')}</Bouton>
                <Bouton variante="fantome" icone={Trash2} disabled={Boolean(envoi)} onClick={() => setConfirmation(true)} className="text-erreur hover:text-erreur">{t('admin.supprimer')}</Bouton>
              </>
            )}
          </div>
        )}
      </form>
      <Panneau ouvert={apercu} onFermer={() => setApercu(false)} titre={t('admin.annonces.apercu')} aide={t('admin.annonces.apercu.aide')} large>
        <article className="mx-auto flex max-w-[44rem] flex-col gap-5">
          <h3 className="text-2xl leading-tight font-extrabold break-words sm:text-3xl">{saisie.titre || t('admin.annonces.f.titre')}</h3>
          <p className="text-lg leading-relaxed break-words whitespace-pre-line">{saisie.texte}</p>
          <CorpsAnnonce blocs={decouperCorps(saisie.corps)} images={images} onAgrandir={() => {}} />
          {images.length > 0 && (
            <div className="grid grid-cols-2 items-start gap-3 border-t border-bordure pt-5 sm:grid-cols-3">
              {images.map((image) => <ImageAnnonce key={image.src} image={image} onAgrandir={() => {}} />)}
            </div>
          )}
        </article>
      </Panneau>
    </Carte>
  )
}
