/**
 * Une image entière dans un cadre de taille fixe : jamais étirée ni coupée, quelle que soit sa forme. La place qui
 * reste montre la même image, floue. className donne la taille du cadre.
 */
export default function CadreImage({ src, alt = '', eager = false, className = '' }) {
  const chargement = eager ? 'eager' : 'lazy'
  return (
    <span className={`relative block overflow-hidden bg-voile ${className}`}>
      <img src={src} alt="" aria-hidden="true" loading={chargement} className="absolute inset-0 size-full scale-110 object-cover blur-xl brightness-75" />
      <img src={src} alt={alt} loading={chargement} className="absolute inset-0 size-full object-contain" />
    </span>
  )
}
