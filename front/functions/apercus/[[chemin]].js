// Cloudflare Pages Function : l'image d'un lien partagé (voir relais/apercus.js).
import { servirImage } from '../../relais/apercus.js'

export const onRequest = ({ request, env }) => servirImage(request, env)
