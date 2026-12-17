# Site du jeu (VPS)

Site public des scores, statistiques, back-office et API du jeu. PHP 8, sans base de données :
les données sont des fichiers JSON dans `data/`.

| Adresse | Rôle |
|---|---|
| `/` | Classement (rang, nom, salle atteinte, temps, points) et statistiques |
| `/admin/` | Back-office protégé par mot de passe : difficulté et poids maximum |
| `/api/?action=…` | API appelée par le jeu (voir l'en-tête de `api/index.php`) |

## Installer sur le VPS

1. Copier le dossier `site/` dans le dossier web du VPS (Apache avec PHP 8).
2. Dans ce dossier, **sur le VPS**, lancer `php outils/mot-de-passe.php` : il crée `config.php`
   (avec une clé d'API au hasard) et enregistre le hash du mot de passe du back-office, tapé sans s'afficher.
   Relancer la même commande pour changer le mot de passe.
3. Laisser le serveur web lire `config.php` et écrire dans `data/` :
   `sudo chgrp www-data config.php data && chmod 640 config.php && chmod 2770 data`.
4. Vérifier que `https://<adresse>/data/scores.json`, `https://<adresse>/config.php` et `https://<adresse>/outils/`
   renvoient une erreur 403 (les `.htaccess` les protègent sous Apache ; avec un autre serveur, placer `data/`
   hors du dossier public et changer `dossier_donnees` dans `config.php`).
5. Mettre à jour le site : recopier les fichiers, **sans** `config.php` ni `data/*.json`.
   Avec `tar`, ajouter `--no-overwrite-dir` à l'extraction, sinon `data/` reprend les droits de la copie locale
   et le serveur web ne peut plus y écrire. Si c'est arrivé : `sudo chmod 2770 data`.

La page `avis/` (cible du QR code de la borne) enregistre les avis des joueurs dans `data/avis.json` ;
on les lit et on les supprime dans le back-office.

`config.php` et `data/*.json` ne sont jamais commités (`.gitignore`).

## Jeu en ligne sur le VPS (sans Anatidae)

Le jeu appelle l'API par `<domaine>/proxy?url=…` (proxy d'Anatidae sur la borne). Sur le VPS, `proxy.php` joue ce rôle
(le `.htaccess` renvoie `/proxy` vers lui ; il n'accepte que les adresses `/api/` du même domaine).
Mise en place : le site (ce dossier) à la racine du domaine, le build WebGL dans `jeu/`, et dans `jeu/config-vps.json` :
`{ "url": "https://<domaine>/api/", "cle": "<cle_api de config.php>" }`. Il faut l'extension PHP `curl`
et `mod_rewrite` (`sudo a2enmod rewrite`, `AllowOverride All`).

## Brancher le jeu sur la borne

À côté de `index.html` du jeu (dossier `tourdesetoiles` d'Anatidae), créer `config-vps.json` :

```json
{ "url": "https://<adresse du VPS>/api/", "cle": "<la même clé que cle_api>" }
```

Ce fichier n'est pas dans le dépôt. Sans lui, le jeu marche normalement, sans le site.
Le jeu passe par le proxy d'Anatidae (`/proxy?url=…`), il faut donc lancer le jeu depuis Anatidae.

## Tester en local

```
cd site
php -S 127.0.0.1:8080
```

Avec un `config.php` local et `config-vps.json` qui pointe sur `http://127.0.0.1:8080/api/`.
Le serveur intégré de PHP ignore les `.htaccess` : `data/` y est lisible, ce n'est pas le cas sur le VPS.
