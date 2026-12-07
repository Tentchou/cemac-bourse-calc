import { CircleAlert, CircleCheck, Save } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { lireFraisBourse, modifierFraisBourse } from '../../api/admin'
import { heureDouala, jourDouala } from '../../admin/bulletinAuto'
import { CHAMPS_FRAIS, depassePlafond, derniereModification, exempleFrais, MONTANT_EXEMPLE, saisieDepuis, verifierFrais } from '../../admin/fraisBourse'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Champ from '../ui/Champ'
import { MessageErreur } from '../ui/Etats'
import { SqueletteFormulaire } from '../ui/Squelettes'

/**
 * Rubrique « Frais de bourse » (comptes Admin seulement) : les six taux de la simulation achat / revente,
 * en deux cartes (société de bourse, marché), l'exemple sur 1 000 000 FCFA recalculé pendant la saisie,
 * et la dernière modification. Les six taux s'enregistrent ensemble ; l'API ne change que ceux qui ont bougé.
 */
export default function FraisBourse({ onSessionExpiree }) {
  const p = usePreferences()
  const { t, langue } = p
  const [liste, setListe] = useState(undefined) // undefined : lecture · null : échec
  const [saisie, setSaisie] = useState(null)
  const [erreurs, setErreurs] = useState({})
  const [envoi, setEnvoi] = useState(false)
  const [erreurEnvoi, setErreurEnvoi] = useState(null)
  const [succes, setSucces] = useState(null)
  const [version, setVersion] = useState(0)
  // Lu une fois à l'ouverture : le rappel du parent peut changer à chaque rendu.
  const expiree = useRef(onSessionExpiree)
  const langueLue = useRef(langue)
  useEffect(() => {
    expiree.current = onSessionExpiree
    langueLue.current = langue
  })

  useEffect(() => {
    const controleur = new AbortController()
    lireFraisBourse(controleur.signal)
      .then((l) => {
        setListe(l)
        setSaisie(saisieDepuis(l, langueLue.current))
        setErreurs({})
      })
      .catch((e) => {
        if (e.name === 'AbortError') return
        if (e.statut === 401) expiree.current()
        setListe(null)
      })
    return () => controleur.abort()
  }, [version])

  // Le message de réussite s'efface seul.
  useEffect(() => {
    if (!succes) return undefined
    const minuteur = setTimeout(() => setSucces(null), 6000)
    return () => clearTimeout(minuteur)
  }, [succes])

  function changer(champ, valeur) {
    setSaisie((s) => ({ ...s, [champ]: valeur }))
    setErreurs((e) => ({ ...e, [champ]: undefined }))
  }

  function annuler() {
    setSaisie(saisieDepuis(liste, langue))
    setErreurs({})
    setErreurEnvoi(null)
  }

  async function enregistrer(evenement) {
    evenement.preventDefault()
    setErreurEnvoi(null)
    const verifie = verifierFrais(saisie)
    if (verifie.erreurs) {
      setErreurs(verifie.erreurs)
      return
    }
    setEnvoi(true)
    try {
      const reponse = await modifierFraisBourse(verifie.commande)
      setSucces(reponse.message)
      setVersion((v) => v + 1) // relit les taux, la date et l'auteur
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setErreurEnvoi(e.message)
    } finally {
      setEnvoi(false)
    }
  }

  const enTete = (
    <div className="mb-5">
      <h1 className="text-2xl font-bold sm:text-[1.75rem]">{t('admin.rubrique.frais-bourse')}</h1>
      <p className="mt-1 text-sm text-texte-2">{t('admin.sous-titre.frais-bourse')}</p>
    </div>
  )

  if (liste === null)
    return (
      <>
        {enTete}
        <MessageErreur erreur={{ cle: 'admin.frais.lectureEchec' }} onReessayer={() => setVersion((v) => v + 1)} />
      </>
    )
  if (!saisie)
    return (
      <>
        {enTete}
        <SqueletteFormulaire champs={6} />
      </>
    )

  const ex = exempleFrais(saisie)
  const trop = depassePlafond(saisie)
  const manquants = liste.filter((l) => l.valeur === null || l.valeur === undefined).length
  const modif = derniereModification(liste)

  const erreurDe = ({ champ, max }) => {
    if (champ === 'commissionSdb' && (trop || erreurs[champ] === 'plafond')) return t('admin.frais.err.plafond')
    if (!erreurs[champ]) return undefined
    return erreurs[champ] === 'vide' ? t('admin.frais.err.vide') : t('admin.frais.err.borne', { max: p.nombre(max, 0) })
  }

  const carte = (cle) => (
    <Carte as="section" aria-labelledby={`frais-${cle}`} className="!p-4 sm:!p-6">
      <h2 id={`frais-${cle}`} className="text-lg font-semibold">
        {t(`admin.frais.${cle}.titre`)}
      </h2>
      <p className="mt-1 text-sm text-texte-2">{t(`admin.frais.${cle}.aide`)}</p>
      <div className="mt-4 grid gap-4 sm:grid-cols-3">
        {CHAMPS_FRAIS.filter((c) => c.carte === cle).map((c) => (
          <Champ
            key={c.champ}
            libelle={t(`admin.frais.f.${c.champ}`)}
            aide={t(`admin.frais.f.${c.champ}.aide`)}
            erreur={erreurDe(c)}
            unite="%"
            inputMode="decimal"
            autoComplete="off"
            value={saisie[c.champ]}
            onChange={(e) => changer(c.champ, e.target.value)}
          />
        ))}
      </div>
    </Carte>
  )

  const montant = (v) => p.montant(v, 0)

  return (
    <form noValidate onSubmit={enregistrer}>
      {enTete}

      {succes && (
        <p role="status" className="apparition mb-4 flex items-center gap-2 rounded-2xl border border-action/30 bg-action/8 px-4 py-3 text-sm">
          <CircleCheck aria-hidden="true" className="size-4 shrink-0 text-action" strokeWidth={2} />
          {succes}
        </p>
      )}
      {manquants > 0 && (
        <p className="mb-4 flex items-start gap-2 rounded-2xl border border-bordure bg-voile px-4 py-3 text-sm">
          <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-texte-2" strokeWidth={2} />
          {t('admin.frais.manquants', { n: manquants })}
        </p>
      )}

      <div className="grid gap-4">
        {carte('sdb')}
        {carte('marche')}

        <Carte as="section" aria-labelledby="frais-exemple" className="!p-4 sm:!p-6">
          <h2 id="frais-exemple" className="text-lg font-semibold">
            {t('admin.frais.ex.titre', { montant: montant(MONTANT_EXEMPLE) })}
          </h2>
          <p className="mt-3 text-sm leading-6" aria-live="polite">
            {t('admin.frais.ex.achat')} <strong className="chiffres">{t('admin.frais.ex.frais', { montant: montant(ex.achat) })}</strong>{' '}
            ({t('admin.frais.ex.detailAchat', { sdb: montant(ex.sdb), tva: montant(ex.tva), bvmac: montant(ex.bvmac), cosumaf: montant(ex.cosumaf) })})
            <br />
            {t('admin.frais.ex.vente')} <strong className="chiffres">{t('admin.frais.ex.frais', { montant: montant(ex.vente) })}</strong>{' '}
            ({t('admin.frais.ex.detailVente', { br: montant(ex.br) })})
          </p>
          <p className="mt-3 text-xs text-texte-2">
            {modif
              ? t(modif.par ? 'admin.frais.modifie' : 'admin.frais.modifieSansNom', {
                  date: p.date(jourDouala(modif.le)),
                  heure: heureDouala(modif.le),
                  nom: modif.par,
                })
              : t('admin.frais.jamaisModifie')}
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
        <Bouton type="button" onClick={annuler} disabled={envoi}>
          {t('admin.frais.annuler')}
        </Bouton>
        <Bouton type="submit" variante="action" icone={Save} chargement={envoi}>
          {t('admin.frais.enregistrer')}
        </Bouton>
      </div>
    </form>
  )
}
