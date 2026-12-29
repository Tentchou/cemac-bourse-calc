import assert from 'node:assert/strict'
import { test } from 'node:test'
import { balises } from '../referencement.js'
import { estMessagerie, poserApercu, servirImage, servirPage } from './apercus.js'

const ENV = { API_ORIGINE: 'https://api.exemple.test', RELAIS_SECRET: 'secret-de-test' }
const ID = '01a2c122-7592-7ef8-9063-dae6b05169a2'
const PAGE = `https://site.pages.dev/annonces/${ID}`
const WHATSAPP = 'WhatsApp/2.24.6.77 A'
const NAVIGATEUR = 'Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/143.0 Mobile Safari/537.36'

// Les vraies balises du build : si referencement.js change de forme, ces tests le voient.
const HTML = `<head><meta name="description" content="Général" /><title>CEMAC Bourse Calc</title>${balises({ url: 'https://site.pages.dev', titre: 'CEMAC Bourse Calc', description: 'Général' })
  .map(({ attrs }) => `<meta ${Object.entries(attrs).map(([k, v]) => `${k}="${v}"`).join(' ')}>`)
  .join('')}</head>`

const suite = () => Promise.resolve(new Response(HTML, { headers: { 'Content-Type': 'text/html; charset=utf-8', ETag: '"x"', 'X-Frame-Options': 'DENY' } }))
const requete = (agent, url = PAGE) => new Request(url, { headers: { 'User-Agent': agent } })
const APERCU = { titre: 'SEMC : 1 action deviendra 16 actions', description: 'La « COSUMAF » a autorisé…', version: 'abc123' }

test('les messageries sont reconnues, pas les visiteurs ni Google', () => {
  for (const a of [WHATSAPP, 'LinkedInBot/1.0 (compatible; Mozilla/5.0)', 'facebookexternalhit/1.1', 'Twitterbot/1.0', 'TelegramBot (like TwitterBot)']) assert.ok(estMessagerie(a), a)
  for (const a of [NAVIGATEUR, 'Mozilla/5.0 (compatible; Googlebot/2.1)', '', null]) assert.equal(estMessagerie(a), false)
})

test('une messagerie reçoit le titre, le texte et l’image de l’annonce, avec les en-têtes de sécurité', async () => {
  let vue
  const r = await servirPage(requete(WHATSAPP), ENV, suite, (q) => {
    vue = q.url
    return Promise.resolve(Response.json(APERCU))
  })
  const html = await r.text()
  assert.equal(vue, `https://api.exemple.test/api/apercus/annonces/${ID}`)
  assert.ok(html.includes(`property="og:title" content="${APERCU.titre}"`))
  assert.ok(html.includes(`property="og:image" content="https://site.pages.dev/apercus/annonces/${ID}.jpg?v=abc123"`))
  assert.ok(html.includes(`<title>${APERCU.titre}</title>`))
  assert.ok(html.includes('property="og:site_name" content="CEMAC Bourse Calc"'))
  assert.equal(html.includes('Général'), false)
  assert.equal(r.headers.get('X-Frame-Options'), 'DENY')
  assert.equal(r.headers.get('ETag'), null)
})

test('un visiteur reçoit la page telle quelle, sans appel à l’API', async () => {
  const r = await servirPage(requete(NAVIGATEUR), ENV, suite, () => assert.fail('aucun appel attendu'))
  assert.equal(await r.text(), HTML)
})

test('API en panne, titre inconnu, réponse incomplète ou autre adresse : l’aperçu général reste', async () => {
  const cas = [
    () => Promise.reject(new Error('panne')),
    () => Promise.resolve(new Response(null, { status: 404 })),
    () => Promise.resolve(Response.json({ titre: 'Seul' })),
    () => Promise.resolve(new Response('pas du JSON')),
  ]
  for (const envoyer of cas) assert.equal(await (await servirPage(requete(WHATSAPP), ENV, suite, envoyer)).text(), HTML)
  const jamais = () => assert.fail('aucun appel attendu')
  assert.equal(await (await servirPage(requete(WHATSAPP, 'https://site.pages.dev/annonces/seance-2026-12-24'), ENV, suite, jamais)).text(), HTML)
  assert.equal(await (await servirPage(requete(WHATSAPP), { ...ENV, RELAIS_ESPACE: 'admin' }, suite, jamais)).text(), HTML)
})

test('un texte piégé reste du texte', () => {
  const html = poserApercu(HTML, { titre: '"><script>alert(1)</script> $& $1', description: 'a & b', image: 'https://x/y.jpg' })
  assert.equal(html.includes('<script>'), false)
  assert.ok(html.includes('&quot;&gt;&lt;script&gt;alert(1)&lt;/script&gt; $&amp; $1'))
  assert.ok(html.includes('content="a &amp; b"'))
})

test('l’image passe par /apercus, et rien d’autre', async () => {
  let vue
  const envoyer = (q) => {
    vue = q
    return Promise.resolve(new Response('jpg'))
  }
  const r = await servirImage(new Request(`https://site.pages.dev/apercus/titres/${ID}.jpg?v=1`, { method: 'HEAD' }), ENV, envoyer)
  assert.equal(r.status, 200)
  assert.equal(vue.url, `https://api.exemple.test/api/apercus/titres/${ID}.jpg`)
  assert.equal(vue.method, 'GET')
  const jamais = () => assert.fail('aucun appel attendu')
  for (const c of ['/apercus/../admin', `/apercus/titres/${ID}`, '/apercus/admin/sessions', '/apercus/']) {
    assert.equal((await servirImage(new Request(`https://site.pages.dev${c}`), ENV, jamais)).status, 404)
  }
})
