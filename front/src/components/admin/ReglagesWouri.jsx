import { CircleAlert, CircleCheck, Save } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { lireReglagesWouri, modifierReglagesWouri } from '../../api/admin'
import { heureDouala, jourDouala } from '../../admin/bulletinAuto'
import { CHAMPS_WOURI, depenseMaximale, saisieWouri, verifierWouri } from '../../admin/reglagesWouri'
import { usePreferences } from '../../contexte/Preferences'
import Bascule from '../ui/Bascule'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Champ from '../ui/Champ'
import { MessageErreur } from '../ui/Etats'
import { SqueletteFormulaire } from '../ui/Squelettes'

/**
 * Rubrique « Wouri » (comptes Admin seulement) : allumer ou mettre en pause l'assistante, et ses trois limites
 * par jour (par visiteur, par adresse internet, pour tout le site). La dépense maximale est recalculée pendant
 * la saisie. Tout s'enregistre ensemble ; l'API ne change que ce qui a bougé et le note au journal.
 */
export default function ReglagesWouri({ onSessionExpiree }) {
  const p = usePreferences()
  const { t } = p
  const [lu, setLu] = useState(undefined) // undefined : lecture · null : échec
  const [saisie, setSaisie] = useState(null)
  const [erreurs, setErreurs] = useState({})
  const [envoi, setEnvoi] = useState(false)
  const [erreurEnvoi, setErreurEnvoi] = useState(null)
  const [succes, setSucces] = useState(null)
  const [version, setVersion] = useState(0)
  const expiree = useRef(onSessionExpiree)
  useEffect(() => {
    expiree.current = onSessionExpiree
  })

  useEffect(() => {
    const controleur = new AbortController()
    lireReglagesWouri(controleur.signal)
      .then((r) => {
        setLu(r)
        setSaisie(saisieWouri(r))
        setErreurs({})
      })
      .catch((e) => {
        if (e.name === 'AbortError') return
        if (e.statut === 401) expiree.current()
        setLu(null)
      })
    return () => controleur.abort()
  }, [version])

  useEffect(() => {
    if (!succes) return undefined
    const minuteur = setTimeout(() => setSucces(null), 6000)
    return () => clearTimeout(minuteur)
  }, [succes])

  function changer(champ, valeur) {
    setSaisie((s) => ({ ...s, [champ]: valeur }))
    setErreurs((e) => ({ ...e, [champ]: undefined }))
  }

  async function enregistrer(evenement) {
    evenement.preventDefault()
    setErreurEnvoi(null)
    const verifie = verifierWouri(saisie)
    if (verifie.erreurs) {
      setErreurs(verifie.erreurs)
      return
    }
    setEnvoi(true)
    try {
      const reponse = await modifierReglagesWouri(verifie.commande)
      setSucces(reponse.message)
      setVersion((v) => v + 1)
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setErreurEnvoi(e.message)
    } finally {
      setEnvoi(false)
    }
  }

  const enTete = (
    <div className="mb-5">
      <h1 className="text-2xl font-bold sm:text-[1.75rem]">{t('admin.rubrique.wouri')}</h1>
      <p className="mt-1 text-sm text-texte-2">{t('admin.sous-titre.wouri')}</p>
    </div>
  )

  if (lu === null)
    return (
      <>
        {enTete}
        <MessageErreur erreur={{ cle: 'admin.wouri.lectureEchec' }} onReessayer={() => setVersion((v) => v + 1)} />
      </>
    )
  if (!saisie)
    return (
      <>
        {enTete}
        <SqueletteFormulaire champs={4} />
      </>
    )

  const erreurDe = ({ champ, min, max }) => {
    const e = erreurs[champ]
    if (!e) return undefined
    if (e === 'adresse') return t('admin.wouri.err.adresse')
    return e === 'vide' ? t('admin.wouri.err.vide') : t('admin.wouri.err.borne', { min: p.nombre(min, 0), max: p.nombre(max, 0) })
  }
  const depense = depenseMaximale(saisie)

  return (
    <form noValidate onSubmit={enregistrer}>
      {enTete}

      {succes && (
        <p role="status" className="apparition mb-4 flex items-center gap-2 rounded-2xl border border-action/30 bg-action/8 px-4 py-3 text-sm">
          <CircleCheck aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2} />
          {succes}
        </p>
      )}

      <div className="grid gap-4">
        <Carte as="section" aria-labelledby="wouri-etat" className="!p-4 sm:!p-6">
          <h2 id="wouri-etat" className="text-lg font-semibold">{t('admin.wouri.etat.titre')}</h2>
          <p className="mt-1 text-sm text-texte-2">{t('admin.wouri.etat.aide')}</p>
          <Bascule
            className="mt-4"
            libelle={t('admin.wouri.etat.titre')}
            valeur={saisie.actif ? 'oui' : 'non'}
            onChange={(v) => changer('actif', v === 'oui')}
            options={[
              { valeur: 'oui', libelle: t('admin.wouri.allumee') },
              { valeur: 'non', libelle: t('admin.wouri.pause') },
            ]}
          />
        </Carte>

        <Carte as="section" aria-labelledby="wouri-limites" className="!p-4 sm:!p-6">
          <h2 id="wouri-limites" className="text-lg font-semibold">{t('admin.wouri.limites.titre')}</h2>
          <p className="mt-1 text-sm text-texte-2">{t('admin.wouri.limites.aide')}</p>
          <div className="mt-4 grid gap-4 sm:grid-cols-3">
            {CHAMPS_WOURI.map((c) => (
              <Champ
                key={c.champ}
                libelle={t(`admin.wouri.f.${c.champ}`)}
                aide={t(`admin.wouri.f.${c.champ}.aide`)}
                erreur={erreurDe(c)}
                unite={t('admin.wouri.unite')}
                inputMode="numeric"
                autoComplete="off"
                value={saisie[c.champ]}
                onChange={(e) => changer(c.champ, e.target.value)}
              />
            ))}
          </div>
          <p className="mt-4 text-sm leading-6" aria-live="polite">
            {depense
              ? t('admin.wouri.depense', { jour: p.montant(depense.jour, 0), mois: p.montant(depense.mois, 0) })
              : t('admin.wouri.depense.vide')}
          </p>
          <p className="mt-3 text-xs text-texte-2">
            {lu.modifieLe
              ? t(lu.modifiePar ? 'admin.frais.modifie' : 'admin.frais.modifieSansNom', {
                  date: p.date(jourDouala(lu.modifieLe)),
                  heure: heureDouala(lu.modifieLe),
                  nom: lu.modifiePar,
                })
              : t('admin.wouri.jamaisModifie')}
          </p>
        </Carte>
      </div>

      {erreurEnvoi && (
        <p role="alert" className="mt-4 flex items-start gap-2 text-sm text-erreur">
          <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0" strokeWidth={2} />
          {erreurEnvoi}
        </p>
      )}

      <div className="mt-5 flex flex-wrap justify-end gap-2 max-sm:[&>*]:flex-1">
        <Bouton type="button" onClick={() => { setSaisie(saisieWouri(lu)); setErreurs({}); setErreurEnvoi(null) }} disabled={envoi}>
          {t('admin.frais.annuler')}
        </Bouton>
        <Bouton type="submit" variante="action" icone={Save} chargement={envoi}>
          {t('admin.wouri.enregistrer')}
        </Bouton>
      </div>
    </form>
  )
}
