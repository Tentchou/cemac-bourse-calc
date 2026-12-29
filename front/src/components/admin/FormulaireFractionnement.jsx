import { CircleAlert } from 'lucide-react'
import { useState } from 'react'
import { apercuFractionnement, facteurSaisi, verifierFractionnement } from '../../admin/fractionnement'
import { enregistrerFractionnement } from '../../api/admin'
import { usePreferences } from '../../contexte/Preferences'
import { titresService, useRequete } from '../../services'
import Bouton from '../ui/Bouton'
import Champ from '../ui/Champ'
import ChampChoix from '../ui/ChampChoix'
import ChampDate from '../ui/date/ChampDate'
import Panneau from '../ui/Panneau'

const VIDE = { titreId: '', facteur: '', dateEffet: '', lienAvis: '' }

/**
 * Diviser une action, ou corriger une division en attente (division.id). division sans id : une saisie proposée, par
 * exemple par l'import du bulletin. Le tableau avant / après vient de la fiche publique du titre.
 */
export default function FormulaireFractionnement({ division, onFermer, onEnregistre, onSessionExpiree }) {
  const { t, prix, nombre } = usePreferences()
  const [saisie, setSaisie] = useState(() => ({
    ...VIDE,
    ...(division && { titreId: division.titreId, facteur: String(division.facteur), dateEffet: division.dateEffet, lienAvis: division.lienAvis ?? '' }),
  }))
  const [erreurs, setErreurs] = useState({})
  const [echec, setEchec] = useState(null)
  const [envoi, setEnvoi] = useState(false)

  const titres = useRequete((signal) => titresService.lister(signal), [])
  const fiche = useRequete((signal) => (saisie.titreId ? titresService.obtenir(saisie.titreId, signal) : null), [saisie.titreId])
  const facteur = facteurSaisi(saisie.facteur)
  const apercu = fiche.donnees?.id === saisie.titreId ? apercuFractionnement(fiche.donnees, facteur) : []
  const options = (titres.donnees ?? []).filter((x) => x.typeTitre === 'Action').map((x) => ({ valeur: x.id, libelle: `${x.nom} · ${x.isin}` }))

  const changer = (nom, valeur) => {
    setSaisie((s) => ({ ...s, [nom]: valeur }))
    setErreurs((e) => ({ ...e, [nom]: undefined }))
  }
  const erreur = (nom) => (erreurs[nom] ? t(erreurs[nom]) : null)

  async function valider(evenement) {
    evenement.preventDefault()
    const { commande, erreurs: trouvees } = verifierFractionnement(saisie)
    if (!commande) return setErreurs(trouvees)
    setEnvoi(true)
    setEchec(null)
    try {
      onEnregistre((await enregistrerFractionnement(division?.id, commande)).message)
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setEchec(e.message)
      setEnvoi(false)
    }
  }

  return (
    <Panneau
      ouvert
      occupe={envoi}
      onFermer={onFermer}
      titre={t('admin.division.titre')}
      aide={t('admin.division.aide')}
      pied={
        <>
          <Bouton taille="petite" onClick={onFermer} disabled={envoi}>{t('admin.annuler')}</Bouton>
          <Bouton taille="petite" variante="action" type="submit" form="form-division" chargement={envoi} disabled={envoi}>
            {t('admin.enregistrer')}
          </Bouton>
        </>
      }
    >
      <form id="form-division" noValidate onSubmit={valider} className="flex flex-col gap-4">
        {echec && (
          <p role="alert" className="flex items-start gap-2 rounded-2xl border border-erreur/30 bg-erreur/8 px-4 py-3 text-sm">
            <CircleAlert aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-erreur" strokeWidth={2} />
            {echec}
          </p>
        )}
        <ChampChoix
          libelle={t('admin.division.action')}
          vide={t('admin.division.choisir')}
          options={options}
          value={saisie.titreId}
          onChange={(e) => changer('titreId', e.target.value)}
          disabled={Boolean(division?.titreId)}
          erreur={erreur('titreId')}
        />
        <Champ
          libelle={t('admin.division.facteur')}
          inputMode="numeric"
          unite={t('admin.division.unite')}
          value={saisie.facteur}
          onChange={(e) => changer('facteur', e.target.value)}
          erreur={erreur('facteur')}
        />
        <ChampDate libelle={t('admin.division.date')} valeur={saisie.dateEffet} onChange={(iso) => changer('dateEffet', iso)} joursOuvres erreur={erreur('dateEffet')} />
        <Champ
          libelle={t('admin.division.lien')}
          type="url"
          inputMode="url"
          maxLength={500}
          placeholder="https://www.bvm-ac.org/…"
          value={saisie.lienAvis}
          onChange={(e) => changer('lienAvis', e.target.value)}
          erreur={erreur('lienAvis')}
        />

        {apercu.length > 0 && (
          <div className="apparition rounded-2xl border border-bordure p-4">
            <h3 className="font-semibold">{t('admin.division.verifier')}</h3>
            <table className="chiffres mt-2 w-full text-sm">
              <thead>
                <tr className="text-left text-xs text-texte-2">
                  <td />
                  <th scope="col" className="py-1 text-right font-medium">{t('admin.division.avant')}</th>
                  <th scope="col" className="py-1 text-right font-medium">{t('admin.division.apres')}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-bordure">
                {apercu.map((l) => {
                  const dire = (v) => (l.titres ? nombre(v, 0) : prix(v))
                  return (
                    <tr key={l.cle}>
                      <th scope="row" className="py-2 pr-2 text-left font-normal text-texte-2">{t(`admin.division.${l.cle}`, { exercice: l.exercice })}</th>
                      <td className="py-2 pl-2 text-right">{dire(l.avant)}</td>
                      <td className="py-2 pl-2 text-right font-semibold">{l.environ && '≈ '}{dire(l.apres)}</td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
            <p className="mt-2 text-sm text-texte-2">{t('admin.division.quand')}</p>
          </div>
        )}
      </form>
    </Panneau>
  )
}
