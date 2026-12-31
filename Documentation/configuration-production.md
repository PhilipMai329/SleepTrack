# Configuration de production : webhook Stripe et SMTP

Ce document décrit la configuration du site déployé (conteneur `api` de `docker-compose.yml`).
**Aucune valeur secrète ne doit être écrite dans un fichier suivi par Git**, ni ici, ni dans `appsettings.json`,
ni dans `docker-compose.yml`. Les valeurs vont dans un fichier `.env` sur le serveur (ignoré par Git) ou dans
les variables d'environnement de l'hébergeur.

## 1. Fichier `.env` sur le serveur

À côté de `docker-compose.yml` :

```sh
cp .env.example .env
# puis remplir .env avec les vraies valeurs (éditeur sur le serveur)
docker compose up -d --build
```

| Variable de `.env` | Réglage de l'API | Rôle |
| --- | --- | --- |
| `SLEEPTRACK_FRONTEND_URL` | `Stripe__SuccessUrl`, `Stripe__CancelUrl`, `PasswordReset__ResetUrl` | Adresse publique du client React (retour après paiement, lien « mot de passe oublié ») |
| `SLEEPTRACK_JWT_KEY` | `Jwt__Key` | Clé de signature des jetons (32 caractères aléatoires ou plus) |
| `SLEEPTRACK_SEED_ENABLED` | `Seed__Enabled` | `false` sur le site déployé (pas de comptes de démonstration) |
| `SLEEPTRACK_ADMIN_EMAIL`, `SLEEPTRACK_ADMIN_PASSWORD` | `Seed__AdminEmail`, `Seed__AdminPassword` | Premier compte administrateur |
| `SLEEPTRACK_STRIPE_SECRET_KEY` | `Stripe__SecretKey` | Clé secrète Stripe **de test** (`sk_test_...`) |
| `SLEEPTRACK_STRIPE_WEBHOOK_SECRET` | `Stripe__WebhookSecret` | Secret de signature de l'endpoint (`whsec_...`), voir section 2 |
| `SLEEPTRACK_EMAIL_FROM` | `Email__FromAddress` | Adresse d'expédition des courriels |
| `SLEEPTRACK_SMTP_HOST` | `Email__Smtp__Host` | Serveur SMTP |
| `SLEEPTRACK_SMTP_PORT` | `Email__Smtp__Port` | `587` (STARTTLS) ou `465` (SSL) |
| `SLEEPTRACK_SMTP_SECURITY` | `Email__Smtp__Security` | `StartTls` pour 587, `SslOnConnect` pour 465 |
| `SLEEPTRACK_SMTP_USERNAME`, `SLEEPTRACK_SMTP_PASSWORD` | `Email__Smtp__Username`, `Email__Smtp__Password` | Identifiants SMTP |

Si l'hébergeur ne lit pas de fichier `.env`, définissez directement les réglages de la colonne du milieu
(par exemple `Stripe__SecretKey`) dans ses variables d'environnement.

Au démarrage, l'API écrit un avertissement `Configuration : ...` dans le journal pour chaque réglage manquant
ou incohérent (sans jamais afficher de valeur) : `docker compose logs api`.

## 2. Webhook Stripe (mode test)

En local, `stripe listen` transmet les événements et fournit son propre `whsec_`. Sur le site déployé,
c'est Stripe qui appelle l'API directement : il faut déclarer l'endpoint dans le tableau de bord.

1. Dans <https://dashboard.stripe.com>, vérifier que le **mode test** est activé.
2. **Développeurs → Clés API** : copier la **clé secrète** `sk_test_...` dans `SLEEPTRACK_STRIPE_SECRET_KEY`.
3. **Développeurs → Webhooks → Ajouter un endpoint** :
   - URL : `https://<adresse-publique-de-l-api>/api/stripe/webhook` (HTTPS obligatoire) ;
   - événements :
     - `checkout.session.completed`
     - `checkout.session.expired`
     - `checkout.session.async_payment_succeeded`
     - `checkout.session.async_payment_failed`
4. Ouvrir l'endpoint créé → **Secret de signature** → **Révéler** : copier le `whsec_...` dans
   `SLEEPTRACK_STRIPE_WEBHOOK_SECRET`. Ce n'est **pas** le même que celui de `stripe listen`.
5. Redémarrer l'API : `docker compose up -d`.

Vérification (critère d'acceptation) :

1. Dans le client React (ou Swagger), `POST /api/orders/checkout`, puis payer sur la page Stripe avec la carte
   de test `4242 4242 4242 4242`, une date future et n'importe quel CVC.
2. Dans le tableau de bord, **Webhooks → l'endpoint → Événements** : la livraison de
   `checkout.session.completed` doit afficher **200**.
3. `GET /api/credits` montre +30 crédits et `GET /api/orders` la commande `Paid`.
4. **Renvoyer** l'événement depuis le tableau de bord : réponse 200, et le solde ne change pas.

En cas de réponse **400**, le secret `whsec_` ne correspond pas à l'endpoint (ou un proxy modifie le corps
de la requête). En cas de **500**, voir `docker compose logs api` ; Stripe renvoie l'événement plus tard
et les crédits ne sont ni perdus ni doublés.

## 3. Courriels (SMTP)

Le rapport (`POST /api/reports/{id}/email`) et le lien « mot de passe oublié » partent par SMTP dès que
`SLEEPTRACK_SMTP_HOST` et `SLEEPTRACK_EMAIL_FROM` sont renseignés. Sans serveur SMTP, ils sont seulement
écrits en fichiers `.eml` dans `/app/App_Data/mails` (volume `report_files`) et n'arrivent pas dans les boîtes.

Exemples de fournisseurs : le serveur SMTP de l'établissement, un service transactionnel (Brevo, Mailgun,
SendGrid...) ou, pour un compte Gmail, `smtp.gmail.com`, port 587, `StartTls`, avec un **mot de passe
d'application** (jamais le mot de passe du compte). L'adresse `SLEEPTRACK_EMAIL_FROM` doit être autorisée
par le fournisseur, sinon les courriels sont refusés ou classés comme indésirables.

Vérification (critère d'acceptation) :

1. `POST /api/auth/forgot-password` avec l'adresse d'un compte : le courriel arrive, et son lien ouvre la page
   React `.../reinitialiser-mot-de-passe?token=...`.
2. `POST /api/reports/{id}/email` : le courriel arrive avec le PDF en pièce jointe.

## 4. Aucun secret dans Git

- `.env` est ignoré par `.gitignore` ; seul `.env.example`, sans valeurs, est suivi.
- `appsettings.json` ne contient aucune clé ni mot de passe.
- Avant un commit : `git status` ne doit jamais lister `.env`, et `git diff` ne doit contenir aucun `sk_`, `whsec_`
  ni mot de passe.
