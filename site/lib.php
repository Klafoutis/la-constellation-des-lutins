<?php
// Fonctions communes du site du jeu : configuration, lecture et écriture des fichiers JSON.

date_default_timezone_set('Europe/Paris');

const PARAMETRES_PAR_DEFAUT = [
    'difficulte' => 1.0,   // multiplie la vie et les dégâts des ennemis (0,5 à 2)
    'poidsMax'   => 25.0,  // « poids maximum » affiché par la jauge (pas une limite)
    // Couleurs (#RRGGBB). Par défaut, celles d'origine du jeu : rien ne change tant qu'on n'y touche pas.
    'couleurLutin1'    => '#E62626', // corps du lutin 1 (Player1.mat)
    'couleurLutin2'    => '#3366F2', // corps du lutin 2 (Player2.mat)
    'couleurLumiere'   => '#FFFFFF', // lumière principale de la tour (blanc = éclairage d'origine)
    'couleurInterface' => '#F2BF40', // couleur d'accent des écrans de la borne (or)
];

// Libellés des couleurs réglables dans le back-office.
const COULEURS = [
    'couleurLutin1'    => 'Couleur du lutin 1',
    'couleurLutin2'    => 'Couleur du lutin 2',
    'couleurLumiere'   => 'Lumière de la tour',
    'couleurInterface' => 'Couleur de l\'interface',
];

// Une couleur valide est au format #RRGGBB ; renvoie null sinon.
function couleur_valide(string $c): ?string
{
    return preg_match('/^#[0-9a-fA-F]{6}$/', $c) ? strtoupper($c) : null;
}

function config(): array
{
    static $config = null;
    if ($config === null) {
        $fichier = __DIR__ . '/config.php';
        if (!is_file($fichier)) {
            http_response_code(500);
            exit('Site non configuré : copier config.exemple.php en config.php.');
        }
        $config = require $fichier;
    }
    return $config;
}

function chemin_donnees(string $nom): string
{
    $dossier = config()['dossier_donnees'];
    if (!is_dir($dossier)) mkdir($dossier, 0750, true);
    return $dossier . '/' . $nom . '.json';
}

// Lit un fichier JSON (valeur par défaut s'il n'existe pas encore).
function lire_json(string $nom, $defaut)
{
    $chemin = chemin_donnees($nom);
    if (!is_file($chemin)) return $defaut;
    $donnees = json_decode((string) file_get_contents($chemin), true);
    return $donnees ?? $defaut;
}

// Modifie un fichier JSON sous verrou : deux parties qui finissent en même temps ne s'écrasent pas.
function modifier_json(string $nom, $defaut, callable $modification)
{
    $f = fopen(chemin_donnees($nom), 'c+');
    flock($f, LOCK_EX);
    $contenu = stream_get_contents($f);
    $donnees = $contenu ? (json_decode($contenu, true) ?? $defaut) : $defaut;
    $donnees = $modification($donnees);
    ftruncate($f, 0);
    rewind($f);
    fwrite($f, json_encode($donnees, JSON_PRETTY_PRINT | JSON_UNESCAPED_UNICODE));
    fflush($f);
    flock($f, LOCK_UN);
    fclose($f);
    return $donnees;
}

function parametres(): array
{
    return array_merge(PARAMETRES_PAR_DEFAUT, lire_json('parametres', []));
}

function statistiques(): array
{
    return array_merge([
        'partiesLancees'   => 0,
        'partiesTerminees' => 0,
        'victoires'        => 0,
        'tempsTotal'       => 0,   // secondes, pour la durée moyenne
        'meilleurEtage'    => 0,
        'meilleureSalle'   => 0,
        'etagesAtteints'   => [],  // étage où la partie s'est arrêtée => nombre de parties
    ], lire_json('stats', []));
}

// Meilleurs scores : par points décroissants (comme le classement de la borne).
function meilleurs_scores(int $nombre = 20): array
{
    $scores = lire_json('scores', []);
    usort($scores, fn($a, $b) => $b['points'] <=> $a['points'] ?: $a['temps'] <=> $b['temps']);
    return array_slice($scores, 0, $nombre);
}

function format_temps(int $secondes): string
{
    return sprintf('%02d:%02d', intdiv($secondes, 60), $secondes % 60);
}

function h(string $texte): string
{
    return htmlspecialchars($texte, ENT_QUOTES, 'UTF-8');
}

// ---------- Avis des joueurs (page avis/, QR code de la borne) ----------

const AVIS_LONGUEUR_MAX = 600; // caractères d'un commentaire
const AVIS_NOMBRE_MAX = 1000;  // au-delà, les plus anciens sont oubliés

function ajouter_avis(int $note, string $commentaire, string $prenom): void
{
    $avis = [
        'id'          => bin2hex(random_bytes(6)),
        'date'        => date('c'),
        'note'        => $note,
        'commentaire' => $commentaire,
        'prenom'      => $prenom,
    ];
    modifier_json('avis', [], function ($liste) use ($avis) {
        $liste[] = $avis;
        return array_slice($liste, -AVIS_NOMBRE_MAX);
    });
}

// Avis du plus récent au plus ancien.
function liste_avis(): array
{
    return array_reverse(lire_json('avis', []));
}

function supprimer_avis(string $id): void
{
    modifier_json('avis', [], fn($liste) => array_values(array_filter($liste, fn($a) => ($a['id'] ?? '') !== $id)));
}
