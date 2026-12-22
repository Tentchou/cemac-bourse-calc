// Logique du calendrier des paiements, sans React : la période, le prochain paiement, les mois, la quantité.
// Les dates sont des chaînes « AAAA-MM-JJ » : comparées telles quelles, sans fuseau horaire.

/** Les périodes proposées, en mois à partir du mois en cours (celui-ci compris). */
export const PERIODES = Object.freeze({ mois: 1, trimestre: 3, semestre: 6, annee: 12 })

/** Quantité de titres acceptée : de 1 à un million, comme le reste du site. */
export const QUANTITE_MAXIMUM = 1_000_000

const deux = (n) => String(n).padStart(2, '0')
const iso = (annee, mois, jour) => `${annee}-${deux(mois)}-${deux(jour)}`

/** Le dernier jour du mois situé `decalage` mois après celui de la date (0 : le mois même). */
function finDeMois(dateIso, decalage) {
  const [a, m] = dateIso.split('-').map(Number)
  const fin = new Date(Date.UTC(a, m - 1 + decalage + 1, 0))
  return iso(fin.getUTCFullYear(), fin.getUTCMonth() + 1, fin.getUTCDate())
}

/** La date du jour du visiteur, en « AAAA-MM-JJ ». */
export function aujourdhui(maintenant = new Date()) {
  return iso(maintenant.getFullYear(), maintenant.getMonth() + 1, maintenant.getDate())
}

/** Ce que la page demande à l'API : du 1er du mois en cours à la fin de la plus longue période (12 mois). */
export function periodeDemandee(jour) {
  return { du: `${jour.slice(0, 7)}-01`, au: finDeMois(jour, PERIODES.annee - 1) }
}

/** Les paiements de la période choisie (ceux du début du mois déjà passés restent, marqués « versé » à l'écran). */
export function paiementsDeLaPeriode(paiements, jour, periode) {
  const fin = finDeMois(jour, (PERIODES[periode] ?? PERIODES.semestre) - 1)
  return paiements.filter((p) => p.datePaiement <= fin)
}

/** Le prochain jour de paiement (aujourd'hui compris) et les paiements de ce jour ; null s'il n'y en a plus. */
export function prochainPaiement(paiements, jour) {
  const suivant = paiements.find((p) => p.datePaiement >= jour)
  if (!suivant) return null
  return { date: suivant.datePaiement, paiements: paiements.filter((p) => p.datePaiement === suivant.datePaiement) }
}

/** Nombre de jours entre deux dates « AAAA-MM-JJ ». */
export function joursEntre(du, au) {
  return Math.round((Date.parse(`${au}T00:00:00Z`) - Date.parse(`${du}T00:00:00Z`)) / 86_400_000)
}

/** Les paiements regroupés par mois, dans l'ordre : [{ mois: 'AAAA-MM', paiements }]. */
export function parMois(paiements) {
  const groupes = []
  for (const p of paiements) {
    const mois = p.datePaiement.slice(0, 7)
    const dernier = groupes.at(-1)
    if (dernier?.mois === mois) dernier.paiements.push(p)
    else groupes.push({ mois, paiements: [p] })
  }
  return groupes
}

/** La quantité saisie, ramenée à un entier de 1 à QUANTITE_MAXIMUM ; 1 si la saisie n'est pas un nombre. */
export function quantiteSaisie(texte) {
  const n = Number(String(texte ?? '').replace(/[\s\u00a0\u202f]/g, ''))
  if (!Number.isFinite(n) || n < 1) return 1
  return Math.min(Math.floor(n), QUANTITE_MAXIMUM)
}
