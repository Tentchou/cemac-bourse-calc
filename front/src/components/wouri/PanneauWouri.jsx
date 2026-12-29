import { SendHorizontal, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { usePreferences } from '../../contexte/Preferences'
import Bouton from '../ui/Bouton'
import AvatarWouri from './AvatarWouri'
import MessageWouri from './MessageWouri'
import { QUESTION_MAXIMUM, pointsCompteur, questionValide } from './conversation'

/**
 * Wouri+ (plus de questions contre paiement Mobile Money) : l'offre est prête mais reste cachée tant que le
 * paiement n'existe pas. Passer à true seulement quand le paiement fonctionne.
 */
export const WOURI_PLUS_AFFICHE = false

/** Les questions prêtes, hors d'une fiche. */
const IDEES = ['wouri.idee.1', 'wouri.idee.2', 'wouri.idee.3', 'wouri.idee.4']

/**
 * Le panneau de Wouri : tout l'écran sur téléphone, 400 px en bas à droite sur ordinateur (la page reste
 * utilisable derrière). idees : les questions prêtes de la fiche ouverte ; elles restent proposées sous la conversation. Échap le ferme. Entrée envoie la question, Maj + Entrée passe à la ligne.
 */
export default function PanneauWouri({ etat, messages, attente, idees, onEnvoyer, onFermer, onLien }) {
  const { t } = usePreferences()
  const [texte, setTexte] = useState('')
  const champ = useRef(null)
  const fil = useRef(null)
  const restantes = etat?.questionsRestantes ?? 0
  const epuise = etat?.actif && restantes <= 0
  const bloque = !etat?.actif || epuise
  const questions = messages.length === 0 ? (idees ?? IDEES) : (idees ?? []).filter((cle) => !messages.some((m) => m.texte === t(cle)))

  useEffect(() => {
    champ.current?.focus({ preventScroll: true })
    const clavier = (e) => {
      if (e.key === 'Escape') onFermer()
    }
    window.addEventListener('keydown', clavier)
    return () => window.removeEventListener('keydown', clavier)
  }, [onFermer])

  // Le fil descend jusqu'au dernier message.
  useEffect(() => {
    fil.current?.scrollTo({ top: fil.current.scrollHeight, behavior: 'smooth' })
  }, [messages.length, attente, epuise])

  function envoyer(question) {
    const q = questionValide(question)
    if (!q || attente || bloque) return
    onEnvoyer(q)
    setTexte('')
  }

  return (
    <div role="dialog" aria-modal="false" aria-labelledby="wouri-titre"
      className="apparition fixed inset-0 z-50 flex flex-col bg-fond text-texte sm:inset-auto sm:right-4 sm:bottom-4 sm:h-[min(640px,calc(100dvh-2rem))] sm:w-[400px] sm:overflow-hidden sm:rounded-2xl sm:shadow-haute sm:bordure-fine">
      <header className="flex items-center gap-3 bg-action py-3 pr-2 pl-3.5 text-sur-action">
        <AvatarWouri />
        <div className="min-w-0 flex-1">
          <p id="wouri-titre" className="font-titre text-base font-bold">Wouri</p>
          <p className="truncate text-xs opacity-90">{t('wouri.sous')}</p>
        </div>
        <button type="button" onClick={onFermer} aria-label={t('wouri.fermer')}
          className="grid size-11 place-items-center rounded-full hover:bg-sur-action/15 focus-visible:ring-2 focus-visible:ring-sur-action focus-visible:outline-none">
          <X aria-hidden="true" className="size-5" />
        </button>
      </header>

      <p className="border-b border-bordure bg-voile px-3.5 py-2 text-[0.72rem] leading-snug text-texte-2">{t('wouri.avertir')}</p>

      <div ref={fil} aria-live="polite" className="flex flex-1 flex-col gap-2.5 overflow-y-auto p-3.5">
        {messages.length === 0 && (
          <div className="pt-2 text-center">
            <AvatarWouri taille="size-16" className="mx-auto bordure-fine" />
            <p className="mt-2.5 font-titre text-lg font-bold">{t('wouri.bonjour')}</p>
            <p className="mt-1 text-sm leading-relaxed text-texte-2">{t(idees ? 'wouri.bonjour.fiche' : 'wouri.bonjour.texte')}</p>
          </div>
        )}

        {messages.map((m) => <MessageWouri key={m.id} message={m} onLien={onLien} />)}

        {attente && (
          <div className="flex items-end gap-2 self-start">
            <AvatarWouri taille="size-8" className="bordure-fine" />
            <span role="status" aria-label={t('wouri.ecrit')} className="flex gap-1 rounded-2xl rounded-bl-sm bg-surface px-3.5 py-3.5 bordure-fine">
              {[0, 150, 300].map((d) => <i key={d} className="wouri-point size-1.5 rounded-full bg-texte-2" style={{ animationDelay: `${d}ms` }} />)}
            </span>
          </div>
        )}

        {!bloque && !attente && questions.length > 0 && (
          <div className="mt-1.5 flex flex-col gap-2">
            {questions.map((cle) => (
              <button key={cle} type="button" onClick={() => envoyer(t(cle))}
                className="min-h-11 rounded-xl bg-surface px-3 py-2.5 text-left text-sm font-semibold bordure-fine hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
                <span aria-hidden="true" className="mr-1.5 text-action">→</span>{t(cle)}
              </button>
            ))}
          </div>
        )}

        {!etat?.actif && etat && (
          <p className="rounded-2xl bg-surface p-3.5 text-center text-sm text-texte-2 bordure-fine">{t('wouri.pause')}</p>
        )}

        {epuise && (
          <div className="rounded-2xl bg-surface p-3.5 text-center bordure-fine">
            <p className="font-bold">{t('wouri.fin.titre')}</p>
            <p className="mt-1 text-sm leading-relaxed text-texte-2">{t('wouri.fin.texte', { n: etat.questionsParJour })}</p>
            {WOURI_PLUS_AFFICHE && (
              <div className="mt-3 rounded-xl bg-fond p-3 text-left bordure-fine">
                <p className="text-sm font-bold">{t('wouri.plus.titre')}</p>
                <p className="mt-0.5 text-xs leading-relaxed text-texte-2">{t('wouri.plus.texte')}</p>
                <Bouton variante="action" taille="petite" className="mt-2.5 w-full">{t('wouri.plus.bouton')}</Bouton>
              </div>
            )}
            <Bouton variante="secondaire" taille="petite" vers="/debuter" onClick={onLien} className="mt-3 w-full">{t('wouri.fin.lexique')}</Bouton>
          </div>
        )}
      </div>

      <form className="border-t border-bordure bg-surface px-3 pt-2.5 pb-3" onSubmit={(e) => { e.preventDefault(); envoyer(texte) }}>
        <div className="flex items-end gap-2">
          <label htmlFor="wouri-question" className="sr-only">{t('wouri.question')}</label>
          <textarea id="wouri-question" ref={champ} rows={1} value={texte} maxLength={QUESTION_MAXIMUM} disabled={bloque}
            placeholder={bloque ? t('wouri.demain') : t('wouri.placeholder')}
            onChange={(e) => setTexte(e.target.value)}
            onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); envoyer(texte) } }}
            className="max-h-28 min-h-11 flex-1 resize-none rounded-[1.375rem] border border-bordure-champ bg-fond px-3.5 py-2.5 text-[0.9375rem] text-texte placeholder:text-texte-2 focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none disabled:opacity-60" />
          <button type="submit" aria-label={t('wouri.envoyer')} disabled={bloque || attente || !questionValide(texte)}
            className="grid size-11 shrink-0 place-items-center rounded-full bg-action text-sur-action hover:brightness-110 focus-visible:ring-2 focus-visible:ring-action focus-visible:ring-offset-2 focus-visible:outline-none disabled:opacity-40">
            <SendHorizontal aria-hidden="true" className="size-5" />
          </button>
        </div>
        {etat?.actif && !epuise && (
          <div className="mt-1.5 flex items-center justify-between gap-2 text-xs text-texte-2">
            <span>{texte.length > QUESTION_MAXIMUM - 100 ? t('wouri.caracteres', { n: QUESTION_MAXIMUM - texte.length }) : t(restantes === 1 ? 'wouri.reste.1' : 'wouri.reste.n', { n: Math.max(0, restantes) })}</span>
            <span aria-hidden="true" className="flex gap-1">
              {pointsCompteur(restantes, etat.questionsParJour).map((plein, i) => (
                <i key={i} className={`size-2 rounded-full ${plein ? 'bg-action' : 'bg-bordure'}`} />
              ))}
            </span>
          </div>
        )}
      </form>
    </div>
  )
}
