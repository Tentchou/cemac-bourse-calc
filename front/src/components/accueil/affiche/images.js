import fleuve from '../../../assets/affiche/fleuve.webp'
import foret from '../../../assets/affiche/foret.webp'
import ile from '../../../assets/affiche/ile.webp'
import mont from '../../../assets/affiche/mont.webp'
import palmeraie from '../../../assets/affiche/palmeraie.webp'

// Paysages dessinés pour le site, aux couleurs de la charte (voir maquettes/accueil-defilement.html).
const PAR_PAYS = { CM: mont, CG: fleuve, GQ: ile, GA: foret }
const PAR_TITRE = { CM0000010025: palmeraie } // SOCAPALM

/** Le paysage d'un titre : le sien, sinon celui de son pays, sinon le mont. */
export const imageAffiche = ({ isin, pays }) => PAR_TITRE[isin] ?? PAR_PAYS[pays] ?? mont
