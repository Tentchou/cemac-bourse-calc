// Le compte rendu d'un passage de la récupération automatique, mis en forme pour l'encadré de la page Cours.
// Logique pure, testée dans bulletinAuto.test.js.

/** Statuts d'une séance, tels que l'API les rend. */
export const STATUTS_SEANCE = { importee: 'Importee', importeeAvecEcart: 'ImporteeAvecEcart', aVerifier: 'AVerifier', erreur: 'Erreur', lienFaux: 'LienFaux', syntheseAjoutee: 'SyntheseAjoutee' }

/** Statuts sans rien à faire : la séance est importée (même avec un écart signalé), ou sa synthèse (l'indice) a été ajoutée. */
export const estReussie = (statut) =>
  statut === STATUTS_SEANCE.importee || statut === STATUTS_SEANCE.importeeAvecEcart || statut === STATUTS_SEANCE.syntheseAjoutee

/** Jour (AAAA-MM-JJ) d'un instant, à l'heure de Douala : c'est l'heure du marché. */
export function jourDouala(instant) {
  return new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Douala', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(instant))
}

/** Heure (HH:MM) d'un instant, à l'heure de Douala. */
export function heureDouala(instant) {
  return new Intl.DateTimeFormat('fr-FR', { timeZone: 'Africa/Douala', hour: '2-digit', minute: '2-digit', hour12: false }).format(new Date(instant))
}

/**
 * Ce que l'encadré affiche : quand a eu lieu le passage (aujourd'hui ou un autre jour), la dernière séance en base,
 * les séances traitées (la plus récente en premier), et s'il y a quelque chose à vérifier.
 * @returns {null | { jour: string, aujourdhui: boolean, heure: string, derniereSeance: string|null, erreur: string|null,
 *   seances: {dateSeance: string, statut: string, detail: string}[], rienDeNouveau: boolean, aVerifier: number }}
 */
export function resumerPassage(rapport, maintenant = new Date()) {
  if (!rapport) return null
  const jour = jourDouala(rapport.le)
  const seances = [...(rapport.seances ?? [])].sort((a, b) => b.dateSeance.localeCompare(a.dateSeance))
  return {
    jour,
    aujourdhui: jour === jourDouala(maintenant),
    heure: heureDouala(rapport.le),
    derniereSeance: rapport.derniereSeanceEnBase ?? null,
    erreur: rapport.erreur ?? null,
    seances,
    rienDeNouveau: !rapport.erreur && seances.length === 0,
    aVerifier: seances.filter((s) => !estReussie(s.statut)).length,
  }
}
