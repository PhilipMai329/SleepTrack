# Backend SleepTrack

API REST de SleepTrack, utilisée par le client React (`Sleeptrack.Client`). Ce document couvre le projet `Sleeptrack/` : installation, configuration, organisation du code et rôle de chaque fichier.

## Sommaire

1. [Technologies](#technologies)
2. [Installer et lancer le backend](#installer-et-lancer-le-backend)
3. [Configuration](#configuration)
4. [Lancer avec Docker Compose](#lancer-avec-docker-compose)
5. [Tests](#tests)
6. [Architecture](#architecture)
7. [Fichiers, dossier par dossier](#fichiers-dossier-par-dossier)

## Technologies

| Rôle | Outil |
| --- | --- |
| Framework | ASP.NET Core Web API, .NET 10 |
| Base de données | MongoDB 8 avec MongoDB.Driver |
| Authentification | Jetons JWT (Bearer), double authentification TOTP, connexion avec Google |
| Mots de passe | BCrypt |
| Temps réel | SignalR (`/hubs/score`, `/hubs/chat`) |
| Paiement | Stripe Checkout (mode test) |
| Courriels | MailKit (SMTP, ou fichiers `.eml` en développement) |
| PDF | QuestPDF |
| IA (facultatif) | Groq : résumé des rapports et assistant d'aide |
| Documentation de l'API | Swagger (Swashbuckle) |
| Données de démonstration | Bogus |
| Tests | xUnit, WebApplicationFactory, Testcontainers (MongoDB) |

## Installer et lancer le backend

### Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) pour MongoDB (et pour les tests MongoDB)
- Visual Studio 2022+ ou `dotnet` en ligne de commande

### 1. Démarrer MongoDB

La première fois, on crée le conteneur :

```
docker run -d --name mongo -p 27017:27017 mongo:8
```

Les fois suivantes, il suffit de le redémarrer :

```
docker start mongo
```

L'API se connecte par défaut à `mongodb://localhost:27017/`, base `SleepTrack`.

### 2. Configurer la clé JWT (une seule fois)

Les secrets ne sont jamais dans le dépôt. En développement, ils vont dans les user-secrets :

```
cd Sleeptrack
dotnet user-secrets set "Jwt:Key" "une-cle-aleatoire-d-au-moins-32-caracteres"
```

Sans clé, l'API en génère une temporaire au démarrage (avec un avertissement) : il faut alors se reconnecter après chaque redémarrage.

Les autres secrets (Stripe, SMTP, Google, Groq) sont facultatifs en développement. Voir [Configuration](#configuration).

### 3. Lancer l'API

```
cd Sleeptrack
dotnet run --launch-profile http
```

Dans Visual Studio : profil **http**. L'API écoute sur `http://localhost:5255`, en environnement `Development`.

Au démarrage, l'API :

1. affiche un avertissement pour chaque réglage de production manquant ;
2. crée les index MongoDB ;
3. en `Development`, ajoute les données et les comptes de démonstration (base vide seulement) ;
4. crée le compte administrateur configuré dans `Seed:AdminEmail` / `Seed:AdminPassword`, s'il y en a un.

MongoDB doit donc tourner **avant** de lancer l'API.

### 4. Essayer l'API

- Swagger : <http://localhost:5255/swagger>. On se connecte avec `POST /api/auth/login`, puis on colle le jeton dans **Authorize**.
- Le fichier `Sleeptrack/Sleeptrack.http` contient des requêtes prêtes à lancer depuis Visual Studio.
- Le client React (`npm run dev` dans `Sleeptrack.Client`) redirige `/api` et `/hubs` vers `http://localhost:5255`.

### Comptes de démonstration

Créés seulement en `Development` (ou avec `Seed:Enabled=true`) dans une base vide :

| Courriel | Mot de passe | Contenu |
| --- | --- | --- |
| `admin@sleeptrack.test` | `Admin123!` | Administrateur |
| `test@sleeptrack.test` | `Test123!` | 14 nuits, une commande payée, un rapport |
| `marie@sleeptrack.test` | `Marie123!` | 7 nuits, une commande en attente |
| `demo@sleeptrack.test` | `Demo1234!` | Compte de démonstration |
| `julie.tremblay@sleeptrack.test`, etc. | `Mock123!` | Comptes fictifs avec des nuits |

Pour repartir de zéro : supprimer la base `SleepTrack` (ou le conteneur `mongo`) et relancer l'API.

## Configuration

Les réglages viennent, par ordre de priorité, des variables d'environnement, des user-secrets (en développement) puis de `appsettings.json`. Dans une variable d'environnement, `__` remplace `:` (ex. `Stripe__SecretKey`).

| Clé | Rôle | Par défaut |
| --- | --- | --- |
| `ConnectionStrings:Mongo` | Chaîne de connexion MongoDB | `mongodb://localhost:27017/` |
| `Mongo:Database` | Nom de la base | `SleepTrack` |
| `Jwt:Key` | Clé de signature des jetons (32 caractères ou plus) | clé temporaire |
| `Jwt:LifetimeMinutes` | Durée de vie d'un jeton | `480` |
| `Seed:Enabled` | Données de démonstration | `true` en `Development` seulement |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Premier administrateur | aucun |
| `Stripe:SecretKey`, `Stripe:WebhookSecret` | Paiement des crédits | aucun (achat indisponible, 503) |
| `Stripe:SuccessUrl`, `Stripe:CancelUrl` | Pages de retour du client React | `http://localhost:5173/credits?...` |
| `Email:FromAddress`, `Email:Smtp:*` | Envoi des courriels par SMTP | aucun |
| `Email:PickupDirectory` | Dossier des `.eml` quand il n'y a pas de SMTP | `App_Data/mails` |
| `PasswordReset:ResetUrl` | Page React du lien « mot de passe oublié » | `http://localhost:5173/reinitialiser-mot-de-passe` |
| `PasswordReset:TokenLifetimeHours` | Validité du lien | `2` |
| `Reports:PdfDirectory` | Dossier des PDF générés | `App_Data/reports` |
| `Google:ClientId` | Connexion avec Google | aucun (bouton masqué) |
| `Groq:Enabled`, `Groq:ApiKey`, `Groq:Model` | Résumé IA et assistant | désactivé |
| `Assistant:QuestionsPerHour` | Limite de questions à l'assistant | `10` |
| `Swagger:Enabled` | Swagger hors développement | `false` |
| `ForwardedHeaders:KnownProxies` | Proxys de confiance (adresse réelle des visiteurs) | aucun |

Exemple pour Stripe en local :

```
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
stripe listen --forward-to http://localhost:5255/api/stripe/webhook
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
```

Le détail de la mise en production est dans [configuration-production.md](configuration-production.md).

## Lancer avec Docker Compose

À la racine du dépôt :

```
copy .env.example .env
docker compose up -d --build
```

`docker-compose.yml` lance MongoDB et l'API (environnement `Production`, port 8080). Les valeurs viennent de `.env`, qui n'est pas suivi par Git. Swagger : <http://localhost:8080/swagger>.

En `Production`, le compte `admin@sleeptrack.test` n'est pas créé : il faut remplir `SLEEPTRACK_ADMIN_EMAIL` et `SLEEPTRACK_ADMIN_PASSWORD`.

## Tests

Depuis la racine du dépôt :

```
dotnet test --filter "Category!=MongoDB"
dotnet test --filter "Category=MongoDB"
```

- La première commande lance les tests de l'API : la vraie application démarre en mémoire et seuls les repositories sont remplacés par des versions en mémoire. Elle ne demande ni MongoDB ni réseau.
- La seconde teste les repositories sur un vrai MongoDB lancé par Testcontainers. Docker Desktop doit tourner.

## Architecture

### Trajet d'une requête

```
Requête HTTP
  → Controller    lit la requête et l'utilisateur du jeton, appelle un service
  → Service       applique les règles métier, renvoie un résultat
  → Repository    seule couche qui accède à MongoDB
  → MongoDB
```

- Les **contrôleurs** ne contiennent aucune règle et n'accèdent jamais à la base.
- Les **services** reçoivent l'identifiant de l'utilisateur connecté et ne lisent ou ne modifient que ses données. Une ressource d'un autre utilisateur est traitée comme inexistante (404).
- Les **repositories** sont les seules classes qui utilisent le pilote MongoDB. Chacun a une interface, ce qui permet aux tests de les remplacer.
- Les **DTO** définissent ce qui entre et sort en JSON ; les **modèles** sont les documents MongoDB. Le dossier **Mapping** convertit les uns en les autres.

### Règles communes

- **Authentification** : toute route exige un jeton valide, sauf celles marquées `[AllowAnonymous]`. À chaque requête, le compte est relu : un compte supprimé, verrouillé ou dont le mot de passe a changé est refusé (401), et le rôle vient de la base.
- **Rôles** : `Utilisateur` et `Administrateur`. Les routes d'administration renvoient 403 aux utilisateurs.
- **Erreurs** : réponses ProblemDetails. 400 pour la validation, 401, 402 (crédits insuffisants), 403, 404, 503 (service externe non configuré).
- **Traductions** : tous les textes viennent de `Resources/SharedResource*.resx` (FR par défaut, EN, ES), selon l'en-tête `Accept-Language`. Les services renvoient des clés ; les contrôleurs les traduisent.
- **Pagination** : `?page=1&pageSize=20` (1 à 100), réponse `{ items, page, pageSize, totalCount }`. Le filtre, le tri et la pagination sont faits par MongoDB.
- **Unicité et concurrence** : MongoDB n'a pas de contraintes comme SQL. Les règles « un seul » (un courriel par compte, une nuit par date, une amitié par paire…) sont garanties par des **index uniques**. Les opérations sensibles (débit de crédits, paiement, acceptation d'une demande d'ami) sont des mises à jour atomiques avec condition.
- **Temps réel** : chaque connexion SignalR rejoint le groupe de son utilisateur. Le jeton passe dans `?access_token=`, accepté seulement pour `/hubs`.

## Fichiers, dossier par dossier

### Racine du projet `Sleeptrack/`

| Fichier | Rôle |
| --- | --- |
| `Program.cs` | Point d'entrée : appelle les enregistrements de `Startup/`, lance les tâches de démarrage puis le pipeline HTTP (Swagger, localisation, authentification, contrôleurs, hubs). |
| `Sleeptrack.csproj` | Projet .NET 10 et paquets NuGet. |
| `appsettings.json` | Réglages par défaut, sans aucun secret. |
| `Properties/launchSettings.json` | Profils de lancement : `http` (port 5255) et `https` (port 7102). |
| `Sleeptrack.http` | Requêtes d'essai pour Visual Studio. |

### `Startup/`

Configuration de l'application, découpée par rôle.

| Fichier | Rôle |
| --- | --- |
| `DataRegistration.cs` | Client MongoDB, `MongoDbContext`, tous les repositories, la liste des repositories qui créent des index, et les seeders. |
| `ServiceRegistration.cs` | Tous les services métier, leurs réglages (Stripe, courriels, Google, Groq…), SignalR et les clients HTTP de Groq. |
| `AuthenticationRegistration.cs` | Jetons JWT : clé, validation, lecture du jeton des hubs, relecture du compte à chaque requête, réponses 401 et 403 traduites. Autorisation par défaut (jeton obligatoire). |
| `ApiRegistration.cs` | Contrôleurs, énumérations en texte dans le JSON, messages de validation traduits, langues FR/EN/ES et Swagger. |
| `StartupTasks.cs` | Au démarrage : avertissements de configuration, index MongoDB, données de démonstration et premier administrateur. |

### `Controllers/`

Un contrôleur par ressource, tous sous `/api`.

| Fichier | Routes | Rôle |
| --- | --- | --- |
| `ApiControllerBase.cs` | — | Base des contrôleurs : jeton obligatoire, `CurrentUserId` (lu dans le jeton), traduction des messages et conversion d'un `ServiceResult` en 200, 400 ou 404. |
| `AuthApiController.cs` | `/api/auth/...` | Inscription, connexion (et étape de double authentification), connexion avec Google, mot de passe oublié et réinitialisation. Routes publiques. |
| `UserApiController.cs` | `/api/users/me...` | Profil, fin du profil après Google, changement de mot de passe, export JSON ou CSV, suppression du compte. |
| `TwoFactorApiController.cs` | `/api/users/me/2fa...` | État, activation, codes de récupération et désactivation de la double authentification. |
| `SleepEntryApiController.cs` | `/api/sleep-entries` | Nuits de sommeil (liste paginée, détail, création, modification, suppression). |
| `HabitEntryApiController.cs` | `/api/habit-entries` | Journées d'habitudes, mêmes opérations. |
| `SleepScoreApiController.cs` | `/api/scores...` | Scores (liste, dernier, d'une date), résumé du tableau de bord et nuits des graphiques. Lecture seule. |
| `ReportApiController.cs` | `/api/reports...` | Rapports premium : liste, détail, génération (1 crédit), PDF et envoi par courriel. |
| `CreditTransactionApiController.cs` | `/api/credits` | Solde et historique des crédits. |
| `OrderApiController.cs` | `/api/orders...` | Offre de crédits, paiement Stripe, commandes et annulation. |
| `StripeWebhookApiController.cs` | `/api/stripe/webhook` | Confirmation des paiements par Stripe (signature vérifiée). |
| `FriendApiController.cs` | `/api/friends...` | Amis et demandes d'amis. |
| `MessageApiController.cs` | `/api/messages...` | Messagerie entre amis et nombre de messages non lus. |
| `ArticleApiController.cs` | `/api/articles...`, `/api/admin/articles` | Articles : lecture publique, gestion par les administrateurs. |
| `EquipmentApiController.cs` | `/api/equipment...`, `/api/admin/equipment` | Équipement : lecture publique, gestion par les administrateurs. |
| `AdminUserApiController.cs` | `/api/admin/users...`, `/api/admin/transactions`, `/api/admin/reports` | Administration : comptes, rôle, verrouillage, transactions et rapports de tous les utilisateurs. |
| `AssistantApiController.cs` | `/api/assistant` | Assistant d'aide : réglages et questions (limite par heure). Public. |
| `TextApiController.cs` | `/api/texts` | Tous les textes de l'interface React dans la langue demandée. Public. |

### `Hubs/`

| Fichier | Rôle |
| --- | --- |
| `ScoreHub.cs` | Hub `/hubs/score` : met à jour le tableau de bord quand un score est recalculé. |
| `IScoreHubClient.cs` | Événement envoyé au navigateur : `ScoreUpdated`. |
| `ChatHub.cs` | Hub `/hubs/chat` : messagerie en temps réel. |
| `IChatHubClient.cs` | Événement envoyé au navigateur : `MessageReceived`. |

### `Dtos/`

Formes des données échangées en JSON. Les messages des attributs de validation sont des clés de traduction.

| Fichier | Contenu |
| --- | --- |
| `AuthDtos.cs` | Profil modifiable, inscription, connexion et réponse avec le jeton. |
| `GoogleDtos.cs` | Connexion avec Google, configuration du bouton, fin du profil. |
| `TwoFactorDtos.cs` | État, activation, codes de récupération et étape 2 de la connexion. |
| `PasswordResetDtos.cs` | Mot de passe oublié, réinitialisation, changement de mot de passe, suppression du compte et `MessageDto` (réponse avec un simple message). |
| `PasswordPolicyAttribute.cs` | Validation : majuscule, minuscule, chiffre et symbole dans les mots de passe. |
| `UserDto.cs` | Profil renvoyé (sans mot de passe). |
| `SleepEntryDto.cs`, `SleepEntryInputDto.cs` | Nuit renvoyée et nuit envoyée. |
| `HabitEntryDto.cs`, `HabitEntryInputDto.cs` | Journée d'habitudes renvoyée et envoyée. |
| `SleepScoreDto.cs` | Score d'une nuit, dernier score et résumé du tableau de bord. |
| `NightPointDto.cs` | Une nuit dans les graphiques du tableau de bord. |
| `MascotDto.cs` | État de la mascotte et réglages de son dessin. |
| `GenerateReportInputDto.cs` | Période d'un nouveau rapport. |
| `ReportDto.cs` | Rapport dans la liste, détail et recommandations. |
| `ReportScoresDto.cs` | Scores, tendance et nuits d'un rapport (aussi le format enregistré dans le rapport). |
| `CreditTransactionDto.cs` | Transaction de crédits, solde et historique. |
| `CheckoutDto.cs` | Offre de crédits et page de paiement Stripe. |
| `OrderDto.cs` | Commande de crédits. |
| `FriendDtos.cs` | Demande d'ami, ami, demande en attente et filtre reçues / envoyées. |
| `MessageDtos.cs` | Message à envoyer, message renvoyé et nombre de non lus. |
| `ArticleDto.cs` | Article. |
| `EquipmentDto.cs` | Équipement. |
| `AdminUserDto.cs` | Comptes, rôle, verrouillage, transactions et rapports vus par l'administration. |
| `AssistantDtos.cs` | Question, réponse et réglages de l'assistant. |
| `PageQueryDto.cs` | Paramètres de pagination et filtres de chaque liste. |
| `PagedResultDto.cs` | Une page d'une liste. |

### `Mapping/`

Conversions écrites à la main entre modèles et DTO : `ToDto` (modèle → réponse), `ToModel` (requête → nouveau document) et `ApplyTo` (modification, en gardant l'identifiant, le propriétaire et la date de création).

| Fichier | Rôle |
| --- | --- |
| `UserMapping.cs` | Comptes : profil (jamais le mot de passe) et vue de l'administration. |
| `SleepEntryMapping.cs` | Nuits (heures locales, sans fuseau). |
| `HabitEntryMapping.cs` | Habitudes. |
| `SleepScoreMapping.cs` | Scores, avec la mascotte. |
| `ReportMapping.cs` | Rapports et adresse du PDF. |
| `CreditTransactionMapping.cs` | Transactions de crédits. |
| `OrderMapping.cs` | Commandes. |
| `FriendshipMapping.cs` | Amitiés vues par l'utilisateur (l'autre compte et son courriel). |
| `MessageMapping.cs` | Messages. |
| `ArticleMapping.cs` | Articles. |
| `EquipmentMapping.cs` | Équipement. |
| `PagedResultMapping.cs` | Page du repository → page de l'API. |

### `Models/`

Documents MongoDB. Les identifiants sont des ObjectId, manipulés en texte. Les liens entre documents sont des identifiants (`UserId`, etc.).

| Fichier | Collection / rôle |
| --- | --- |
| `User.cs` | `users` : courriel, mot de passe haché, rôle, verrouillage, essais de connexion, double authentification, empreinte de sécurité, profil. |
| `Roles.cs` | Noms des rôles. |
| `TwoFactorSettings.cs` | Double authentification d'un compte (clés, codes de récupération et appareils de confiance hachés). |
| `PasswordResetToken.cs` | `password_reset_tokens` : empreinte du jeton et expiration (supprimé automatiquement). |
| `SleepEntry.cs` | `sleep_entries` : une nuit. |
| `HabitEntry.cs` | `habit_entries` : une journée d'habitudes. |
| `SleepScore.cs` | `sleep_scores` : score d'une nuit et score d'habitudes. |
| `Report.cs` | `reports` : rapport premium, contenu figé en JSON. |
| `CreditBalance.cs` | `credit_balances` : solde d'un utilisateur, modifié de façon atomique. |
| `CreditTransaction.cs`, `CreditTransactionType.cs` | `credit_transactions` : historique des crédits (bienvenue, achat, dépense). |
| `Order.cs`, `OrderStatus.cs` | `orders` : commande Stripe (en attente, payée, échouée). |
| `Friendship.cs`, `FriendshipStatus.cs`, `FriendRequestDirection.cs` | `friendships` : demande ou amitié entre deux comptes. |
| `Message.cs`, `MessageDirection.cs` | `messages` : message privé entre amis. |
| `Article.cs`, `ArticleType.cs` | `articles` : articles de conseils. |
| `Equipment.cs`, `EquipmentCategory.cs` | `equipments` : boutique d'équipement. |
| `UserDataExport.cs` | Contenu de l'export des données (sans mot de passe ni rôle). |

### `Repositories/`

Seule couche qui accède à MongoDB. Chaque entité a un dossier avec son interface et son implémentation.

#### Fichiers de base

| Fichier | Rôle |
| --- | --- |
| `IRepository.cs` | Opérations de base : lire, ajouter, modifier, supprimer. |
| `MongoRepository.cs` | Implémentation MongoDB de ces opérations ; transforme les doublons refusés en `DuplicateKeyException` ; crée les index. |
| `IIndexedRepository.cs` | Repository qui crée ses index au démarrage. |
| `DuplicateKeyException.cs` | Doublon refusé par un index unique. |
| `PageRequest.cs` | Page demandée, page renvoyée (`PagedList`) et bornes d'un jour. |
| `MongoPaging.cs` | Pagination et recherche « contient » faites par MongoDB. |

#### Un dossier par entité

| Dossier | Fichiers | Rôle et index |
| --- | --- | --- |
| `User/` | `IUserRepository.cs`, `UserRepository.cs` | Comptes : recherche par courriel, courriels par identifiants, rôle, mot de passe, essais de connexion, double authentification. Index unique sur le courriel. |
| `SleepEntry/` | `ISleepEntryRepository.cs`, `SleepEntryRepository.cs` | Nuits. Index unique (utilisateur, date). |
| `HabitEntry/` | `IHabitEntryRepository.cs`, `HabitEntryRepository.cs` | Habitudes. Index unique (utilisateur, date). |
| `SleepScore/` | `ISleepScoreRepository.cs`, `SleepScoreRepository.cs` | Scores. Index unique (utilisateur, date). |
| `Report/` | `IReportRepository.cs`, `ReportRepository.cs`, `ReportFilters.cs` | Rapports et leurs filtres. |
| `Report/` | `IReportFileRepository.cs`, `ReportFileRepository.cs` | PDF des rapports sur disque (hors du dossier public). |
| `CreditTransaction/` | `ICreditTransactionRepository.cs`, `CreditTransactionRepository.cs`, `CreditTransactionFilters.cs` | Solde et historique. Le solde est débité par une seule opération qui vérifie qu'il suffit. Index unique (type, référence) : un achat n'est crédité qu'une fois. |
| `Order/` | `IOrderRepository.cs`, `OrderRepository.cs` | Commandes. Passage à « payée » atomique. Index unique sur la session Stripe. |
| `Friendship/` | `IFriendshipRepository.cs`, `FriendshipRepository.cs` | Amitiés : listes, acceptation atomique par le destinataire, suppressions. Index unique sur la paire de comptes, dans les deux sens. |
| `Message/` | `IMessageRepository.cs`, `MessageRepository.cs` | Messages : historique d'une conversation, messages lus, non lus. Index (conversation, date). |
| `PasswordReset/` | `IPasswordResetTokenRepository.cs`, `PasswordResetTokenRepository.cs` | Jetons de réinitialisation, utilisables une seule fois. Index unique sur l'empreinte et index d'expiration automatique. |
| `Account/` | `IAccountRepository.cs`, `AccountRepository.cs` | Suppression d'un compte et de toutes ses données. |
| `UserData/` | `IUserDataRepository.cs`, `UserDataRepository.cs` | Lecture de toutes les données d'un utilisateur pour l'export. |
| `AdminUser/` | `IAdminUserRepository.cs`, `AdminUserRepository.cs`, `UserSearch.cs` | Requêtes de l'administration sur tous les comptes, transactions et rapports. |
| `Article/` | `IArticleRepository.cs`, `ArticleRepository.cs`, `ArticleSearch.cs` | Articles : recherche, lien unique (slug), articles programmés. |
| `Equipment/` | `IEquipmentRepository.cs`, `EquipmentRepository.cs` | Équipement. |
| `Assistant/` | `IAssistantDocumentationRepository.cs`, `AssistantDocumentationRepository.cs` | Rubriques de documentation de l'assistant, tirées des traductions. |

### `Services/`

Règles métier. Un dossier par domaine, avec l'interface (`I...Service`) et l'implémentation.

#### Fichiers de base

| Fichier | Rôle |
| --- | --- |
| `ServiceResult.cs` | Résultat d'une opération : `Ok`, `NotFound` ou `Invalid` avec des erreurs (champ + clé de traduction). |
| `ICrudService.cs`, `CrudService.cs` | Déroulement CRUD commun (conversion puis repository), utilisé par l'équipement et les articles. |

#### Comptes et sécurité

| Fichier | Rôle |
| --- | --- |
| `User/IUserService.cs`, `User/UserService.cs` | Inscription (10 crédits offerts), connexion (blocage temporaire après 5 échecs), connexion avec Google, profil, changement de mot de passe, rôle relu à chaque requête. |
| `User/LoginResult.cs` | Résultat d'une connexion (réussie, refusée, bloquée, code demandé, expirée). |
| `Auth/PasswordHasher.cs` | Hachage et vérification BCrypt. |
| `Auth/ITokenService.cs`, `Auth/JwtTokenService.cs` | Création des jetons JWT. |
| `Auth/JwtOptions.cs` | Émetteur, audience, durée et clé des jetons. |
| `Auth/SleeptrackClaims.cs` | Noms des claims ajoutés au jeton (rôle, empreinte de sécurité). |
| `Auth/IGoogleTokenValidator.cs`, `Auth/GoogleTokenValidator.cs` | Vérification des jetons d'identité Google. |
| `Auth/GoogleAuthOptions.cs` | Identifiant client Google. |
| `TwoFactor/ITwoFactorService.cs`, `TwoFactor/TwoFactorService.cs` | Activation, désactivation, codes de récupération, appareils de confiance et étape 2 de la connexion. |
| `TwoFactor/Totp.cs` | Calcul et vérification des codes à 6 chiffres. |
| `PasswordReset/IPasswordResetService.cs`, `PasswordReset/PasswordResetService.cs` | Envoi du lien, vérification et réinitialisation. Même réponse que l'adresse existe ou non. |
| `PasswordReset/PasswordResetOptions.cs` | Page React du lien et durée de validité. |
| `Account/IAccountService.cs`, `Account/AccountService.cs` | Suppression du compte (mot de passe demandé, PDF supprimés d'abord). |
| `UserData/IUserDataExportService.cs`, `UserData/UserDataExportService.cs` | Export JSON ou ZIP de fichiers CSV. |
| `Admin/IAdminUserService.cs`, `Admin/AdminUserService.cs` | Administration : listes, changement de rôle et verrouillage (jamais sur son propre compte). |

#### Sommeil et scores

| Fichier | Rôle |
| --- | --- |
| `SleepEntry/ISleepEntryService.cs`, `SleepEntry/SleepEntryService.cs` | Nuits : une par date, le réveil suit le coucher, score recalculé à chaque écriture. |
| `HabitEntry/IHabitEntryService.cs`, `HabitEntry/HabitEntryService.cs` | Habitudes : une journée par date, score recalculé. |
| `Scoring/ScoringService.cs` | Calcul du score de sommeil sur 100 : durée (40), qualité (30), régularité (30). |
| `Scoring/HabitScoreService.cs` | Score d'habitudes sur 100 : caféine, alcool, écrans, exercice, stress. |
| `Scoring/MascotService.cs` | État de la mascotte selon le score. |
| `Scoring/IScoreNotifier.cs`, `Scoring/SignalRScoreNotifier.cs` | Envoi du nouveau score aux tableaux de bord ouverts. |
| `SleepScore/ISleepScoreService.cs`, `SleepScore/SleepScoreService.cs` | Lecture des scores, résumé du tableau de bord (7, 30 ou 90 jours) et nuits des graphiques. |

#### Rapports, crédits et paiement

| Fichier | Rôle |
| --- | --- |
| `Report/IReportService.cs`, `Report/ReportService.cs` | Génération d'un rapport premium : période, solde, moyennes, tendance, recommandations, débit d'un crédit (le rapport est supprimé si le débit échoue). |
| `Report/ReportPdfService.cs` | PDF d'un rapport avec QuestPDF, dans la langue demandée, gardé sur disque. |
| `Report/IReportEmailService.cs`, `Report/ReportEmailService.cs` | Envoi du PDF à l'adresse du compte. |
| `AiSummary/AiSummaryService.cs` | Résumé narratif d'un rapport, vérifié avant d'être gardé ; texte de secours sinon. |
| `AiSummary/IAiSummaryClient.cs`, `AiSummary/GroqSummaryClient.cs` | Appel à Groq pour ce résumé. |
| `AiSummary/AiSummaryInput.cs` | Données envoyées à Groq (moyennes seulement, aucune donnée personnelle). |
| `AiSummary/GroqOptions.cs` | Réglages de Groq. |
| `CreditTransaction/ICreditTransactionService.cs`, `CreditTransaction/CreditTransactionService.cs` | Solde, historique, crédits de bienvenue, achat et dépense. |
| `Order/IOrderService.cs`, `Order/OrderService.cs` | Achat de 30 crédits pour 10 $ : commande, session Stripe, webhook (crédits ajoutés avant de marquer la commande payée), annulation. |
| `Payment/IPaymentGateway.cs`, `Payment/StripePaymentGateway.cs` | Seule classe qui utilise Stripe : session de paiement et lecture des webhooks signés. |
| `Payment/StripeOptions.cs` | Clés et pages de retour de Stripe. |

#### Amis et messagerie

| Fichier | Rôle |
| --- | --- |
| `Friend/IFriendService.cs`, `Friend/FriendService.cs` | Demande par courriel (même réponse si l'adresse n'existe pas), acceptation ou refus par le destinataire, retrait. |
| `Message/IMessageService.cs`, `Message/MessageService.cs` | Historique, envoi seulement à un ami accepté, messages lus, non lus. |
| `Message/IMessageNotifier.cs`, `Message/SignalRMessageNotifier.cs` | Envoi d'un nouveau message au destinataire et aux autres onglets de l'expéditeur. |

#### Contenu, assistant et divers

| Fichier | Rôle |
| --- | --- |
| `Article/IArticleService.cs`, `Article/ArticleService.cs` | Articles publiés et programmés, lien (slug) tiré du titre. |
| `Equipment/IEquipmentService.cs`, `Equipment/EquipmentService.cs` | Équipement. |
| `Assistant/AssistantService.cs` | Répond seulement avec la documentation publique traduite. |
| `Assistant/IAssistantClient.cs`, `Assistant/GroqAssistantClient.cs` | Choix des rubriques par Groq. |
| `Assistant/AssistantKeywordMatcher.cs` | Choix des rubriques par mots-clés quand Groq n'est pas configuré. |
| `Assistant/AssistantQuestionLimiter.cs` | Limite de questions par heure, par compte ou par adresse IP. |
| `Text/ITextService.cs`, `Text/TextService.cs` | Tous les textes de l'interface dans la langue de la requête. |
| `Email/IEmailService.cs`, `Email/MailKitEmailService.cs` | Envoi des courriels par SMTP, ou en fichiers `.eml` sans serveur SMTP. |
| `Email/EmailOptions.cs` | Réglages des courriels et du serveur SMTP. |
| `Configuration/ProductionConfigurationCheck.cs` | Liste des réglages manquants pour le site déployé (sans afficher de valeur). |

### `Data/`

| Fichier | Rôle |
| --- | --- |
| `MongoDbContext.cs` | Donne accès à chaque collection MongoDB. |
| `MongoIndexInitializer.cs` | Crée au démarrage les index de tous les repositories. |
| `DatabaseSeeder.cs` | Données générées avec Bogus dans une base vide : comptes fictifs (sans mot de passe utilisable), nuits, habitudes, scores, rapports, commandes, transactions, équipement et articles. |
| `DemoAccountSeeder.cs` | Comptes de démonstration créés par les vrais services, pour que scores et crédits soient cohérents. |
| `AdminAccountSeeder.cs` | Premier administrateur à partir de `Seed:AdminEmail` et `Seed:AdminPassword`. |

### `Resources/`

| Fichier | Rôle |
| --- | --- |
| `SharedResource.cs` | Classe vide qui relie `IStringLocalizer` aux fichiers de traductions. |
| `SharedResource.resx` | Textes en anglais (langue de secours). |
| `SharedResource.fr.resx` | Textes en français (langue par défaut). |
| `SharedResource.es.resx` | Textes en espagnol. |

