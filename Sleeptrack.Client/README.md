# Frontend SleepTrack

Client React qui consomme l'API ASP.NET Core. Les règles métier, scores, rôles,
crédits et validations définitives restent côté serveur.

## Démarrer

Utiliser Node.js 22.22.2 ou plus récent dans la série 22, ou Node.js 24.15 ou plus
récent dans la série 24, avec npm. Ces versions respectent les dépendances de test.

```sh
npm ci
npm run dev
npm test
npm run build
```

Vite écoute sur `http://localhost:5173`. L'API doit écouter sur
`http://localhost:5255`. `SLEEPTRACK_API` permet de changer sa destination ;
le proxy Vite transmet `/api` et `/hubs` pour garder la même origine.

## Organisation

| Dossier | Responsabilité |
| --- | --- |
| `src/App.jsx` | Routes publiques, connexion, espace membre et administration |
| `src/api` | Appels HTTP, jeton et langue des requêtes |
| `src/auth` | Session, connexion en deux étapes, gardes de routes |
| `src/i18n` | Chargement des textes FR/EN/ES par `/api/texts` |
| `src/components` | Mise en page, navigation, dialogues et composants communs |
| `src/components/galaxy` | Décor animé commun aux pages, sans interaction métier |
| `src/lib` | Chargement des données, erreurs et animations partagées |
| `src/pages` | Pages regroupées par fonctionnalité |
| `src/pages/admin` | Utilisateurs, articles, matériel, transactions et rapports |
| `src/pages/home` | Accueil animé d'origine et interactions du cerveau |
| `src/styles` | Styles de base, thèmes et présentation commune |
| `public/images/home` | Photographies JPG de l'accueil |
| `public/data/home` | Coordonnées des particules du cerveau symbolique |

Les tests `*.test.js` et `*.test.jsx` sont placés près du code vérifié.
`dist` et `node_modules` sont générés et ne doivent pas être suivis par Git.

## Conventions

- Les composants utilisent `apiFetch` ; ils n'accèdent jamais à la base.
  L'API conserve son organisation Controller → Service → Repository.
- `usePageData` gère le chargement, les erreurs et le rechargement après une action.
  Les mutations métier passent par les endpoints existants.
- Ajouter les textes dans les trois `Sleeptrack/Resources/SharedResource*.resx`,
  puis utiliser `t('Cle')`. Les données et erreurs proviennent de l'API.
- `AppLayout` partage la navigation, le solde et le menu mobile. `AdminLayout`
  réserve l'affichage aux administrateurs ; la sécurité réelle reste dans l'API.
- Préserver la connexion en deux étapes, le verrouillage et les contrôles de
  l'équipe. La fenêtre de connexion de l'accueil poursuit aussi l'étape 2FA.
- `site.css`, `theme.css`, `app.css` et `public.css` constituent la base partagée.
  `experience.css` harmonise la présentation et `motion.css` contient les animations.
  Les styles de l'accueil restent dans son dossier pour préserver son apparence.
- Les animations se nettoient à la sortie d'une page. Le décor est non interactif,
  s'arrête quand la page est masquée et respecte la réduction des animations.
- Les boutons de suppression ouvrent une confirmation. Une erreur serveur garde
  l'entrée affichée et permet un nouvel essai.

Aucune clé de service n'est nécessaire dans le navigateur. Les clés Groq, Stripe
et SMTP restent côté serveur, hors Git. Le navigateur n'effectue pas les calculs
de score et ne décide pas de l'attribution des crédits.

## Vérifications avant une merge request

Exécuter les tests et la compilation, puis vérifier les parcours visiteur,
utilisateur et administrateur, les deux thèmes et le menu sur écran étroit.
La revue d'un coéquipier précède la fusion dans `main`.
