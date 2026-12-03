<?php
// Modèle de configuration du site du jeu.
// Copier ce fichier en « config.php » SUR LE VPS et remplir les valeurs.
// config.php n'est JAMAIS commité (voir .gitignore) : il contient les secrets.

return [
    // Clé partagée avec le jeu (fichier config-vps.json à côté du jeu sur la borne).
    // Une longue chaîne au hasard, par exemple le résultat de : php -r "echo bin2hex(random_bytes(16));"
    'cle_api' => 'A_REMPLACER',

    // Mot de passe du back-office, sous forme de hash (jamais en clair).
    // Pour le créer : php -r "echo password_hash('le-mot-de-passe', PASSWORD_DEFAULT);"
    'admin_hash' => 'A_REMPLACER',

    // Dossier des données (scores, statistiques, réglages). Il doit être inaccessible depuis le web
    // (le .htaccess de data/ le protège sous Apache ; sinon, le placer hors du dossier public).
    'dossier_donnees' => __DIR__ . '/data',
];
