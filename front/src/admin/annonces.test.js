import assert from 'node:assert/strict'
import { test } from 'node:test'
import { decouperCorps } from '../components/annonces/corps.js'
import { deplacer, dimensions, inserer, saisieAnnonce, suivreImages, verifierAnnonce } from './annonces.js'

const pleine = { ...saisieAnnonce(null), titre: ' Avis SEMC ', texte: 'Texte', source: 'BVMAC' }

test('une saisie vide dit ce qui manque', () => {
  assert.deepEqual(Object.keys(verifierAnnonce(saisieAnnonce(null), true).erreurs), ['titre', 'texte', 'source'])
})

test('les champs facultatifs vides partent à null, les espaces sont retirés', () => {
  const { commande } = verifierAnnonce(pleine, true)
  assert.equal(commande.titre, 'Avis SEMC')
  assert.equal(commande.titreEn, null)
  assert.equal(commande.lienSource, null)
  assert.equal(commande.publier, true)
  assert.equal(commande.corps, null)
  assert.deepEqual(commande.images, [])
})

test("l'anglais va par deux ; le lien est une adresse web", () => {
  assert.ok(verifierAnnonce({ ...pleine, titreEn: 'Notice' }, true).erreurs.texteEn)
  assert.ok(verifierAnnonce({ ...pleine, lienSource: 'javascript:alert(1)' }, true).erreurs.lienSource)
  assert.ok(verifierAnnonce({ ...pleine, lienSource: 'bvm-ac.org' }, true).erreurs.lienSource)
})

test("une nouvelle image demande le droit, et part sans l'en-tête data:", () => {
  const images = [{ dataUrl: 'data:image/jpeg;base64,/9j/AAA', legende: ' Le siège ' }]
  assert.ok(verifierAnnonce({ ...pleine, images }, true).erreurs.droitImage)
  const { commande } = verifierAnnonce({ ...pleine, images, droitImage: true }, true)
  assert.deepEqual(commande.images, [{ id: null, contenu: '/9j/AAA', legende: 'Le siège' }])
  assert.equal(commande.droitImage, true)
})

test('modifier : les images en place partent par leur identifiant, dans l’ordre voulu', () => {
  const saisie = saisieAnnonce({ ...pleine, images: [{ id: 'a', legende: null }, { id: 'b', legende: 'B' }] })
  const { commande } = verifierAnnonce({ ...saisie, images: deplacer(saisie.images, 1, -1) }, true)
  assert.deepEqual(commande.images.map((i) => i.id), ['b', 'a'])
  assert.equal(commande.droitImage, false)
  assert.equal(deplacer(saisie.images, 0, -1), saisie.images)
})

test('les images placées dans le texte suivent leur image', () => {
  const [a, b, c] = [{ id: 'a' }, { id: 'b' }, { dataUrl: 'c' }]
  const texte = 'Début\n[image 1]\nMilieu\n[image 3]'
  assert.equal(suivreImages(texte, [a, b, c], [b, a, c]), 'Début\n[image 2]\nMilieu\n[image 3]')
  assert.equal(suivreImages(texte, [a, b, c], [b, c]), 'Début\nMilieu\n[image 2]')
  assert.equal(suivreImages('voir [image 1] ici', [a], []), 'voir [image 1] ici')
})

test('la mise en forme s’écrit sur sa ligne, le gras autour du texte choisi', () => {
  assert.deepEqual(inserer('Le nominal', 3, 10, 'gras'), { texte: 'Le **nominal**', debut: 5, fin: 12 })
  assert.equal(inserer('Début', 5, 5, 'titre').texte, 'Début\n## Intertitre')
  assert.equal(inserer('a\nb', 1, 1, 'image', 2).texte, 'a\n[image 2]\nb')
  assert.equal(decouperCorps(inserer('', 0, 0, 'tableau').texte)[0].lignes.length, 1)
})

test('une image est réduite sans être déformée, jamais agrandie', () => {
  assert.deepEqual(dimensions(4000, 3000), { largeur: 1200, hauteur: 900 })
  assert.deepEqual(dimensions(800, 600), { largeur: 800, hauteur: 600 })
})
