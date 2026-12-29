import { Pencil, Split, Trash2 } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { listerFractionnements, supprimerFractionnement } from '../../api/admin'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import Carte from '../ui/Carte'
import Etiquette from '../ui/Etiquette'
import FormulaireFractionnement from './FormulaireFractionnement'

/**
 * Les divisions d'actions, dans la rubrique « Actions ». Une division attend son bulletin (elle se corrige ou se
 * retire), puis prend effet et ne change plus.
 */
export default function Fractionnements({ onModifie, onSessionExpiree }) {
  const { t, date } = usePreferences()
  const [liste, setListe] = useState([])
  const [version, setVersion] = useState(0)
  const [panneau, setPanneau] = useState(null) // null · { division } (null : une nouvelle)
  const [aConfirmer, setAConfirmer] = useState(null)
  const [erreur, setErreur] = useState(null)
  const [occupe, setOccupe] = useState(false)
  const expiree = useRef(onSessionExpiree)
  useEffect(() => {
    expiree.current = onSessionExpiree
  })

  useEffect(() => {
    const controleur = new AbortController()
    listerFractionnements(controleur.signal)
      .then(setListe)
      .catch((e) => {
        if (e.name === 'AbortError') return
        if (e.statut === 401) expiree.current()
        setErreur(e.message)
      })
    return () => controleur.abort()
  }, [version])

  function fini(message) {
    setPanneau(null)
    setAConfirmer(null)
    setErreur(null)
    setVersion((v) => v + 1)
    onModifie(message)
  }

  async function retirer(id) {
    setOccupe(true)
    try {
      fini((await supprimerFractionnement(id)).message)
    } catch (e) {
      if (e.statut === 401) onSessionExpiree()
      setErreur(e.message)
    } finally {
      setOccupe(false)
    }
  }

  return (
    <Carte as="section" aria-labelledby="titre-divisions" className="mb-4 !p-4 sm:!p-5">
      <div className="flex flex-wrap items-start gap-3">
        <div className="min-w-0 flex-[1_1_14rem]">
          <h2 id="titre-divisions" className="text-base font-bold">{t('admin.divisions.titre')}</h2>
          <p className="mt-0.5 text-sm text-texte-2">{t('admin.divisions.aide')}</p>
        </div>
        <Bouton taille="petite" icone={Split} onClick={() => setPanneau({ division: null })} className="max-sm:w-full">
          {t('admin.division.titre')}
        </Bouton>
      </div>

      {erreur && <p role="alert" className="mt-3 rounded-xl border border-erreur/30 bg-erreur/8 px-3 py-2 text-sm">{erreur}</p>}

      {liste.length > 0 && (
        <ul className="mt-3 divide-y divide-bordure border-t border-bordure">
          {liste.map((d) => (
            <li key={d.id} className="flex flex-wrap items-center gap-x-3 gap-y-2 py-2.5 text-sm">
              <span className="chiffres min-w-0 flex-1">
                <span className="font-semibold">{d.nom} ÷ {d.facteur}</span>
                <span className="block text-texte-2">{date(d.dateEffet)}</span>
              </span>
              <Etiquette ton={d.appliqueLe ? 'action' : 'orange'} point>
                {d.appliqueLe ? t('admin.divisions.faite') : t('admin.divisions.attente')}
              </Etiquette>
              {!d.appliqueLe &&
                (aConfirmer === d.id ? (
                  <span className="flex gap-2">
                    <Bouton taille="petite" onClick={() => setAConfirmer(null)} disabled={occupe}>{t('admin.annuler')}</Bouton>
                    <Bouton taille="petite" variante="action" onClick={() => retirer(d.id)} disabled={occupe}>{t('admin.divisions.confirmer')}</Bouton>
                  </span>
                ) : (
                  <span className="flex gap-1">
                    <Bouton variante="fantome" taille="icone" icone={Pencil} onClick={() => setPanneau({ division: d })} aria-label={t('admin.divisions.modifier', { nom: d.nom })} />
                    <Bouton variante="fantome" taille="icone" icone={Trash2} onClick={() => setAConfirmer(d.id)} aria-label={t('admin.divisions.retirer', { nom: d.nom })} />
                  </span>
                ))}
            </li>
          ))}
        </ul>
      )}

      {panneau && (
        <FormulaireFractionnement
          key={panneau.division?.id ?? 'neuve'}
          division={panneau.division}
          onFermer={() => setPanneau(null)}
          onEnregistre={fini}
          onSessionExpiree={onSessionExpiree}
        />
      )}
    </Carte>
  )
}
