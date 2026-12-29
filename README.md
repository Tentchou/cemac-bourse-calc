# CEMAC Bourse Calc

**Comprendre ce que rapporte vraiment un titre coté à la BVMAC, avant de l'acheter.**

Coupon couru, prix plein coupon, échéancier des coupons et des remboursements, rendement actuariel,
rendement du dividende : chaque calcul est fait au centime, expliqué pas à pas, et **comparé
automatiquement aux chiffres publiés par la Bourse des valeurs mobilières de l'Afrique centrale**.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![React 19](https://img.shields.io/badge/React-19-61DAFB) ![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-336791) ![Tests](https://img.shields.io/badge/tests-660%20verts-2ea44f) ![Langues](https://img.shields.io/badge/FR%20%7C%20EN-clair%20%2F%20sombre-1F5BD6)

**En ligne : [cemac-bourse-calc.pages.dev](https://cemac-bourse-calc.pages.dev)**

> Outil éducatif et indépendant. Ce n'est pas un conseil en investissement ; les ordres se passent
> auprès d'une société de bourse agréée par la COSUMAF.

| Accueil | Calculateur d'une obligation | Mobile, thème sombre |
|---|---|---|
| ![Accueil : les 40 titres cotés, la carte des 6 pays](docs/captures/accueil.jpg) | ![ECMR 6,25 % 2022-2029 : 100 titres au 20/11/2026, coupon couru 186,99 FCFA par titre, identique au bulletin BVMAC](docs/captures/calculateur.jpg) | ![Liste des titres cotés sur téléphone, en thème sombre](docs/captures/mobile-sombre.jpg) |

---

## Pourquoi

De plus en plus d'épargnants de la CEMAC achètent des emprunts d'État (Cameroun, Gabon, Congo, Tchad…)
et des actions cotées. Mais les questions les plus simples restent sans réponse claire :

- *Pourquoi est-ce que je paie plus que le cours affiché ?* Parce qu'il faut ajouter le coupon couru.
- *Combien vais-je toucher, et quand ?* Cela dépend de l'échéancier, du différé et de l'amortissement.
- *Quel est le vrai rendement, au cours d'aujourd'hui ?*

Les réponses existent, mais elles sont réparties dans un PDF de 27 pages publié chaque soir (le bulletin
officiel de la cote) et dans des prospectus. CEMAC Bourse Calc les rassemble, les calcule et les explique.

## Objectif

- Donner, pour chaque titre coté, les chiffres qu'un épargnant doit connaître avant d'acheter : prix réel, revenus, dates, rendement.
- Montrer le calcul, pas seulement le résultat, pour qu'il puisse être vérifié.
- Prouver la justesse du calcul en le confrontant automatiquement aux publications officielles de la BVMAC.

**Pour qui ?**
- **Les épargnants :** comprendre avant d'acheter, puis vérifier l'avis d'opéré reçu de sa société de bourse.
- **Les professionnels :** un outil de contrôle indépendant pour les équipes de règlement et de back-office.
- **Le marché :** rendre la cote lisible, et donc plus attractive.

## Des chiffres vérifiés contre la BVMAC, pas des chiffres d'exemple

Le point de départ est le **bulletin officiel de la cote n° 2643 du 20/11/2026** : 33 obligations,
7 actions, 14 émetteurs, chaque ligne reliée à sa page d'origine ([donnees/bvmac](donnees/bvmac/2026-11-20_BOC-2643/LISEZMOI.md)).
Depuis, chaque séance est ajoutée à partir du bulletin du jour. Une action admise ensuite (RENAPROV, microfinance,
bulletin n° 2658) a été créée à partir du bulletin seul ([donnees/bvmac](donnees/bvmac/2026-12-11_BOC-2658/LISEZMOI.md)).

À chaque exécution des tests, le calcul est confronté à la publication officielle :

| Contrôle | Résultat |
|---|---|
| Coupon couru au règlement J+3, recalculé pour chaque obligation | **33 / 33 identiques au centime** |
| Échéanciers (capital et intérêts) face aux fiches des émetteurs | identiques à moins d'1 FCFA ; 4 écarts expliqués et documentés |
| Lecture automatique du PDF du bulletin | les 40 cours redonnés au centime ; 4 bulletins lus sans erreur |

Les écarts restants ne sont pas cachés. Ils sont listés avec leur cause (arrondi de la part
d'amortissement, fiche ALIOS calculée en Exact/360). Un test échoue s'ils disparaissent, pour qu'on
les retire de la liste.

## Ce que fait l'application

### Site public
- **Tous les titres cotés** (41 aujourd’hui), avec recherche, filtres par type et par pays, une carte des 6 pays et une pagination.
- **Fiche obligation :** caractéristiques, puis le calculateur. On saisit une date, une quantité et un cours, et on obtient :
  - le coupon couru, avec le décompte des jours ;
  - le prix plein coupon ;
  - le rendement actuariel et le rendement courant ;
  - l'échéancier complet, avec son graphique.
- **Simulation achat / revente (outil éducatif) :** sur la fiche d'une obligation, on simule un achat puis une revente, ou un achat gardé jusqu'à l'échéance.
  - Règlement à J+3 jours ouvrés, week-ends et jours fériés compris.
  - Frais calculés au franc : commission de la société de bourse et sa TVA, commission BVMAC (part COSUMAF comprise), commission de la banque de règlement à la revente. Les taux viennent de l'administration ; le visiteur peut changer ceux qui dépendent de sa société de bourse.
  - Bilan : ce qui est payé, ce qui est reçu (coupons, remboursements, revente), le gain et le rendement net par an.
  - PDF à télécharger, marqué « outil éducatif ».
- **Fiche action :** le dernier cours, le nombre d'actions, la capitalisation, les dividendes et le rendement du dividende.
- **Historique des cours, sur chaque fiche :** la courbe des cours de clôture avec les volumes, sur 1 mois, 3 mois, 6 mois, 1 an ou tout l'historique ; le plus haut, le plus bas, la variation sur la période, et le tableau des séances. Survol à la souris, au doigt ou au clavier.
- **Wouri explique la fiche :** un « ? » sur chaque chiffre important ouvre une explication courte, écrite d'avance et remplie avec les chiffres de la page (sans IA, sans limite). Pour une question libre, l'assistante IA reçoit les chiffres du titre, relus par le serveur. Elle explique, elle ne conseille jamais.
- **Actions divisées (fractionnement) :** quand une société divise son action, la fiche le dit et la courbe reste comparable. Les cours et dividendes d'avant sont ramenés à la nouvelle action à la lecture ; les chiffres publiés ne sont jamais modifiés. Le portefeuille demande une fois s'il faut mettre à jour la quantité et le prix d'achat.
- **Annonces :** les nouvelles de la finance en zone CEMAC, par type (marché, paiements, sociétés, institutions, infos). Une seule à la une, les autres dans un fil par mois ; chacune a sa page, avec un texte aussi long qu'il faut, des tableaux et jusqu'à cinq images.
  - Le site en fait trois sortes seul, à partir de ses données : résumé de chaque séance, paiements des obligations 2 jours avant, nouveau titre à la cote.
  - Les autres sont écrites dans l'administration, avec leur source ; la suite et les images sont facultatives.
  - « Mettre en statut » prépare une image en hauteur (1080 × 1920) et ouvre le menu de partage du téléphone.
- **Liens partagés :** envoyé sur WhatsApp ou LinkedIn, le lien d'une annonce ou d'un titre montre sa propre image et son texte.
  - L'API dessine l'image (SkiaSharp), sans aucun cours : une messagerie garde l'image longtemps, un ancien prix tromperait.
  - Le relais du site ne change la page que pour ces messageries. Si l'API tarde plus de 6 secondes, le lien garde l'aperçu général.
- **Méthodes :** chaque formule expliquée avec un exemple chiffré, et un lien « Comment c'est calculé » sous chaque résultat.
- **Utilisable par tous :** français et anglais, thème clair et sombre, parfait dès 360 px de large, accessible au clavier et aux lecteurs d'écran.

### Administration (`/admin`)
- **Un site à part.** En ligne, l'administration n'est pas sur le site public. Elle a son propre projet Cloudflare Pages, construit avec `VITE_ESPACE=admin` et protégé en entier par Cloudflare Access (code envoyé par e-mail).
  - Le relais de ce projet porte `RELAIS_ESPACE=admin` et un secret à lui ; l'API l'attend dans `Relais:SecretAdmin`.
  - Le site public ne contient pas le code de l'administration. Son relais et l'API refusent `/api/admin` (404).
  - En développement, l'administration reste sous `/admin`.
- **Deux rôles :** Admin (tous les droits) et Éditeur (titres et cours).
- **Sept rubriques :** obligations, actions, cours, dividendes, émetteurs, jours non ouvrés et frais de bourse (Admin seulement : les taux de la simulation, avec un exemple sur 1 000 000 FCFA mis à jour pendant la saisie). Chacune a une liste paginée par le serveur, une saisie à l'unité et un import de fichier (Excel ou CSV), avec des modèles à télécharger.
- **Diviser une action :** saisie avant le bulletin, avec le lien de l'avis et un tableau avant / après. Elle prend effet avec le premier cours enregistré à partir de sa date, puis ne change plus. Si le nombre d'actions du bulletin ne correspond pas à celui du site, l'import s'arrête et propose d'enregistrer la division.
- **Annonces (Admin seulement) :** écrire, publier ou garder en brouillon, avec le français, l'anglais facultatif, une suite mise en forme et cinq images au plus. Chaque sorte d'annonce automatique s'allume ou s'éteint, et une annonce peut être cachée.
  - L'image est réduite dans le navigateur (1 200 px, JPG), ce qui retire aussi les données cachées de la photo. L'API refuse au-delà de 1 Mo et reconnaît JPG, PNG et WebP à leur contenu.
  - « Mettre en statut » reste éteint pour les séances tant que l'administrateur ne l'a pas permis.
- **Import du bulletin de la cote (PDF) en un geste :**
  1. l'API lit le PDF ;
  2. elle rapproche chaque titre de la base ;
  3. elle compare chaque coupon couru publié au calcul ;
  4. elle affiche un aperçu, puis l'administrateur valide.

  La saisie quotidienne des cours passe ainsi de 40 lignes à un seul dépôt de fichier.
- **Action nouvellement cotée :** si le bulletin contient une action inconnue, l'application la crée à l'enregistrement, avec les cours de la séance, en une seule transaction.
  - L'émetteur vient du tableau de la séance ; il est réutilisé s'il existe déjà, sinon créé.
  - Le nom court et le nombre d'actions viennent du tableau « Capitalisation boursière ». Le nombre n'est retenu que si cours × nombre d'actions = capitalisation publiée.
  - La valeur nominale n'est pas publiée au bulletin : elle reste « à compléter » dans Actions.
  - Une obligation inconnue bloque toujours l'import : son échéancier n'est pas dans le bulletin.
- **Récupération automatique du bulletin.** En production, l'API cherche elle-même le bulletin sur le site de la BVMAC à 8 h, 17 h 30, 18 h 30, 19 h 30, 20 h 30 et 21 h 30 (heure de Douala).
  - Elle prend les séances publiées après la dernière séance en base, cinq au plus par passage, de la plus ancienne à la plus récente.
  - Elle importe seule si l'analyse ne trouve aucun écart (titres reconnus ou nouvelles actions décrites par le bulletin, coupons courus identiques au calcul). Sinon elle s'arrête et la séance attend un administrateur.
  - Un bouton « Lancer maintenant » fait un passage sans attendre l'heure prévue.
  - Réglages : section `ImportAutomatique` ; `ImportAutomatique__AuteurEmail` désigne le compte au nom duquel les cours sont importés et journalisés.
- **Modifier un titre :** un clic sur la ligne rouvre le formulaire prérempli. Tout est modifiable sauf l'ISIN et le type. Un titre qui a déjà des cours, des dividendes ou des documents est **radié** (masqué du site public, historique conservé) ; seul un titre sans historique est effacé.
- **Préparer une année du calendrier :** les jours fériés certains du Cameroun (dates fixes, Vendredi saint, Ascension, report du dimanche au lundi) sont calculés, comparés au calendrier déjà saisi, puis ajoutés après validation. Les deux fêtes de l'Aïd, fixées par la lune, sont saisies à la publication de l'avis de la BVMAC.
- **Tout ou rien :** s'il reste une seule ligne à corriger, rien n'est enregistré. La saisie à l'unité et l'import suivent exactement les mêmes règles.

## Le calcul, en bref

| Notion | Règle appliquée (vérifiée sur le bulletin) |
|---|---|
| Coupon couru | nominal restant × taux × jours ÷ base, depuis la dernière date de coupon jusqu'au **règlement à J+3 jours ouvrés** |
| Conventions de décompte | Exact/365, Exact/360, 30E/360 : une classe par convention, portée par chaque titre |
| Amortissement | in fine ou constant, avec différé d'échéances ; périodicité annuelle, semestrielle, trimestrielle ou mensuelle |
| Jours ouvrés | week-ends et jours fériés de la place ; paiement reporté au jour ouvré suivant |
| Rendement actuariel | taux qui égalise le prix plein coupon et les flux futurs (résolution numérique) |

Tout est calculé en `decimal`, jamais en virgule flottante, dans une couche Domain en C# pur, sans dépendance externe.

## Architecture

<!-- GIF de l'architecture : glisser le fichier ici, dans l'éditeur de GitHub. -->

```mermaid
flowchart LR
  F["front/ · React 19 + Vite + Tailwind 4"] -->|"/api (JSON)"| A["Api · ASP.NET Core 10<br/>contrôleurs fins, sécurité"]
  A --> M["Application · CQRS (MediatR)<br/>une requête = un handler + un validateur"]
  M --> D["Domain · calcul financier<br/>C# pur, decimal, sans dépendance"]
  M --> I["Infrastructure<br/>EF Core (écriture) · Dapper (lecture) · PdfPig"]
  I --> P[("PostgreSQL 17")]
```

| Dossier | Rôle |
|---|---|
| `src/CemacBourseCalc.Domain` | Coupon couru, échéancier, rendements, conventions, jours ouvrés, ISIN (clé de Luhn, pays CEMAC) |
| `src/CemacBourseCalc.Application` | Commands et Queries, validation FluentValidation, lecture du bulletin (code pur, testé) |
| `src/CemacBourseCalc.Infrastructure` | Requêtes SQL paramétrées (Dapper), migrations EF Core, lecture PDF (PdfPig) |
| `src/CemacBourseCalc.Api` | Routes publiques et d'administration, session, limitation des requêtes |
| `front/` | Site public et administration (module chargé à part) |
| `tests/` | xUnit (Domain, Application) ; `node --test` pour le front |
| `donnees/bvmac/` | Données réelles du bulletin, prêtes à importer (le PDF d'origine se télécharge sur le site de la BVMAC) |
| `docs/` | Schéma des tables ([diagramme](docs/schema.md), [SQL](docs/schema.sql)) |
| `maquettes/` | Maquettes HTML validées avant chaque écran |

**Performances**
- Les listes sont paginées par la base : le total et la page arrivent en un seul aller-retour, 50 lignes au plus.
- Les colonnes filtrées sont indexées.
- Le contrôle du coupon couru coûte deux lectures par page.
- La lecture du PDF s'arrête dès que les tableaux de la séance sont lus (5 pages sur 27).

## Sécurité

- **Aucun secret dans le dépôt.** La chaîne de connexion vit dans les user-secrets, et les mots de passe sont saisis masqués.
- **Base au moindre privilège :** un compte pour l'API, propriétaire de sa base mais pas superutilisateur, et un compte en lecture seule.
- **Requêtes SQL toujours paramétrées.** La recherche est échappée et les filtres sont contrôlés sur liste blanche.
- **Session d'administration :**
  - cookie `HttpOnly`, `Secure`, `SameSite=Strict`, d'une durée de 8 heures ;
  - seule l'empreinte SHA-256 du jeton est gardée en base ;
  - mots de passe hachés en PBKDF2 ;
  - 5 essais de connexion par minute.
- **Administration en ligne derrière Cloudflare Access**, sur un site à part ; l'API n'est joignable qu'au travers des relais des deux sites (accès direct refusé).
- **Protection CSRF :** toute écriture exige un en-tête dédié.
- **Limites :** nombre de requêtes par minute, taille des envois, 500 lignes par import, PDF de 10 Mo au plus gardé en mémoire seulement.
- **Traçabilité :** chaque création, modification, radiation ou suppression est inscrite au journal d'administration (avec l'état avant et après), dans la même transaction.

## Mise en ligne

| Partie | Hébergement |
|---|---|
| Site public | Cloudflare Pages · `cemac-bourse-calc.pages.dev` |
| Administration | Cloudflare Pages, projet séparé (`VITE_ESPACE=admin`) |
| API | Render (conteneur .NET), appelée par le relais `/api` de chaque site |
| Base de données | Neon (PostgreSQL), compte de l'API au moindre privilège |
| Code source | GitHub |

Les changements de la base passent par `scripts/migrations_idempotent.sql` (généré par `dotnet ef migrations script -i`,
relançable sans risque), exécuté sur Neon **avant** le déploiement de l'API qui en a besoin.

## Démarrer

Prérequis : .NET SDK 10, Node 22, PostgreSQL 16 ou plus.

1. **Base de données.** Créez la base et ses deux comptes ; les mots de passe sont demandés au clavier, masqués :

   ```bash
   psql -h localhost -p 5433 -U postgres -d postgres -f scripts/creer_base.sql
   ```

   Puis enregistrez la chaîne de connexion de l'API dans les user-secrets :

   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts\configurer_secret.ps1
   ```

   (Sans `psql` : suivez `scripts/creer_base_dbvisualizer.sql`.)

2. **Migrations.**

   ```bash
   dotnet tool restore
   dotnet ef database update -p src/CemacBourseCalc.Infrastructure -s src/CemacBourseCalc.Api
   ```

3. **API, puis site.**

   ```bash
   dotnet run --project src/CemacBourseCalc.Api --launch-profile http
   ```

   ```bash
   cd front && npm install && npm run dev
   ```

   Pour voir le site sans API ni base, avec des données d'exemple : `cd front && npm run dev:exemple`.

4. **Premier compte d'administration.** Le mot de passe est demandé au clavier ; aucune route publique ne crée de compte.

   ```bash
   dotnet run --project src/CemacBourseCalc.Api -- creer-admin
   ```

   Mot de passe oublié : `dotnet run --project src/CemacBourseCalc.Api -- reinitialiser-mdp` (e-mail, puis nouveau mot de passe masqué ; les sessions ouvertes du compte sont fermées). En production : `scripts/reinitialiser_mdp_production.ps1 -Hote <hôte Neon>`.

5. **Données réelles.** Dans `/admin`, importez dans l'ordre les fichiers de [donnees/bvmac/2026-11-20_BOC-2643](donnees/bvmac/2026-11-20_BOC-2643/LISEZMOI.md) : émetteurs, obligations, actions, cours, dividendes. Ensuite, chaque séance s'ajoute en déposant le PDF du bulletin.

6. **Tests.**

   ```bash
   dotnet test
   ```

   ```bash
   cd front && npm test
   ```

## API

| Public | |
|---|---|
| `GET api/titres` · `GET api/titres/{id}` | liste et fiche des titres |
| `GET api/titres/{id}/cours` | historique des cours (environ cinq ans de séances, du plus ancien au plus récent) |
| `GET api/obligations/{id}/coupon-couru?dateNegociation&quantite&cours` | coupon couru et prix plein coupon |
| `GET api/obligations/{id}/echeancier` · `…/rendement` | échéancier, rendements |
| `GET api/obligations/{id}/simulation?…` | simulation achat / revente avec les frais |
| `GET api/frais-bourse` | taux des frais utilisés par la simulation |
| `GET api/actions/{id}/rendement-dividende?cours` | rendement du dividende |

L'administration (`api/admin/…`, session obligatoire) offre pour chaque rubrique trois routes :
`GET` (liste paginée), `POST` (création d'une ligne) et `POST …/masse` (import, tout ou rien). S'y ajoutent
`POST api/admin/bulletins/analyse` (aperçu du PDF du bulletin), `POST api/admin/bulletins/enregistrer`
(nouvelles actions et cours de la séance, tout ou rien), `GET api/admin/frais-bourse` · `PUT api/admin/frais-bourse`
et `GET api/admin/compteurs`.
Pour les titres : `GET api/admin/titres/{id}` (détail), `PUT api/admin/obligations/{id}` · `PUT api/admin/actions/{id}`
(modification) et `DELETE api/admin/titres/{id}` (radiation ou effacement). Pour le calendrier :
`GET api/admin/jours-non-ouvres/preparation?annee=` (aperçu des jours fériés d'une année).

## Feuille de route

- [x] Calcul : coupon couru, prix plein coupon, échéancier, rendements, conventions, jours ouvrés
- [x] Site public : titres, fiches, calculateur, méthodes ; FR/EN, clair/sombre, mobile
- [x] Données réelles du bulletin n° 2643 et comparaison automatique avec la BVMAC
- [x] Administration : listes paginées, saisie à l'unité, import de fichier
- [x] Import du bulletin de la cote (PDF) avec aperçu et contrôle des coupons courus
- [x] Historique des cours et graphiques d'évolution
- [x] Téléchargement automatique du bulletin chaque soir, avec création des actions nouvellement cotées
- [x] Modification et radiation des titres, avec journal
- [x] Calendrier officiel des jours fériés du Cameroun, préparé année par année
- [x] Simulation achat / revente avec les frais de bourse
- [x] Mise en ligne (Cloudflare Pages, Render, Neon)
- [ ] Portefeuille simulé (fictif, éducatif)

## Sources

Les données viennent des publications officielles de la **BVMAC** (bulletins officiels de la cote,
fiches des émetteurs) et des prospectus visés par la **COSUMAF**, le régulateur du marché financier de
l'Afrique centrale. Elles restent la propriété de leurs auteurs. Ce projet n'est affilié ni à la BVMAC
ni à la COSUMAF.

## Licence

Code publié sous licence [MIT](LICENSE). Les données de la BVMAC et de la COSUMAF n'en font pas partie :
elles restent soumises aux conditions de leurs auteurs.
