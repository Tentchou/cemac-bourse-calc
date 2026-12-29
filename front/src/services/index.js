// Point d'entrée de la couche « services » : les écrans n'importent que d'ici.
//
//   services/
//     http/client.js           client Axios unique (baseURL /api, délai 75 s, paramètres vides retirés)
//     http/intercepteurs.js    langue, suivi du chargement, 1 nouvel essai pour une lecture en panne passagère
//     http/ErreurApi.js        une seule forme d'erreur (type, statut, clé de texte ou message de l'API)
//     http/suiviChargement.js  nombre de requêtes en cours (barre de progression)
//     http/suiviLenteur.js     chargement qui dure : l'API se réveille (message « le service démarre »)
//     titresService.js         liste, fiche et historique des cours des titres
//     suiviPresence.js         compteur « en ligne » (signal toutes les 60 s, onglet visible) ; presenceService.js le branche
//     calculsService.js        coupon couru, rendements, échéancier, dividende
//     annoncesService.js       page « Annonces »
//     calendrierService.js     calendrier des paiements de toutes les obligations
//     marcheService.js         résumé d'une séance (« Le marché aujourd'hui »), titres de l'affiche de l'accueil
//     wouriService.js          Wouri, l'assistante : état du jour et questions
//     useRequete.js            état d'une requête dans un écran (chargement, erreur, recharger, annulation)

export { annoncesService } from './annoncesService'
export { calculsService } from './calculsService'
export { calendrierService } from './calendrierService'
export { ErreurApi, TYPES_ERREUR } from './http/ErreurApi'
export { definirLangue } from './http/intercepteurs'
export { marcheService } from './marcheService'
export { suiviChargement, suiviLenteur } from './http/suiviChargement'
export { suiviPresence } from './presenceService'
export { titresService } from './titresService'
export { useRequete } from './useRequete'
export { wouriService } from './wouriService'
