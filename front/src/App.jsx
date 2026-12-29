import { lazy, Suspense } from 'react'
import Disposition from './components/disposition/Disposition'
import { PreferencesProvider } from './contexte/Preferences'
import Annonces from './pages/public/Annonces'
import LireAnnonce from './pages/public/LireAnnonce'
import APropos from './pages/public/APropos'
import Accueil from './pages/public/Accueil'
import Calendrier from './pages/public/Calendrier'
import FicheTitre from './pages/public/FicheTitre'
import Debuter from './pages/public/Debuter'
import Introuvable from './pages/public/Introuvable'
import Marche from './pages/public/Marche'
import Methodes from './pages/public/Methodes'
import Portefeuille from './pages/public/Portefeuille'
import { RouteurProvider, useRoute } from './routeur/Routeur'

// L'administration a son propre site (projet Pages protégé par Cloudflare Access), construit avec
// VITE_ESPACE=admin. Le build public ne la contient pas : /admin y mène à « page introuvable ».
// En développement, elle reste sous /admin.
const SITE_ADMIN = import.meta.env.VITE_ESPACE === 'admin'
const EspaceAdmin = SITE_ADMIN || import.meta.env.DEV ? lazy(() => import('./pages/admin/EspaceAdmin')) : null
// La vitrine des composants n'existe qu'en développement : absente du build de production.
const Vitrine = import.meta.env.DEV ? lazy(() => import('./pages/vitrine/Vitrine')) : null

function PagePublique() {
  const { route } = useRoute()
  switch (route.page) {
    case 'accueil':
      return <Accueil />
    case 'fiche':
      return <FicheTitre key={route.id} id={route.id} />
    case 'methodes':
      return <Methodes />
    case 'marche':
      return <Marche />
    case 'calendrier':
      return <Calendrier />
    case 'portefeuille':
      return <Portefeuille />
    case 'annonces':
      return <Annonces />
    case 'annonce':
      return <LireAnnonce key={route.adresse} adresse={route.adresse} />
    case 'apropos':
      return <APropos />
    case 'debuter':
      return <Debuter />
    case 'vitrine':
      return Vitrine ? <Vitrine /> : <Introuvable />
    default:
      return <Introuvable />
  }
}

export default function App() {
  // Sur le site de l'administration, toute adresse hors /admin y ramène.
  if (SITE_ADMIN && !window.location.pathname.startsWith('/admin')) window.history.replaceState(null, '', '/admin')
  if (EspaceAdmin && window.location.pathname.startsWith('/admin')) {
    return (
      <Suspense fallback={null}>
        <EspaceAdmin />
      </Suspense>
    )
  }
  return (
    <PreferencesProvider>
      <RouteurProvider>
        <Disposition>
          <Suspense fallback={null}>
            <PagePublique />
          </Suspense>
        </Disposition>
      </RouteurProvider>
    </PreferencesProvider>
  )
}
