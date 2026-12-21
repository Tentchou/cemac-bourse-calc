import { Lien } from '../../routeur/Routeur'
import AvatarWouri from './AvatarWouri'
import { ROLES, liensSurs } from './conversation'

/** Une bulle du fil : la question à droite (bleue), la réponse de Wouri à gauche, avec ses liens vers les pages. */
export default function MessageWouri({ message, onLien }) {
  if (message.role === ROLES.visiteur) {
    return (
      <p className="max-w-[86%] self-end rounded-2xl rounded-br-sm bg-action px-3 py-2.5 text-[0.9375rem] leading-relaxed break-words whitespace-pre-line text-sur-action">
        {message.texte}
      </p>
    )
  }
  const liens = liensSurs(message.liens)
  return (
    <div className="flex items-end gap-2 self-start">
      <AvatarWouri taille="size-8" className="bordure-fine" />
      <div className="max-w-[86%] rounded-2xl rounded-bl-sm bg-surface px-3 py-2.5 text-[0.9375rem] leading-relaxed bordure-fine">
        <p className="break-words whitespace-pre-line">{message.texte}</p>
        {liens.length > 0 && (
          <div className="mt-2 flex flex-wrap gap-1.5">
            {liens.map((l) => (
              <Lien key={l.chemin} vers={l.chemin} onClick={onLien}
                className="rounded-full bg-fond px-2.5 py-1 text-xs font-semibold text-action bordure-fine hover:bg-voile focus-visible:ring-2 focus-visible:ring-action focus-visible:outline-none">
                {l.libelle}
              </Lien>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
