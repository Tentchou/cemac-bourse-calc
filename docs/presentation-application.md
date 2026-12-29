# CEMAC Bourse Calc : présentation complète

## 1. En une phrase

CEMAC Bourse Calc est un site web gratuit et éducatif. Il aide un épargnant d'Afrique centrale à comprendre ce que rapporte vraiment un titre coté à la BVMAC, avant de l'acheter.

L'application ne vend rien et ne passe aucun ordre. Les ordres se passent auprès d'une société de bourse agréée par la COSUMAF.

## 2. Le problème

Les épargnants de la CEMAC achètent de plus en plus d'emprunts d'État et d'actions. Mais des questions simples restent sans réponse claire :

- Pourquoi est-ce que je paie plus que le cours affiché ?
- Combien vais-je toucher, et quand ?
- Quel est le vrai rendement, au cours du jour ?
- Combien vais-je payer en frais si j'achète puis revends ?

Les réponses existent, mais elles sont dispersées. Il y a d'un côté le bulletin officiel de la cote, un PDF de 27 pages publié chaque soir, et de l'autre les prospectus. L'application rassemble ces chiffres, fait les calculs et les explique.

## 3. Le site public

### 3.1 L'accueil
- Les titres cotés à la BVMAC : aujourd’hui 33 obligations et 8 actions, de 15 émetteurs.
- Une recherche, des filtres par type et par pays, et une pagination.
- Une carte des 6 pays de la CEMAC, avec le nombre de titres de chaque pays.
- Une affiche où cinq titres de la cote défilent seuls, avec leurs vrais chiffres, et un compteur des visiteurs en ligne. Le compteur ne pose aucun cookie et ne garde pas d'adresse IP.

### 3.2 La fiche d'une obligation
On saisit une date, une quantité et un cours. Le site donne :
- **le coupon couru**, avec le décompte des jours ;
- **le prix plein coupon**, c'est-à-dire le cours plus le coupon couru ;
- **le rendement actuariel** et le **rendement courant** ;
- **l'échéancier complet** (coupons et remboursements), en tableau et en graphique.

Chaque résultat a un lien « Comment c'est calculé ».

### 3.3 La simulation achat / revente (outil éducatif)
Sur la fiche d'une obligation, on simule un achat puis une revente, ou un achat gardé jusqu'à l'échéance.

- **Dates.** On saisit la date de négociation. Le site calcule la date de règlement à J+3 jours ouvrés. Il tient compte des week-ends et des jours fériés.
- **Frais**, calculés sur le montant hors coupon couru et arrondis au franc :
  - commission de la société de bourse (SDB) : 0,30 % proposé, 0,50 % au plus ;
  - TVA sur la commission SDB : 19,25 % ;
  - commission BVMAC : 0,30 %, dont 10 % reversés à la COSUMAF (déjà compris) ;
  - commission de la banque de règlement : à la revente seulement.
- **Ce que le visiteur peut changer :** la commission SDB, la TVA et la commission BR. Les taux BVMAC et COSUMAF sont fixés par l'administrateur.
- **Résultat :**
  - le détail de l'achat et de la revente ;
  - les coupons et remboursements perçus pendant la détention ;
  - le bilan : payé, reçu, gain et rendement net par an.
- **PDF à télécharger.** Le nom de l'application apparaît en filigrane. La mention « outil éducatif, pas un outil de vente » figure sur chaque page.

### 3.4 La fiche d'une action
- Le dernier cours, le nombre d'actions, la capitalisation, les dividendes versés et le rendement du dividende.

### 3.5 L'historique des cours (sur chaque fiche)
- La courbe des cours de clôture et des volumes, sur 1 mois, 3 mois, 6 mois, 1 an ou tout l'historique.
- Le plus haut, le plus bas, la variation sur la période, et le tableau des séances.

### 3.6 La page Méthodes
- Chaque formule est expliquée simplement, avec un exemple chiffré.

### 3.7 Pour tout le monde
- En français et en anglais.
- En thème clair et en thème sombre.
- Lisible sur téléphone dès 360 px de large.
- Utilisable au clavier et avec un lecteur d'écran.

## 4. L'administration

L'administration est un site à part, avec sa propre adresse. Le site public ne contient pas son code.

### 4.1 Les comptes
- Il y a deux rôles :
  - **Admin** : il a tous les droits ;
  - **Éditeur** : il saisit les titres et les cours.
- Le premier compte se crée en ligne de commande. Aucune page publique ne crée de compte.

### 4.2 Les rubriques
| Groupe | Rubrique | Ce qu'on y fait |
|---|---|---|
| Titres | Obligations, Actions | Lister, ajouter, importer, modifier, radier ou supprimer |
| Marché | Cours, Dividendes | Lister, ajouter, importer |
| Référentiel | Émetteurs | Lister, ajouter, importer |
| Référentiel | Jours non ouvrés | Lister, ajouter, importer, préparer une année |
| Référentiel | Frais de bourse (Admin seulement) | Modifier les 6 taux de la simulation |

### 4.3 La saisie
- Chaque rubrique a une liste paginée, une saisie ligne par ligne et un import de fichier Excel ou CSV. Des modèles de fichier sont à télécharger.
- La saisie ligne par ligne et l'import suivent exactement les mêmes règles.
- **Tout ou rien :** s'il reste une ligne en erreur, rien n'est enregistré.

### 4.4 Le bulletin de la cote
- **Import manuel :** on dépose le PDF du bulletin, et l'application fait le reste.
  1. Elle lit les cours.
  2. Elle retrouve chaque titre.
  3. Elle compare le coupon couru publié à son propre calcul.
  4. Elle montre un aperçu, et l'administrateur valide.
- **Import automatique :**
  - Le serveur cherche seul le bulletin sur le site de la BVMAC à 8 h, puis toutes les heures de 17 h 30 à 21 h 30 (heure de Douala).
  - S'il n'y a aucun écart, il importe seul. Sinon, la séance attend un administrateur.
  - Un bouton « Lancer maintenant » permet de ne pas attendre.
- **Action nouvellement cotée :** si le bulletin contient une action que la base ne connaît pas, l'application la crée seule.
  - L'émetteur vient du tableau de la séance. S'il existe déjà, il est réutilisé ; sinon, il est créé.
  - Le nom court et le nombre d'actions viennent du tableau « Capitalisation boursière ». Le nombre n'est gardé que s'il est prouvé : cours × nombre d'actions = capitalisation publiée.
  - La valeur nominale n'est pas dans le bulletin. Elle reste « à compléter » dans Actions, et le site public affiche « Non publié ».
  - Tout est enregistré ensemble : l'émetteur, l'action et les cours. Si un seul cours est refusé, rien n'est enregistré.
  - Exemple réel : RENAPROV FINANCE S.A (microfinance), admise début décembre 2026, 558 919 actions.
  - Une obligation inconnue bloque toujours, car son échéancier n'est pas dans le bulletin.

### 4.5 Les autres outils
- **Modifier un titre :** tout est modifiable sauf l'ISIN et le type.
  - Un titre qui a un historique est radié : il disparaît du site public, mais son historique est gardé.
  - Un titre sans historique est supprimé.
- **Préparer une année du calendrier :** les jours fériés du Cameroun sont calculés, y compris Pâques, le Vendredi saint et l'Ascension. Les deux fêtes de l'Aïd sont saisies à la main.
- **Frais de bourse :** on modifie les taux de la simulation. Un exemple sur 1 000 000 FCFA se met à jour pendant la saisie. La simulation publique applique les nouveaux taux tout de suite.
- **Journal :** chaque création, modification ou suppression est notée, avec l'état avant et après, l'auteur et la date.

## 5. Des calculs vérifiés

- Les données sont réelles. Elles partent du bulletin officiel de la cote n° 2643 du 20/11/2026, puis chaque séance est ajoutée à partir du bulletin du jour.
- À chaque série de tests, les calculs sont comparés aux chiffres publiés par la BVMAC :
  - coupon couru : **33 obligations sur 33 identiques au centime** ;
  - échéanciers : écart de moins de 1 FCFA. Les 4 écarts restants sont expliqués et documentés ;
  - lecture du PDF : les 40 cours sont relus sans erreur, sur 4 bulletins.
- Les conventions de calcul gérées sont Exact/365, Exact/360 et 30E/360.
- Les amortissements gérés sont in fine et constant, avec ou sans différé.
- Tous les calculs utilisent des nombres décimaux exacts, jamais des nombres à virgule flottante.

## 6. Les langages et les outils

### 6.1 Les langages
| Langage | Où il sert |
|---|---|
| **C#** (.NET 10) | Tout le serveur : calculs, règles métier, API |
| **JavaScript (JSX)** | Tout le site : écrans React, logique d'affichage, PDF |
| **SQL** (PostgreSQL) | Base de données, requêtes de lecture, scripts de création |
| **HTML / CSS** | Maquettes validées avant chaque écran, styles (Tailwind) |
| **PowerShell** | Scripts d'installation et de production (secrets, comptes, données) |

### 6.2 Le serveur (back-end)
- ASP.NET Core 10.
- Architecture propre en 4 couches : Domain, Application, Infrastructure, Api.
- Le motif CQRS avec MediatR 12.5.0 : chaque demande a sa classe et son traitement.
- FluentValidation 12.2.0 pour les contrôles de saisie.
- Entity Framework Core 10 pour les écritures et les migrations, Dapper 2.1.89 pour les lectures rapides.
- Npgsql 10 pour se connecter à PostgreSQL.
- PdfPig 0.1.16 pour lire le PDF du bulletin.
- Tests xUnit : 200 tests sur les calculs, 116 tests sur les règles de l'application.

### 6.3 Le site (front-end)
- React 19, Vite 8 et Tailwind CSS 4.
- Axios pour les appels au serveur.
- Icônes Lucide, et drapeaux flag-icons.
- La carte de la CEMAC est un dessin SVG généré à partir de world-atlas, d3-geo et topojson-client.
- read-excel-file, write-excel-file et PapaParse pour les fichiers Excel et CSV.
- jsPDF pour le PDF de la simulation.
- Polices Plus Jakarta Sans et Inter.
- Tests avec `node --test` : 134 tests.

### 6.4 La base de données
- PostgreSQL 17 : en local sur le poste, et chez Neon en production.
- 13 tables : pays, émetteurs, titres, obligations, actions, cours, dividendes, documents sources, jours non ouvrés, paramètres, administrateurs, sessions et journal.
- Les identifiants sont des GUID, jamais des numéros qui se suivent.

### 6.5 La mise en ligne
| Partie | Hébergement |
|---|---|
| Site public | Cloudflare Pages |
| Administration | Cloudflare Pages, projet séparé |
| API | Render |
| Base de données | Neon (PostgreSQL) |
| Code source | GitHub |

## 7. La sécurité

- **Secrets :** aucun mot de passe dans le code. Les mots de passe sont saisis masqués.
- **Base :** l'API utilise un compte limité, qui n'est pas superutilisateur.
- **Requêtes SQL :** elles sont toujours paramétrées.
- **Session d'administration :**
  - cookie protégé (HttpOnly, Secure, SameSite=Strict) qui dure 8 heures ;
  - seule l'empreinte du jeton est gardée en base ;
  - mots de passe hachés en PBKDF2 ;
  - 5 essais de connexion par minute au plus.
- **Écritures :** toute écriture exige un en-tête dédié, contre les requêtes forgées.
- **Limites :**
  - nombre de requêtes par minute ;
  - 500 lignes par import ;
  - PDF de 10 Mo au plus, jamais gardé sur disque.

## 8. Les chiffres clés

- 41 titres cotés réels (33 obligations, 8 actions), de 15 émetteurs et 6 pays.
- 456 tests automatiques : 200 sur les calculs, 122 sur les règles, 134 sur le site.
- 2 langues et 2 thèmes.
- Coupon couru identique à la BVMAC : 33 sur 33.
