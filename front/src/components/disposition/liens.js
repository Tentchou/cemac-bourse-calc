import { Activity, BookOpen, Briefcase, CalendarDays, GraduationCap, Info, LayoutList, Megaphone } from 'lucide-react'

/** Les pages du site, partagées par l'en-tête et le pied. pages : les routes où le lien est « actif ». */
export const LIENS = [
  { vers: '/', cle: 'nav.titres', icone: LayoutList, pages: ['accueil', 'fiche'] },
  { vers: '/marche', cle: 'nav.marche', icone: Activity, pages: ['marche'] },
  { vers: '/calendrier', cle: 'nav.calendrier', icone: CalendarDays, pages: ['calendrier'] },
  { vers: '/portefeuille', cle: 'nav.portefeuille', icone: Briefcase, pages: ['portefeuille'] },
  { vers: '/debuter', cle: 'nav.debuter', icone: GraduationCap, pages: ['debuter'] },
  { vers: '/methodes', cle: 'nav.methodes', icone: BookOpen, pages: ['methodes'] },
]

/** Pied de page et menu du téléphone : les pages du menu, puis les annonces et « À propos » (le menu d'ordinateur est plein). */
export const LIENS_COMPLETS = [
  ...LIENS,
  { vers: '/annonces', cle: 'nav.annonces', icone: Megaphone, pages: ['annonces', 'annonce'] },
  { vers: '/a-propos', cle: 'nav.apropos', icone: Info, pages: ['apropos'] },
]
