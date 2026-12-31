# Accueil animé

Cette page reprend l'accueil MVC de la branche `dev` : mêmes styles, coordonnées du cerveau, halos, bulles, curseur et animations de défilement.

- `HomePage.jsx` et `HomeOverview.jsx` : contenu React et textes traduits par `useTexts`.
- `brain.js` : dessin des particules, réaction à la souris, déplacement des bulles et explication de quatre secondes.
- `cursor.js`, `panels.js`, `navigation.js`, `content.js` : interactions reprises des scripts MVC.
- `brain.css`, `content.css` : styles d'origine ; `integration.css` contient les ajustements de raccordement.
- « Se connecter » et « Je veux changer » mènent à la page `/connexion` (plus de fenêtre de connexion sur l'accueil).

Chaque initialisation renvoie une fonction de nettoyage utilisée par `useEffect`. Les événements, observateurs, animations et temporisations sont retirés quand la page est quittée ou retraduite. React garde la propriété des éléments de texte ; les animations modifient leurs styles.

Le cerveau est une représentation symbolique. Il ne calcule aucun score et ne remplace pas le chat du tableau de bord, dont l'état reste fourni par le serveur.
