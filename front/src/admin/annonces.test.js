import assert from 'node:assert/strict'
import { test } from 'node:test'
import { dimensions, saisieAnnonce, verifierAnnonce } from './annonces.js'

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
  assert.equal(commande.retirerImage, false)
})

test("l'anglais va par deux ; le lien est une adresse web", () => {
  assert.ok(verifierAnnonce({ ...pleine, titreEn: 'Notice' }, true).erreurs.texteEn)
  assert.ok(verifierAnnonce({ ...pleine, lienSource: 'javascript:alert(1)' }, true).erreurs.lienSource)
  assert.ok(verifierAnnonce({ ...pleine, lienSource: 'bvm-ac.org' }, true).erreurs.lienSource)
})

test("une nouvelle image demande le droit, et part sans l'en-tête data:", () => {
  const image = { dataUrl: 'data:image/jpeg;base64,/9j/AAA' }
  assert.ok(verifierAnnonce({ ...pleine, image }, true).erreurs.droitImage)
  const { commande } = verifierAnnonce({ ...pleine, image, droitImage: true }, true)
  assert.equal(commande.image, '/9j/AAA')
  assert.equal(commande.droitImage, true)
})

test("modifier : l'image en place reste ; retirée, elle est effacée", () => {
  const avant = { ...pleine, imageId: 'x' }
  const saisie = saisieAnnonce(avant)
  assert.deepEqual([verifierAnnonce(saisie, true, avant).commande.image, verifierAnnonce(saisie, true, avant).commande.retirerImage], [null, false])
  assert.equal(verifierAnnonce({ ...saisie, image: null }, true, avant).commande.retirerImage, true)
})

test('une image est réduite sans être déformée, jamais agrandie', () => {
  assert.deepEqual(dimensions(4000, 3000), { largeur: 1200, hauteur: 900 })
  assert.deepEqual(dimensions(800, 600), { largeur: 800, hauteur: 600 })
})
