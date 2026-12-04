<?php
// API du jeu (T61). Le jeu (WebGL, sur la borne) l'appelle à travers le proxy d'Anatidae,
// qui contourne la protection CORS : http://localhost:3000/proxy?url=<adresse de cette API>.
//
// Lecture (GET, sans clé) :
//   ?action=parametres  → réglages du back-office (difficulté, poids maximum, couleurs #RRGGBB)
//   ?action=scores      → meilleurs scores
//   ?action=stats       → statistiques
// Écriture (POST, corps JSON avec la clé du jeu « cle ») :
//   ?action=debut       → une partie commence           { cle, joueurs }
//   ?action=fin         → une partie se termine         { cle, victoire, temps, etage, salle, salles }
//   ?action=score       → score avec le nom du joueur   { cle, nom, points, etage, salle, temps }

require __DIR__ . '/../lib.php';

header('Content-Type: application/json; charset=utf-8');
header('Access-Control-Allow-Origin: *');

function repondre(int $code, array $donnees): void
{
    http_response_code($code);
    echo json_encode($donnees, JSON_UNESCAPED_UNICODE);
    exit;
}

function entier($valeur, int $min, int $max): ?int
{
    if (!is_numeric($valeur)) return null;
    $n = (int) $valeur;
    return ($n < $min || $n > $max) ? null : $n;
}

$action = $_GET['action'] ?? '';

if ($_SERVER['REQUEST_METHOD'] === 'GET') {
    switch ($action) {
        case 'parametres': repondre(200, parametres());
        case 'scores':     repondre(200, ['scores' => meilleurs_scores(entier($_GET['nombre'] ?? 20, 1, 100) ?? 20)]);
        case 'stats':      repondre(200, statistiques());
        default:           repondre(400, ['erreur' => 'action inconnue']);
    }
}

if ($_SERVER['REQUEST_METHOD'] !== 'POST') repondre(405, ['erreur' => 'méthode non autorisée']);

$corps = json_decode((string) file_get_contents('php://input'), true);
if (!is_array($corps)) repondre(400, ['erreur' => 'JSON attendu']);

// Seul le jeu, qui connaît la clé, peut écrire.
$cle = (string) ($corps['cle'] ?? '');
if ($cle === '' || !hash_equals((string) config()['cle_api'], $cle)) repondre(403, ['erreur' => 'clé refusée']);

switch ($action) {
    case 'debut':
        $joueurs = entier($corps['joueurs'] ?? 1, 1, 2) ?? 1;
        modifier_json('stats', [], function ($s) use ($joueurs) {
            $s['partiesLancees'] = ($s['partiesLancees'] ?? 0) + 1;
            $s['partiesDuo'] = ($s['partiesDuo'] ?? 0) + ($joueurs === 2 ? 1 : 0);
            $s['derniere'] = date('c');
            return $s;
        });
        repondre(200, ['ok' => true]);

    case 'fin':
        $temps = entier($corps['temps'] ?? null, 0, 36000);
        $etage = entier($corps['etage'] ?? null, 0, 10);
        $salle = entier($corps['salle'] ?? null, 0, 100);
        if ($temps === null || $etage === null || $salle === null) repondre(400, ['erreur' => 'données invalides']);
        $victoire = !empty($corps['victoire']);
        modifier_json('stats', [], function ($s) use ($temps, $etage, $salle, $victoire) {
            $s['partiesTerminees'] = ($s['partiesTerminees'] ?? 0) + 1;
            $s['victoires'] = ($s['victoires'] ?? 0) + ($victoire ? 1 : 0);
            $s['tempsTotal'] = ($s['tempsTotal'] ?? 0) + $temps;
            $s['etagesAtteints'][(string) $etage] = ($s['etagesAtteints'][(string) $etage] ?? 0) + 1; // jusqu'où vont les parties
            $meilleur = [($s['meilleurEtage'] ?? 0), ($s['meilleureSalle'] ?? 0)];
            if ([$etage, $salle] > $meilleur) { $s['meilleurEtage'] = $etage; $s['meilleureSalle'] = $salle; }
            return $s;
        });
        repondre(200, ['ok' => true]);

    case 'score':
        $nom = strtoupper((string) ($corps['nom'] ?? ''));
        $points = entier($corps['points'] ?? null, 0, 999999);
        $temps = entier($corps['temps'] ?? null, 0, 36000);
        $etage = entier($corps['etage'] ?? null, 0, 10);
        $salle = entier($corps['salle'] ?? null, 0, 100);
        if (!preg_match('/^[A-Z0-9]{3}$/', $nom) || $points === null || $temps === null || $etage === null || $salle === null) {
            repondre(400, ['erreur' => 'données invalides']);
        }
        modifier_json('scores', [], function ($scores) use ($nom, $points, $temps, $etage, $salle) {
            $scores[] = ['nom' => $nom, 'points' => $points, 'temps' => $temps, 'etage' => $etage, 'salle' => $salle, 'date' => date('c')];
            usort($scores, fn($a, $b) => $b['points'] <=> $a['points']);
            return array_slice($scores, 0, 500); // on garde les 500 meilleurs
        });
        repondre(200, ['ok' => true]);

    default:
        repondre(400, ['erreur' => 'action inconnue']);
}
