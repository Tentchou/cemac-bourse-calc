import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'
import application from './application.js'
import serveurExemple from './exemple/serveurExemple.js'
import referencement from './referencement.js'

// En développement, /api est relayé vers l'API ASP.NET Core (profil http de launchSettings.json).
// `npm run dev:exemple` : des réponses fixes à la place de l'API, pour voir l'interface sans base.
// Au build : balises de partage, robots.txt et sitemap.xml (voir referencement.js), installation sur le téléphone (application.js).
export default defineConfig(({ mode }) => {
  const env = { ...loadEnv(mode, process.cwd(), 'VITE_'), ...process.env }
  return {
    plugins: [
      react(),
      tailwindcss(),
      referencement({ url: env.VITE_SITE_URL, admin: env.VITE_ESPACE === 'admin' }),
      application({ admin: env.VITE_ESPACE === 'admin' }),
      ...(mode === 'exemple' ? [serveurExemple()] : []),
    ],
    server: {
      proxy: mode === 'exemple' ? undefined : { '/api': 'http://localhost:5034' },
    },
  }
})
