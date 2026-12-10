<?php
// Back-office (T66) : réglage de la difficulté, du poids maximum et des couleurs (lutins, lumière de la tour,
// interface), lus par le jeu au début de chaque partie. Lecture et suppression des avis des joueurs (page avis/).
// Protégé par un mot de passe (hash dans config.php) ; formulaires protégés contre le CSRF.
require __DIR__ . '/../lib.php';

session_start([
    'cookie_httponly' => true,
    'cookie_samesite' => 'Strict',
]);

if (empty($_SESSION['jeton'])) $_SESSION['jeton'] = bin2hex(random_bytes(16));
$message = '';
$erreur = '';

function jeton_valide(): bool
{
    return hash_equals($_SESSION['jeton'], (string) ($_POST['jeton'] ?? ''));
}

if ($_SERVER['REQUEST_METHOD'] === 'POST' && jeton_valide()) {
    $quoi = $_POST['quoi'] ?? '';
    if ($quoi === 'connexion') {
        if (password_verify((string) ($_POST['mot_de_passe'] ?? ''), (string) config()['admin_hash'])) {
            session_regenerate_id(true);
            $_SESSION['admin'] = true;
        } else {
            sleep(1);
            $erreur = 'Mot de passe incorrect.';
        }
    } elseif ($quoi === 'deconnexion') {
        $_SESSION = [];
        session_destroy();
        header('Location: ./');
        exit;
    } elseif ($quoi === 'parametres' && !empty($_SESSION['admin'])) {
        $difficulte = filter_var($_POST['difficulte'] ?? '', FILTER_VALIDATE_FLOAT);
        $poidsMax = filter_var($_POST['poidsMax'] ?? '', FILTER_VALIDATE_FLOAT);
        $couleurs = [];
        foreach (array_keys(COULEURS) as $cle) $couleurs[$cle] = couleur_valide((string) ($_POST[$cle] ?? ''));
        if ($difficulte === false || $difficulte < 0.5 || $difficulte > 2) {
            $erreur = 'La difficulté doit être entre 0,5 et 2.';
        } elseif ($poidsMax === false || $poidsMax < 5 || $poidsMax > 100) {
            $erreur = 'Le poids maximum doit être entre 5 et 100.';
        } elseif (in_array(null, $couleurs, true)) {
            $erreur = 'Une couleur n\'est pas valide (format #RRGGBB).';
        } else {
            modifier_json('parametres', [], fn($p) => array_merge($p, [
                'difficulte' => round($difficulte, 2),
                'poidsMax'   => round($poidsMax, 1),
            ], $couleurs));
            $message = 'Réglages enregistrés : ils s\'appliquent à la prochaine partie lancée sur la borne.';
        }
    } elseif ($quoi === 'supprimer_avis' && !empty($_SESSION['admin'])) {
        supprimer_avis((string) ($_POST['id'] ?? ''));
        $message = 'Avis supprimé.';
    } elseif ($quoi === 'couleurs_origine' && !empty($_SESSION['admin'])) {
        $origine = array_intersect_key(PARAMETRES_PAR_DEFAUT, COULEURS);
        modifier_json('parametres', [], fn($p) => array_merge($p, $origine));
        $message = 'Couleurs d\'origine remises : elles s\'appliquent à la prochaine partie lancée sur la borne.';
    }
}

$connecte = !empty($_SESSION['admin']);
$p = parametres();
$avis = $connecte ? liste_avis() : [];
$moyenne = $avis ? array_sum(array_column($avis, 'note')) / count($avis) : 0;
?>
<!DOCTYPE html>
<html lang="fr">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="robots" content="noindex">
    <title>Back-office — La Constellation des Lutins</title>
    <link rel="stylesheet" href="../style.css?v=<?= filemtime(__DIR__ . '/../style.css') ?>">
</head>
<body>
<div class="ciel" aria-hidden="true"></div>
<header class="entete">
    <h1>Back-office</h1>
    <p class="sous-titre">Réglages du jeu sur la borne — La Constellation des Lutins</p>
</header>
<main>
<section class="bloc">
    <?php if ($message): ?><p class="message"><?= h($message) ?></p><?php endif; ?>
    <?php if ($erreur): ?><p class="erreur"><?= h($erreur) ?></p><?php endif; ?>

    <?php if (!$connecte): ?>
        <form method="post" class="formulaire">
            <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
            <input type="hidden" name="quoi" value="connexion">
            <label>Mot de passe
                <input type="password" name="mot_de_passe" required autofocus autocomplete="current-password">
            </label>
            <button type="submit">Se connecter</button>
        </form>
    <?php else: ?>
        <form method="post" class="formulaire">
            <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
            <input type="hidden" name="quoi" value="parametres">
            <label>Difficulté (0,5 = facile, 1 = normal, 2 = difficile)
                <input type="number" name="difficulte" min="0.5" max="2" step="0.1" value="<?= h((string) $p['difficulte']) ?>" required>
            </label>
            <p class="aide">Multiplie la vie et les dégâts des ennemis et du boss.</p>
            <label>Poids maximum du sac à dos
                <input type="number" name="poidsMax" min="5" max="100" step="1" value="<?= h((string) $p['poidsMax']) ?>" required>
            </label>
            <p class="aide">Valeur affichée par la jauge de poids. Au-delà, le lutin ralentit (ce n'est pas une limite).</p>
            <div class="couleurs">
                <?php foreach (COULEURS as $cle => $libelle): ?>
                    <label class="couleur"><?= h($libelle) ?>
                        <input type="color" name="<?= h($cle) ?>" value="<?= h(strtolower((string) $p[$cle])) ?>" required>
                    </label>
                <?php endforeach; ?>
            </div>
            <p class="aide">Lutins : couleur du corps. Lumière : teinte de l'éclairage de la tour (blanc = d'origine,
                bleu = nuit, orange = crépuscule). Interface : couleur d'accent des menus et des écrans de la borne.</p>
            <button type="submit">Enregistrer</button>
        </form>
        <form method="post" class="centre">
            <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
            <input type="hidden" name="quoi" value="couleurs_origine">
            <button type="submit" class="secondaire">Remettre les couleurs d'origine</button>
        </form>
        <form method="post" class="centre">
            <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
            <input type="hidden" name="quoi" value="deconnexion">
            <button type="submit" class="secondaire">Se déconnecter</button>
        </form>
    <?php endif; ?>
    <p class="centre"><a href="../">← Retour au classement</a></p>
</section>
<?php if ($connecte): ?>
<section class="bloc" id="avis" style="margin-top: 2rem">
    <h2>Avis des joueurs</h2>
    <?php if (!$avis): ?>
        <p class="centre">Pas encore d'avis. Le QR code de la borne renvoie vers <a href="../avis/">la page « Ton avis »</a>.</p>
    <?php else: ?>
        <p class="centre"><?= count($avis) ?> avis · note moyenne <?= number_format($moyenne, 1, ',', '') ?> / 5</p>
        <ul class="avis-liste">
            <?php foreach ($avis as $a): ?>
            <li>
                <span class="note"><?= str_repeat('★', (int) $a['note']) . str_repeat('☆', 5 - (int) $a['note']) ?></span>
                <span class="qui">— <?= h($a['prenom'] !== '' ? $a['prenom'] : 'anonyme') ?>, le <?= h(date('d/m/Y à H:i', strtotime($a['date']))) ?></span>
                <?php if ($a['commentaire'] !== ''): ?><p><?= h($a['commentaire']) ?></p><?php endif; ?>
                <form method="post" onsubmit="return confirm('Supprimer cet avis ?')">
                    <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
                    <input type="hidden" name="quoi" value="supprimer_avis">
                    <input type="hidden" name="id" value="<?= h($a['id']) ?>">
                    <button type="submit" class="secondaire">Supprimer</button>
                </form>
            </li>
            <?php endforeach; ?>
        </ul>
    <?php endif; ?>
</section>
<?php endif; ?>
</main>
</body>
</html>
