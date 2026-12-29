// Cloudflare Pages Function : la page d'une annonce, avec l'aperçu qui convient aux messageries (voir relais/apercus.js).
import { servirPage } from '../../relais/apercus.js'

export const onRequest = ({ request, env, next }) => servirPage(request, env, next)
