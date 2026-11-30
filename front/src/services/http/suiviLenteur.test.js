import assert from 'node:assert/strict'
import { mock, test } from 'node:test'
import { creerSuiviLenteur } from './suiviLenteur.js'

/** Un compteur de requêtes en cours, comme suiviChargement. */
function compteur() {
  let n = 0
  const abonnes = new Set()
  return {
    debut: () => { n += 1; abonnes.forEach((f) => f()) },
    fin: () => { n = Math.max(0, n - 1); abonnes.forEach((f) => f()) },
    lire: () => n,
    abonner: (f) => (abonnes.add(f), () => abonnes.delete(f)),
  }
}

test('une réponse rapide ne fait rien apparaître', (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] })
  const requetes = compteur()
  const lenteur = creerSuiviLenteur(requetes, 3000, globalThis)
  requetes.debut()
  t.mock.timers.tick(2999)
  requetes.fin()
  t.mock.timers.tick(5000)
  assert.equal(lenteur.lire(), false)
})

test('au-delà du délai, le message apparaît ; il disparaît quand tout est chargé', (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] })
  const requetes = compteur()
  const lenteur = creerSuiviLenteur(requetes, 3000, globalThis)
  const prevenu = mock.fn()
  lenteur.abonner(prevenu)

  requetes.debut()
  t.mock.timers.tick(3000)
  assert.equal(lenteur.lire(), true)
  assert.equal(prevenu.mock.callCount(), 1)

  requetes.fin()
  assert.equal(lenteur.lire(), false)
  assert.equal(prevenu.mock.callCount(), 2)
})

test('plusieurs requêtes : le chargement continu compte, pas chaque requête', (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] })
  const requetes = compteur()
  const lenteur = creerSuiviLenteur(requetes, 3000, globalThis)
  requetes.debut()
  t.mock.timers.tick(2000)
  requetes.debut() // une deuxième requête ne relance pas l'attente
  t.mock.timers.tick(1000)
  assert.equal(lenteur.lire(), true)
  requetes.fin()
  assert.equal(lenteur.lire(), true) // une requête reste en cours
  requetes.fin()
  assert.equal(lenteur.lire(), false)
})
