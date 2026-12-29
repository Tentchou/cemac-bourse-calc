import assert from 'node:assert/strict'
import { test } from 'node:test'
import { decouperCorps, decouperPhrase, imagesPlacees, minutesLecture } from './corps.js'

test('un texte devient des blocs : intertitre, paragraphe, liste, tableau, image', () => {
  const blocs = decouperCorps('Début\nsur deux lignes.\n\n## Le calendrier\n- un\n- deux\n\n| Ce qui change | Avant | Après |\n| --- | --- | --- |\n| Nominal | 10 000 | 625 |\n[image 2]\nFin.')
  assert.deepEqual(blocs, [
    { type: 'paragraphe', texte: 'Début\nsur deux lignes.' },
    { type: 'titre', texte: 'Le calendrier' },
    { type: 'liste', points: ['un', 'deux'] },
    { type: 'tableau', entete: ['Ce qui change', 'Avant', 'Après'], lignes: [['Nominal', '10 000', '625']] },
    { type: 'image', numero: 2 },
    { type: 'paragraphe', texte: 'Fin.' },
  ])
  assert.deepEqual([...imagesPlacees(blocs)], [2])
})

test('une ligne vide sépare deux paragraphes, deux listes ; un texte vide ne donne rien', () => {
  assert.equal(decouperCorps('a\n\nb').length, 2)
  assert.equal(decouperCorps('- a\n\n- b').length, 2)
  assert.deepEqual(decouperCorps(null), [])
})

test('gras et adresses dans une phrase ; le point final reste hors du lien', () => {
  assert.deepEqual(decouperPhrase('Le **nominal** : https://www.bvm-ac.org/avis.'), [
    { texte: 'Le ' }, { texte: 'nominal', gras: true }, { texte: ' : ' }, { texte: 'bvm-ac.org/avis', lien: 'https://www.bvm-ac.org/avis' }, { texte: '.' },
  ])
  assert.deepEqual(decouperPhrase('javascript:alert(1)'), [{ texte: 'javascript:alert(1)' }])
})

test('le temps de lecture n’est dit que pour un long texte', () => {
  assert.equal(minutesLecture('mot '.repeat(100)), 0)
  assert.equal(minutesLecture('mot '.repeat(600)), 3)
})
