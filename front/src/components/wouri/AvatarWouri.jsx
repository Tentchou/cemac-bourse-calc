/** L'image de Wouri : une vague, pour le fleuve de Douala. taille : classe Tailwind du rond (size-10…). */
export default function AvatarWouri({ taille = 'size-10', className = '' }) {
  return (
    <span aria-hidden="true" className={`grid shrink-0 place-items-center rounded-full bg-surface text-action ${taille} ${className}`}>
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" className="size-[60%]">
        <path d="M2 9c2.5-2.5 4.5-2.5 7 0s4.5 2.5 7 0 4.5-2.5 6-1" />
        <path d="M2 15c2.5-2.5 4.5-2.5 7 0s4.5 2.5 7 0 4.5-2.5 6-1" />
      </svg>
    </span>
  )
}
