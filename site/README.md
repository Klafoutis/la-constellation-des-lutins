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
2. Copier `config.exemple.php` en `config.php` **sur le VPS uniquement** et le remplir :
   - `cle_api` : une longue chaîne au hasard (`php -r "echo bin2hex(random_bytes(16));"`) ;
   - `admin_hash` : le hash du mot de passe du back-office (`php -r "echo password_hash('…', PASSWORD_DEFAULT);"`).
3. Donner au serveur web le droit d'écrire dans `data/` (par exemple `chown www-data data`).
4. Vérifier que `https://<adresse>/data/scores.json` et `https://<adresse>/config.php` renvoient une erreur 403
   (les `.htaccess` les protègent sous Apache ; avec un autre serveur, placer `data/` hors du dossier public
   et changer `dossier_donnees` dans `config.php`).

`config.php` et `data/*.json` ne sont jamais commités (`.gitignore`).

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
