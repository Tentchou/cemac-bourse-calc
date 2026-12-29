import { useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import { QUANTITE_MAXIMUM } from '../calendrier/calendrier'
import Bouton from '../ui/Bouton'
import Champ from '../ui/Champ'
import ChampChoix from '../ui/ChampChoix'
import { derniereDivision, estObligation, prixSaisi } from './portefeuille'

/** La quantité saisie si c'est un entier de 1 à QUANTITE_MAXIMUM ; sinon null (le message d'erreur s'affiche). */
function quantiteValide(texte) {
  const n = Number(String(texte ?? '').replace(/[\s\u00a0\u202f]/g, ''))
  return Number.isInteger(n) && n >= 1 && n <= QUANTITE_MAXIMUM ? n : null
}

/**
 * Ajouter un titre, ou modifier une ligne (initiale) : le titre, la quantité, et pour une action le prix payé
 * (facultatif). Un titre déjà dans le portefeuille n'est pas proposé à l'ajout : on le modifie.
 */
export default function FormulaireLigne({ titres, dejaPresents, initiale, onEnregistrer, onAnnuler }) {
  const { t, langue } = usePreferences()
  const [titreId, setTitreId] = useState(initiale?.titreId ?? '')
  const [quantite, setQuantite] = useState(initiale ? String(initiale.quantite) : '')
  const [prix, setPrix] = useState(initiale?.prix ? String(initiale.prix) : '')
  const [erreurs, setErreurs] = useState({})

  const titre = titres.find((x) => x.id === titreId)
  const options = titres
    .filter((x) => x.id === initiale?.titreId || !dejaPresents.has(x.id))
    .map((x) => ({ valeur: x.id, libelle: `${x.nom} · ${t(`type.${x.typeTitre}`)}` }))

  function valider(e) {
    e.preventDefault()
    const q = quantiteValide(quantite)
    const p = prix.trim() === '' ? null : prixSaisi(prix)
    const action = titre && !estObligation(titre)
    const nouvelles = {
      titre: titre ? null : t('pf.form.erreur.titre'),
      quantite: q ? null : t('pf.form.erreur.quantite'),
      prix: action && prix.trim() !== '' && p === null ? t('pf.form.erreur.prix') : null,
    }
    setErreurs(nouvelles)
    if (nouvelles.titre || nouvelles.quantite || nouvelles.prix) return
    const ligne = { titreId, quantite: q }
    if (action && p) ligne.prix = p
    // Un titre ajouté aujourd'hui compte déjà les nouvelles actions ; en modifiant une ligne, la question reste posée.
    const vue = initiale ? initiale.divisionVue : derniereDivision(titre)
    if (vue) ligne.divisionVue = vue
    onEnregistrer(ligne)
  }

  return (
    <form
      onSubmit={valider}
      noValidate
      aria-label={initiale ? t('pf.modifier', { nom: titre?.nom ?? '' }) : t('pf.ajouter')}
      className="apparition grid gap-4 rounded-2xl border-2 border-action bg-surface p-4 sm:grid-cols-2 sm:p-5"
    >
      <ChampChoix
        libelle={t('pf.form.titre')}
        vide={t('pf.form.choisir')}
        options={options}
        value={titreId}
        onChange={(e) => {
          setTitreId(e.target.value)
          setErreurs((x) => ({ ...x, titre: null }))
        }}
        disabled={Boolean(initiale)}
        erreur={erreurs.titre}
        autoFocus={!initiale}
        className="sm:col-span-2"
      />
      <Champ
        libelle={t('pf.form.quantite')}
        type="number"
        inputMode="numeric"
        min={1}
        max={QUANTITE_MAXIMUM}
        value={quantite}
        onChange={(e) => {
          setQuantite(e.target.value)
          setErreurs((x) => ({ ...x, quantite: null }))
        }}
        erreur={erreurs.quantite}
        autoFocus={Boolean(initiale)}
      />
      {titre && estObligation(titre) ? (
        <p className="self-center text-sm text-texte-2 sm:pt-7">{t('pf.form.obligation')}</p>
      ) : (
        <Champ
          libelle={t('pf.form.prix')}
          type="number"
          inputMode="decimal"
          min={0}
          unite={langue === 'fr' ? 'FCFA' : 'XAF'}
          value={prix}
          onChange={(e) => {
            setPrix(e.target.value)
            setErreurs((x) => ({ ...x, prix: null }))
          }}
          aide={t('pf.form.prix.aide')}
          erreur={erreurs.prix}
        />
      )}
      <div className="flex flex-col-reverse gap-2 sm:col-span-2 sm:flex-row sm:justify-end">
        <Bouton onClick={onAnnuler}>{t('pf.form.annuler')}</Bouton>
        <Bouton type="submit" variante="action">
          {initiale ? t('pf.form.enregistrer') : t('pf.form.ajouter')}
        </Bouton>
      </div>
    </form>
  )
}
