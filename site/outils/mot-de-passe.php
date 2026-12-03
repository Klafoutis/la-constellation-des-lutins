<?php
// Choisir le mot de passe du back-office, en ligne de commande sur le VPS :
//   php outils/mot-de-passe.php
// Le mot de passe est tapé sans s'afficher ; seul son hash est écrit dans config.php.
// Crée aussi config.php (avec une clé d'API au hasard) s'il n'existe pas encore.

if (PHP_SAPI !== 'cli') {
    http_response_code(404);
    exit;
}

$fichier = dirname(__DIR__) . '/config.php';
$config = is_file($fichier) ? require $fichier : [
    'cle_api'         => bin2hex(random_bytes(16)),
    'admin_hash'      => '',
    'dossier_donnees' => null,
];

function demander(string $question): string
{
    echo $question;
    $silencieux = DIRECTORY_SEPARATOR === '/' && shell_exec('command -v stty') !== null;
    if ($silencieux) shell_exec('stty -echo');
    $reponse = rtrim((string) fgets(STDIN), "\r\n");
    if ($silencieux) shell_exec('stty echo');
    echo PHP_EOL;
    return $reponse;
}

$mdp = demander('Nouveau mot de passe du back-office : ');
if (strlen($mdp) < 8) exit("Trop court : 8 caractères minimum. Rien n'a changé." . PHP_EOL);
if (demander('Encore une fois : ') !== $mdp) exit("Les deux saisies sont différentes. Rien n'a changé." . PHP_EOL);

$config['admin_hash'] = password_hash($mdp, PASSWORD_DEFAULT);
$dossier = $config['dossier_donnees'] ?? null;

$php = "<?php\n// Configuration du site sur le VPS. Ce fichier n'est JAMAIS commité.\n"
     . "// Mot de passe du back-office : php outils/mot-de-passe.php\n"
     . "return [\n"
     . "    'cle_api' => " . var_export($config['cle_api'], true) . ",\n"
     . "    'admin_hash' => " . var_export($config['admin_hash'], true) . ",\n"
     . "    'dossier_donnees' => " . ($dossier && $dossier !== dirname(__DIR__) . '/data' ? var_export($dossier, true) : "__DIR__ . '/data'") . ",\n"
     . "];\n";

file_put_contents($fichier, $php);
chmod($fichier, 0640);
echo "Mot de passe enregistré dans config.php." . PHP_EOL;
