# Sleeptrack API

## Lancer avec Docker

Prérequis : Docker avec le plugin Compose.

À la racine du dépôt, démarrez l’API et MongoDB :

```sh
docker compose up --build
```

L’API est disponible à <http://localhost:8080>. Par exemple, consultez les utilisateurs avec `GET http://localhost:8080/api/users`. Au premier démarrage, l’application peuple MongoDB avec ses données de démonstration.

Un PDF de rapport peut être téléchargé avec `GET http://localhost:8080/api/reports/{id}/pdf`. Les PDF sont conservés dans le volume Docker `report_files`, monté sur `/app/App_Data`.

Compose conserve MongoDB et les PDF dans les volumes `mongodb_data` et `report_files` lors des redémarrages. Pour arrêter les services sans supprimer les données, utilisez `docker compose down`. Pour supprimer aussi les données persistées, utilisez `docker compose down --volumes`.

Le port HTTP de l’hôte peut être changé avec `SLEEPTRACK_HTTP_PORT` (par exemple `SLEEPTRACK_HTTP_PORT=8081 docker compose up --build`). La chaîne de connexion MongoDB peut être remplacée au moyen de `SLEEPTRACK_MONGODB_CONNECTION`. En environnement PowerShell, définissez ces variables avant d’exécuter Compose : `$env:SLEEPTRACK_HTTP_PORT = "8081"`. Ne placez pas de mot de passe ou de clé dans les fichiers suivis par Git ; fournissez toute valeur sensible via l’environnement d’exécution.

## API REST et Swagger

La documentation interactive est sur <http://localhost:8080/swagger> avec Docker (ou <http://localhost:5255/swagger> en développement). Elle liste toutes les routes et permet de les essayer.

Les routes de données exigent un jeton JWT et ne donnent accès qu'aux données de l'utilisateur connecté (une ressource d'un autre utilisateur répond 404) :

1. `POST /api/auth/register` crée un compte (10 crédits de bienvenue), ou `POST /api/auth/login` connecte un compte existant. Les deux renvoient un `token`.
2. Dans Swagger, cliquez sur **Authorize** et collez le jeton (sans le mot `Bearer`). Un client React envoie l'en-tête `Authorization: Bearer <jeton>`.
3. Appelez les routes. La langue des messages suit l'en-tête `Accept-Language` (`fr` par défaut, `en`, `es`).

Au démarrage, en développement (ou avec `Seed__Enabled=true`, comme dans docker-compose), des comptes de démonstration sont créés dans MongoDB, comme `SampleData` sur le site MVC. Leurs nuits, habitudes, scores et rapport passent par les vrais services :

| Compte | Mot de passe | Contenu |
| --- | --- | --- |
| `admin@sleeptrack.test` | `Admin123!` | Administrateur, créé seulement en environnement Development |
| `test@sleeptrack.test` | `Test123!` | 14 nuits, une commande payée (+30), un rapport (-1) : 39 crédits |
| `marie@sleeptrack.test` | `Marie123!` | 7 nuits, une commande en attente, 10 crédits |
| `demo@sleeptrack.test` | `Demo1234!` | 14 nuits, 10 crédits |

Ce sont des mots de passe fictifs de démonstration. Hors développement, l'administrateur vient de `Seed:AdminEmail` / `Seed:AdminPassword` (voir plus bas). Les comptes générés par Bogus ne peuvent pas se connecter.

| Routes | Rôle |
| --- | --- |
| `/api/auth/register`, `/api/auth/login` | Inscription (+10 crédits) et connexion |
| `/api/auth/forgot-password`, `/api/auth/reset-password` | Mot de passe oublié : lien par courriel, puis nouveau mot de passe |
| `/api/users/me` | Profil (un nouvel objectif de sommeil recalcule tous les scores) ; `DELETE` supprime le compte et toutes ses données |
| `/api/users/me/export` | Export JSON de toutes ses données (profil, nuits, habitudes, scores, crédits, commandes, rapports, articles) |
| `/api/sleep-entries` | Nuits ; chaque écriture recalcule le Score de Sommeil |
| `/api/habit-entries` | Habitudes quotidiennes et Score d'Habitudes |
| `/api/scores`, `/api/scores/latest`, `/api/scores/summary`, `/api/scores/{date}` | Scores avec l'état de la mascotte ; `summary` renvoie les chiffres du tableau de bord |
| `/api/reports`, `/api/reports/{id}/pdf`, `/api/reports/{id}/email` | Rapports premium (1 crédit, 402 si le solde est insuffisant), PDF et envoi du PDF par courriel |
| `/api/credits` | Solde et historique |
| `/api/orders`, `/api/orders/credit-pack`, `/api/orders/checkout`, `/api/orders/{id}/cancel` | Achat de crédits avec Stripe Checkout et commandes (voir « Achat de crédits ») |
| `/api/friends`, `/api/friends/requests`, `/api/friends/requests/{id}/accept`, `/api/friends/requests/{id}/decline`, `/api/friends/{id}` | Amis : demande par courriel (même réponse 202 si l'adresse n'existe pas), acceptation ou refus par le destinataire, retrait ou annulation ; listes paginées (`?direction=Sent` pour les demandes envoyées) |
| `/api/messages/unread-count`, `/api/messages/{friendId}`, `/api/messages/{friendId}/read` | Messagerie entre amis : historique paginé (du plus récent au plus ancien), envoi (403 si ce n'est pas un ami accepté), messages lus ; temps réel par SignalR sur `/hubs/chat` (événement `MessageReceived`) |

Les heures de coucher et de lever sont des heures locales sans fuseau, par exemple `"2026-01-14T22:00:00"`. Les scores sont calculés par le serveur avec les mêmes règles que le site MVC (`ScoringService`, `HabitScoreService`, `MascotService`).

La clé de signature des jetons se configure avec `Jwt:Key` (au moins 32 caractères) : `dotnet user-secrets set "Jwt:Key" "..."` depuis `Sleeptrack/`, ou `SLEEPTRACK_JWT_KEY` avec Docker. Sans clé, une clé temporaire est générée et les jetons deviennent invalides au redémarrage.

## Authentification et rôles

L'API émet ses propres jetons JWT (ASP.NET Core, signature HMAC-SHA256) avec `POST /api/auth/login`. Chaque jeton porte l'identifiant du compte (`sub`), son courriel et son rôle (`role`) : `Utilisateur` ou `Administrateur`, comme sur le site MVC. Le jeton expire après 8 heures (`Jwt:LifetimeMinutes`).

- Toutes les routes exigent un jeton valide, sauf l'inscription, la connexion et la lecture des articles et de l'équipement (`GET /api/articles`, `GET /api/equipment`), publiques pour les pages React `/articles` et `/equipment`. Sans jeton, ou avec un jeton expiré, mal signé ou d'un compte supprimé, la réponse est **401**.
- Les routes `/api/admin/...` et la modification des articles et de l'équipement (`POST`, `PUT`, `DELETE`) sont réservées au rôle `Administrateur`. Un utilisateur reçoit **403**.
- Les refus 401 et 403 sont au format ProblemDetails, avec un message traduit selon `Accept-Language`.
- Le rôle est relu dans le compte à chaque requête : un changement de rôle s'applique tout de suite, sans attendre l'expiration du jeton.

| Routes administrateur | Rôle |
| --- | --- |
| `GET /api/admin/users` | Liste des comptes : rôle, verrouillage, solde de crédits, nombre de rapports |
| `PUT /api/admin/users/{id}/lock` | Verrouille ou déverrouille un compte (`{ "locked": true }`) : connexion refusée et jetons refusés (401) ; un administrateur ne peut pas verrouiller son propre compte |
| `GET /api/admin/transactions`, `GET /api/admin/reports` | Toutes les transactions de crédits et tous les rapports |
| `PUT /api/admin/users/{id}/role` | Change le rôle d'un compte (`{ "role": "Administrateur" }`) ; un administrateur ne peut pas changer son propre rôle |
| `POST`, `PUT`, `DELETE` sur `/api/articles` et `/api/equipment` | Gestion du catalogue (la lecture `GET` est publique, sans jeton) |

L'inscription donne toujours le rôle `Utilisateur`. Le premier administrateur est créé au démarrage seulement s'il est configuré hors du dépôt :

```sh
cd Sleeptrack
dotnet user-secrets set "Seed:AdminEmail" "admin@exemple.com"
dotnet user-secrets set "Seed:AdminPassword" "un-mot-de-passe-solide"
```

Avec Docker, utilisez `SLEEPTRACK_ADMIN_EMAIL` et `SLEEPTRACK_ADMIN_PASSWORD`. Si le compte existe déjà, il reçoit le rôle `Administrateur` sans que son mot de passe change.

Aucun secret n'est dans Git : la clé `Jwt:Key` et le mot de passe administrateur viennent des user-secrets ou des variables d'environnement.

## Mot de passe oublié et suppression du compte

- `POST /api/auth/forgot-password` (`{ "email": "..." }`) répond toujours 202 avec le même message, que l'adresse soit inscrite ou non. Si elle l'est, un courriel contient un lien vers `PasswordReset:ResetUrl?token=...` (page du client React). Le jeton est valable 2 heures et ne sert qu'une fois ; seul le dernier lien demandé fonctionne.
- `POST /api/auth/reset-password` (`{ "token": "...", "newPassword": "..." }`) remplace le mot de passe. Les jetons de connexion émis avant ce changement sont refusés (401).
- Dans MongoDB, seule l'empreinte SHA-256 du jeton est enregistrée (`password_reset_tokens`), avec un index TTL qui efface les jetons expirés.
- `DELETE /api/users/me` (`{ "password": "..." }`) supprime définitivement le compte, ses nuits, habitudes, scores, transactions et solde de crédits, commandes, rapports et leurs PDF, et ses jetons de réinitialisation. Les articles qu'il a écrits restent publiés sans auteur. Si les PDF ne peuvent pas être supprimés, le compte n'est pas supprimé.

Courriels : avec un serveur SMTP (`Email:Smtp:Host`, `Email:Smtp:Username`, `Email:Smtp:Password`, `Email:FromAddress`, par user-secrets ou variables `Email__Smtp__Host`...), ou, sans serveur, écrits en fichiers `.eml` dans `Email:PickupDirectory` (`App_Data/mails` ; `/app/App_Data/mails` dans Docker). Aucun identifiant SMTP n'est dans le dépôt.

## Unicité des données (index MongoDB)

Contrairement à SQL Server avec EF Core, MongoDB ne crée aucune contrainte d'unicité tout seul. La vérification « existe déjà ? » des services ne suffit pas quand deux requêtes identiques arrivent en même temps (double-clic, nouvel envoi du réseau, deux onglets). Au démarrage, l'API crée donc des index uniques, et c'est MongoDB qui refuse le doublon au moment de l'insertion :

| Collection | Index unique | Garantit |
| --- | --- | --- |
| `users` | `ux_users_email` (`Email`) | un seul compte par courriel |
| `sleep_entries` | `ux_sleep_entries_user_date` (`UserId`, `Date`) | une seule nuit par date |
| `habit_entries` | `ux_habit_entries_user_date` (`UserId`, `Date`) | une seule entrée d'habitudes par date |
| `sleep_scores` | `ux_sleep_scores_user_date` (`UserId`, `Date`) | un seul score par date |
| `orders` | `ux_orders_stripe_session` (`StripeSessionId`) | une seule commande par session Stripe |
| `credit_transactions` | `ux_credit_transactions_type_reference` (`Type`, `ReferenceId`, si une référence existe) | une commande n'est créditée qu'une fois, un rapport n'est payé qu'une fois |

La requête refusée reçoit le même 400 traduit qu'un doublon ordinaire. Si une base existante contient déjà des doublons, l'index ne peut pas être créé : l'erreur est écrite dans le journal et l'application démarre sans cette protection. Repartez alors d'une base vide (`docker compose down --volumes`).

## Résumé narratif des rapports (issue #60)

`ReportService` utilise `AiSummaryService` pour compléter un nouveau rapport premium avec un texte
dans la langue de la requête (`Accept-Language` : FR/EN/ES). Le champ `AiSummaryText` est enregistré
dans MongoDB, renvoyé dans le détail du rapport et déjà affiché par le PDF. Un rapport existant
n'est pas envoyé à l'IA lorsqu'on le consulte ou qu'on télécharge son PDF.

L'intégration utilise GroqCloud Chat Completions, avec `openai/gpt-oss-120b` par défaut
(modèle configurable, avec prise en charge du JSON Schema strict).
Elle est désactivée par défaut. Sans activation, sans clé, en cas de délai dépassé, d'erreur de
l'API ou de réponse invalide, le rapport reste disponible avec un texte générique traduit.

L'IA ne reçoit que les scores agrégés, la tendance et les recommandations déjà calculés.
Aucun courriel, identifiant de compte, date de naissance, horaire, note personnelle ou détail
quotidien n'est transmis. Les résultats envoyés restent des données de sommeil : informer les
utilisateurs du traitement externe avant d'activer le service sur de vraies données.

L'IA rédige avec des repères comme `{{AverageTotal}}`. Le serveur exige les repères des scores
principaux et refuse les chiffres bruts, les repères inconnus et les réponses trop longues.
Les scores sont exprimés en points : les pourcentages et les unités de temps accolées aux
repères de score sont refusés pour éviter de présenter un score de durée comme des minutes.
Il remplace ensuite les repères par ses propres valeurs, formatées dans la langue courante.
Le modèle ne recalcule aucun score. Ce contrôle des chiffres ne remplace pas une validation
humaine de la qualité du texte lors du test réel.

Le crédit est validé avant l'appel externe : une période refusée ou un solde insuffisant ne
déclenche pas d'appel Groq. Un échec de l'IA ne consomme aucun crédit supplémentaire.

### Configuration locale

Utiliser une **clé d'API Groq**, créée dans la console GroqCloud, et non un mot de passe
SleepTrack. Ne jamais la mettre dans le code, les tests ou le chat. Le projet utilise le
stockage local .NET `user-secrets`, hors du dépôt.

Depuis `Sleeptrack/`, les paramètres sont :

| Paramètre | Valeur |
| --- | --- |
| `Groq:Enabled` | `true` pour activer l'appel réel |
| `Groq:ApiKey` | Clé d'API, uniquement dans les user-secrets |
| `Groq:Model` | `openai/gpt-oss-120b` par défaut |
| `Groq:TimeoutSeconds` | `15` par défaut, borné entre 1 et 30 secondes |

Dans Visual Studio, ouvrir **Gérer les secrets utilisateur** sur le projet et renseigner les
paramètres dans ce fichier local. Les user-secrets ne sont pas un coffre chiffré de production.

Avec Docker, fournir `SLEEPTRACK_GROQ_ENABLED=true`, `SLEEPTRACK_GROQ_API_KEY` et éventuellement
`SLEEPTRACK_GROQ_MODEL` dans l'environnement d'exécution. Les fichiers `.env` restent hors de
Git et du contexte de construction Docker. Le plan gratuit de Groq impose des quotas : consulter
les limites du compte avant les tests. Une erreur 429 utilise le même texte de secours.
Les contrôles de conservation des données se règlent dans la console du fournisseur ;
ne pas supposer que le plan gratuit garantit à lui seul une absence de conservation.

Les anciennes clés `OpenAI:*` ne sont plus utilisées par l'application. La clé Groq reste
distincte de la clé OpenAI ; ne pas recopier une clé d'un fournisseur dans la configuration de l'autre.

### Vérification

Les tests remplacent Groq par un client fictif, y compris si une clé est configurée localement.
Ils vérifient les langues, le stockage du résumé, les valeurs erronées, les refus, les erreurs HTTP,
les délais dépassés et la conservation du fonctionnement des rapports et des crédits.
Ils n'envoient aucune donnée à Groq et ne génèrent aucun frais.

Pour le test réel après configuration : créer une nuit avec un compte de démonstration, générer
un rapport par `POST /api/reports`, vérifier `aiSummaryText`, puis télécharger son `pdfUrl`.
Commencer avec des données fictives. Le résumé conserve la langue utilisée à sa création.

Documentation du fournisseur : [Chat Completions](https://console.groq.com/docs/api-reference),
[Structured Outputs](https://console.groq.com/docs/structured-outputs),
[quotas](https://console.groq.com/docs/rate-limits) et [données](https://console.groq.com/docs/your-data).

## Assistant d’aide (issue #61)

`GET /api/assistant` donne les limites (longueur maximale, questions par heure).
`POST /api/assistant` accepte uniquement `{ "question": "Comment fonctionne le score ?" }`
(3 à 600 caractères) et répond dans la langue de la requête (FR/EN/ES).

Côté React, `Sleeptrack.Client/src/components/HelpAssistant.jsx` affiche le bouton « Une question ? »
une fois par page : `AppLayout` (espace connecté), `PublicPagesLayout` (articles, équipement…) et l’accueil.
Il passe par `apiFetch` (jeton, langue, 401) et ses libellés sont les clés `Assistant_*` de `/api/texts`.

Le contrôleur passe par `AssistantService`, puis `IAssistantDocumentationRepository`.
Ce repository fournit les rubriques publiques traduites dans les ressources du site,
relues à partir des règles de calcul et des fonctionnalités existantes. Il ne lit
aucune collection MongoDB. L’IA Groq choisit les rubriques pertinentes dans une liste
fermée ; le serveur répond avec leur contenu, sans reprendre de texte libre du modèle.
Sans clé Groq (`Groq:Enabled` à false, développement ou démonstration), `AssistantKeywordMatcher`
choisit les rubriques par mots-clés FR/EN/ES : l’assistant répond quand même, sans IA.
Une question hors sujet ou médicale reçoit une réponse de cadrage, jamais un diagnostic.

La question et la documentation sont envoyées au fournisseur avec la même configuration
`Groq:*` que les résumés. Aucune clé n’est transmise au navigateur. Aucun profil,
résultat, solde ou historique de conversation n’est lu ni envoyé. Le texte saisi par
l’utilisateur est lui-même transmis : la fenêtre l’indique et demande de ne pas
saisir d’informations personnelles ou médicales. Les questions ne sont pas journalisées.

`Assistant:QuestionsPerHour` vaut 10 par défaut (entre 1 et 100). `AssistantQuestionLimiter`
limite les questions par identifiant de compte authentifié, ou par IP pour les visiteurs ;
une question invalide (400) ne compte pas. Les visiteurs d’une même IP partagent leur limite.
Derrière un proxy inverse, ajouter son adresse à `ForwardedHeaders:KnownProxies` pour que l’API
voie l’adresse réelle de chaque visiteur (les en-têtes `X-Forwarded-For` des autres sources sont ignorés). Les compteurs
restent en mémoire dans l’instance API et repartent à zéro à son redémarrage ;
un déploiement à plusieurs instances demanderait un compteur partagé.
Une limite atteinte renvoie 429 avec `Retry-After` et un message traduit. Un service
Groq indisponible renvoie 503. Aucune question ne consomme de crédit SleepTrack.

Vérification : ouvrir le dialogue, poser une question sur les scores ou les crédits,
changer la langue, fermer avec Échap, puis vérifier le retour du focus au bouton.
Les tests automatisés remplacent aussi ce client Groq par une IA fictive et couvrent
les erreurs, les données absentes du payload et l’isolation des limites entre comptes.

## Achat de crédits (Stripe, mode test)

Mêmes règles que le site MVC : 30 crédits pour 10 $ US, ajoutés seulement quand Stripe confirme le paiement.

1. `POST /api/orders/checkout` crée une commande `Pending` et renvoie `checkoutUrl`, la page de paiement Stripe vers laquelle le client React redirige l'utilisateur. Sans clé Stripe configurée, la réponse est 503 avec un message traduit.
2. Stripe appelle `POST /api/stripe/webhook` (sans jeton, signature `Stripe-Signature` vérifiée). Un paiement confirmé ajoute d'abord les crédits, puis passe la commande à `Paid` avec `TryMarkPaidAsync`, une mise à jour atomique filtrée sur `Status ≠ Paid`.
3. Un webhook rejoué, même au même moment, ne double jamais les crédits : l'index unique des transactions (`Type`, `ReferenceId`) refuse un deuxième achat pour la même commande. Si l'ajout des crédits échoue, la commande reste `Pending` et le webhook répond 500 : Stripe renvoie l'événement et le client est crédité au nouvel essai, sans perte.
4. Une session expirée passe la commande à `Failed`. `POST /api/orders/{id}/cancel` annule une commande encore en attente.

Configuration, hors du dépôt :

```sh
cd Sleeptrack
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
stripe listen --forward-to http://localhost:5255/api/stripe/webhook
```

Avec Docker : `SLEEPTRACK_STRIPE_SECRET_KEY` et `SLEEPTRACK_STRIPE_WEBHOOK_SECRET`. Les pages de retour du client React se règlent avec `Stripe:SuccessUrl` et `Stripe:CancelUrl`.

## Configuration de production (Stripe, SMTP)

Sur le site déployé, les clés Stripe, le secret du webhook et les identifiants SMTP viennent d'un fichier `.env` placé à côté de `docker-compose.yml` sur le serveur (modèle sans valeurs : `.env.example`, `.env` est ignoré par Git). La marche à suivre complète, y compris la création de l'endpoint `/api/stripe/webhook` dans le tableau de bord Stripe, est dans [Documentation/configuration-production.md](Documentation/configuration-production.md).

Au démarrage, l'API signale dans son journal chaque réglage manquant (`Configuration : ...`), sans afficher de valeur.

## Tests

```sh
dotnet test Sleeptrack.Tests/Sleeptrack.Tests.csproj
```

Les tests d'intégration démarrent l'API en mémoire (`WebApplicationFactory`) et remplacent les repositories MongoDB par des versions en mémoire, avec les mêmes règles d'unicité ; Stripe est remplacé par une fausse passerelle.

Les tests des repositories MongoDB (`Sleeptrack.Tests/Mongo`, catégorie `MongoDB`) tournent sur un vrai MongoDB 8 lancé par Testcontainers : Docker Desktop doit être démarré. Ils vérifient les index uniques, `TryMarkPaidAsync` appelé en même temps, le solde de crédits sans double débit, l'administration et l'export. Sans Docker, lancez les autres tests seulement :

```sh
dotnet test Sleeptrack.Tests/Sleeptrack.Tests.csproj --filter "Category!=MongoDB"
```

## Lancer en développement sans Docker

L’application lit sa chaîne MongoDB dans `ConnectionStrings:Mongo` (variable d’environnement : `ConnectionStrings__Mongo` ; l’ancien nom `ConnectionStrings:MongoDb` reste accepté) et le nom de la base dans `Mongo:Database` (`SleepTrack` par défaut). Par défaut, elle se connecte à `mongodb://localhost:27017/`. En mode Development, OpenAPI et Swagger UI sont activés.

## Client React (Sleeptrack.Client)

Le client couvre l'accueil animé, la connexion et la double authentification,
l'inscription, les articles et l'équipement publics, puis les nuits, habitudes,
rapports, crédits, commandes et profil de l'espace connecté. L'administration
conserve ses pages utilisateurs, articles et matériel ; transactions et rapports
sont aussi accessibles depuis la navigation admin.

L'organisation des dossiers, les conventions et les commandes de développement
sont décrites dans [Sleeptrack.Client/README.md](Sleeptrack.Client/README.md).

```sh
cd Sleeptrack.Client
npm ci
npm run dev      # http://localhost:5173 ; API sur http://localhost:5255
npm test
npm run build
```

En développement, Vite transmet `/api` et `/hubs` à l'API ; autre destination :
`SLEEPTRACK_API`. Les textes FR/EN/ES viennent de `/api/texts`. Les calculs de
score, les rôles et les crédits sont contrôlés par le serveur. SignalR actualise
le tableau de bord avec les résultats de l'utilisateur connecté.
