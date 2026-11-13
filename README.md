# Tour des étoiles

Jeu d'arcade d'action-aventure en vue isométrique, pour 1 ou 2 joueurs, développé avec **Unity (export WebGL)** pour la **borne d'arcade MMI** (programme Anatidae). SAÉ WS501.

Un grand lutin et son acolyte gravissent une tour divine pour remettre au ciel les étoiles volées de leur constellation. Mécanique centrale : **le poids**. Chaque objet ramassé donne un bonus, mais alourdit le joueur.

> Titre et noms des personnages provisoires.

## Contenu du dépôt

| Dossier | Rôle |
| --- | --- |
| `unity-project/` | Projet Unity (Anatidae Toolkit) : le jeu |
| `anatidae-arcade/` | Serveur Anatidae pour tester le jeu en local, comme sur la borne |

## 1. Ce qu'il faut installer

| Outil | Version | Lien |
| --- | --- | --- |
| Git | récente | https://git-scm.com/downloads |
| Unity Hub | récente | https://unity.com/download |
| Unity Editor | **6000.3.23f1** (exactement celle-ci) avec le module **Web Build Support** | voir ci-dessous |
| Node.js | 18 ou plus (LTS conseillée) | https://nodejs.org |

**Installer la bonne version d'Unity**
1. Ouvrir Unity Hub, puis *Installs* > *Install Editor* > *Archive* > *download archive*.
2. Chercher **6000.3.23f1** et cliquer sur *Install*.
3. Cocher le module **Web Build Support** (sinon l'export WebGL est impossible). Installer aussi *Windows Build Support* si proposé.

Si la version a déjà été installée sans le module Web : Unity Hub > *Installs* > roue dentée de la version > *Add modules*.

## 2. Récupérer le projet

```bash
git clone https://github.com/Klafoutis/la-constellation-des-lutins.git
cd la-constellation-des-lutins
git switch develop
```

## 3. Lancer le serveur Anatidae

Dans un terminal :

```bash
cd anatidae-arcade
npm install        # une seule fois
node server.js
```

Ouvrir http://localhost:3000 : on voit le menu de la borne. Laisser le terminal ouvert pendant les tests. Pour arrêter : `Ctrl + C`.

## 4. Ouvrir le projet dans Unity

1. Unity Hub > *Add* > *Add project from disk* > choisir le dossier **`unity-project`** (pas la racine du dépôt).
2. Vérifier que la version affichée est **6000.3.23f1**, puis ouvrir.
3. **La première ouverture est longue** (plusieurs minutes) : Unity génère le dossier `Library/`. C'est normal, ce dossier n'est pas dans le dépôt.
4. Ouvrir la scène `Assets/Scenes/Skeleton.unity` et appuyer sur *Play* pour vérifier que tout fonctionne.

## 5. Tester le jeu comme sur la borne

1. Dans Unity : *File* > *Build Profiles* > plateforme **Web** (WebGL) > *Switch Platform* si besoin.
2. Vérifier que la scène à construire est cochée dans *Scene List*.
3. Cliquer sur *Build* et choisir le dossier **`anatidae-arcade/public/tourdesetoiles`**.
4. Relancer le serveur si besoin, ouvrir http://localhost:3000 : le jeu apparaît dans le menu.

Le dossier `public/tourdesetoiles/` doit contenir `index.html`, `info.json`, `thumbnail.png` et `Build/`. `info.json` est déjà fourni ; **`thumbnail.png` reste à ajouter**. Le nom du dossier doit rester identique à `HighscoreManager.GameName` (`tourdesetoiles`). Le build lui-même n'est pas versionné : chacun le refait en local.

## 6. Commandes en jeu (clavier)

| Action | Joueur 1 | Joueur 2 |
| --- | --- | --- |
| Déplacement | W A S D | Flèches |
| Boutons 1, 2, 3 | F, G, H | 1, 2, 3 du pavé numérique |
| Boutons 4, 5, 6 | R, T, Y | 4, 5, 6 du pavé numérique |
| Start | X | 0 du pavé numérique |
| Retour au menu (bouton blanc) | Échap | Échap |

Dans le code : `Input.GetAxis("P1_Horizontal")`, `Input.GetButtonDown("P2_B1")`, etc. Le jeu utilise au plus 3 boutons : bouton 1 (attaque / validation) et bouton 2 (esquive / annulation).

## 7. Contraintes de la borne à respecter

- Résolution **1920 × 1080**, jeu qui tourne dans un navigateur (WebGL).
- Retour au menu avec le bouton blanc, à tout moment.
- Retour automatique au menu après **60 s** sans action.
- **Dead zone** sur le joystick (position neutre : −0,00392 ; −0,00392).
- Score enregistré avec un nom de 3 lettres ou chiffres.
- Borne peu puissante (i5-7200U, 8 Go de RAM, sans carte graphique dédiée) : 3D simple et optimisée.
- Fichier `attractmode.mp4` : 20 s, H264, 1920 × 1080, 8 Mo maximum.

Documentation complète : https://github.com/XariusExcl/anatidae-arcade et https://github.com/XariusExcl/anatidae-toolkit.

## 8. Travailler à plusieurs avec Git

- **`develop`** est la branche principale de développement. **`main`** ne reçoit que les versions stables (livrables, pitch).
- **Une branche par fonctionnalité**, créée à partir de `develop` : `feature/poids`, `feature/loot`, `feature/api-scores`…
- Une fois la fonctionnalité terminée : *pull request* de la branche `feature/...` vers `develop`, relue par un autre membre, puis fusion. Ne jamais travailler directement sur `develop` ni sur `main`.

```bash
git switch develop
git pull
git switch -c feature/nom-de-la-fonctionnalite
# ... travail, commits ...
git push -u origin feature/nom-de-la-fonctionnalite
# puis ouvrir la pull request vers develop sur GitHub
```

- **Une seule personne à la fois par scène Unity** : les fusions de scènes provoquent des conflits difficiles à résoudre. Découper en prefabs pour éviter cela.
- Toujours versionner les fichiers `.meta` avec leurs fichiers.
- Ne jamais versionner `Library/`, `Logs/`, `UserSettings/` ni le build WebGL (déjà dans `.gitignore`).
- Avant de commencer : `git pull`. Avant de pousser : vérifier que le projet s'ouvre sans erreur rouge dans la console Unity.

## 9. Problèmes fréquents

| Problème | Solution |
| --- | --- |
| « Version d'Unity introuvable » à l'ouverture | Installer exactement **6000.3.23f1** (section 1) |
| Plateforme Web absente dans *Build Profiles* | Ajouter le module **Web Build Support** |
| `npm install` échoue ou `node` est inconnu | Installer Node.js 18+, fermer puis rouvrir le terminal |
| Page blanche sur http://localhost:3000 | Vérifier que `node server.js` tourne toujours dans le terminal |
| Le jeu n'apparaît pas dans le menu | Vérifier `public/tourdesetoiles/` : `index.html`, `info.json`, `thumbnail.png` |
| Scores non enregistrés | Vérifier que le serveur tourne et que `GameName` est `tourdesetoiles` |
| Ouverture très longue | Normal la première fois (génération de `Library/`) |

## 10. Ce qui reste à développer

Fonctionnalités que le toolkit ne fournit pas :
- Dead zone du joystick.
- Attract mode (animation de 20 s) et `attractmode.mp4`.
- Envoi des scores vers le site du jeu (VPS) et back-office de difficulté.
- `thumbnail.png`.

## Modifications par rapport au toolkit d'origine

- Fichiers de l'ancien projet (Chenilles) retirés ; scène `Skeleton` activée pour le build.
- Nom du produit `TourDesEtoiles` ; nom Anatidae `tourdesetoiles`.
- Paquet expérimental `com.unity.pipeline` retiré du manifeste.
