import assert from 'node:assert/strict'
import { test } from 'node:test'
import { VOEUX, anneeDesVoeux, traits } from './voeux.js'
import { ajouterJours } from '../ui/date/dates.js'

test('les vœux durent dix jours, premier et dernier compris, puis disparaissent', () => {
  assert.equal(ajouterJours(VOEUX.debut, 9), VOEUX.fin)
  assert.equal(anneeDesVoeux(ajouterJours(VOEUX.debut, -1)), null)
  assert.equal(anneeDesVoeux(VOEUX.debut), VOEUX.annee)
  assert.equal(anneeDesVoeux(VOEUX.fin), VOEUX.annee)
  assert.equal(anneeDesVoeux(ajouterJours(VOEUX.fin, 1)), null)
})

test('l’année souhaitée est celle du premier jour', () => {
  assert.equal(String(VOEUX.annee), VOEUX.debut.slice(0, 4))
})

test('le feu d’artifice alterne traits longs et courts, sans dépasser son rayon', () => {
  const t = traits(100, 10)
  const loin = ({ pointe: [x, y] }) => Math.round(Math.hypot(x, y))
  assert.equal(t.length, 10)
  assert.equal(loin(t[0]), 100)
  assert.equal(loin(t[1]), 72)
})
