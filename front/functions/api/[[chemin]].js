// Cloudflare Pages Function : toute requête /api/... est relayée vers l'API (voir relais/relais.js).
// Variables du projet Pages : API_ORIGINE (ex. https://….onrender.com), le secret RELAIS_SECRET et,
// pour le projet de l'administration seulement, RELAIS_ESPACE=admin (sans elle, /api/admin est refusé).
import { relayer } from '../../relais/relais.js'

export const onRequest = ({ request, env }) => relayer(request, env)
