/**
 * L'image de Wouri : une tête de robot qui cligne des yeux, avec une vague pour bouche (le fleuve de Douala).
 * taille : classe Tailwind du rond (size-10…). enLigne : ajoute le point vert « en ligne » (sur la bulle d'accueil).
 */
export default function AvatarWouri({ taille = 'size-10', enLigne = false, className = '' }) {
  return (
    <span aria-hidden="true" className={`relative grid shrink-0 place-items-center rounded-full bg-surface text-action ${taille} ${className}`}>
      <svg
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
        className="size-[66%]"
      >
        <path d="M12 2.8v2.7" />
        <circle cx="12" cy="2.5" r="1.1" fill="currentColor" />
        <rect x="3.5" y="5.5" width="17" height="14" rx="6" />
        <ellipse className="wouri-oeil" cx="9" cy="11" rx="1.5" ry="1.9" fill="currentColor" stroke="none" />
        <ellipse className="wouri-oeil" cx="15" cy="11" rx="1.5" ry="1.9" fill="currentColor" stroke="none" />
        <path d="M7.5 15.3c1.1-1 2.1-1 3 0s2 1 3 0 2-1 3 0" />
      </svg>
      {enLigne && <span className="wouri-en-ligne" />}
    </span>
  )
}
