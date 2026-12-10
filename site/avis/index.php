<?php
// Page « Ton avis » : le QR code affiché sur la borne (version bêta) renvoie ici.
// Le joueur donne une note de 1 à 5 étoiles et un commentaire (améliorations, critiques, idées), sans compte.
// Les avis sont lus dans le back-office : ce sont les retours d'usagers présentés à la soutenance finale.
// Protections : jeton de formulaire (CSRF), champ piège pour les robots, un avis par minute et par visiteur.
require __DIR__ . '/../lib.php';

session_start([
    'cookie_httponly' => true,
    'cookie_samesite' => 'Lax',
]);

if (empty($_SESSION['jeton'])) $_SESSION['jeton'] = bin2hex(random_bytes(16));
$erreur = '';
$merci = false;
$note = 0;
$commentaire = '';
$prenom = '';

if ($_SERVER['REQUEST_METHOD'] === 'POST') {
    $note = (int) ($_POST['note'] ?? 0);
    $commentaire = trim((string) ($_POST['commentaire'] ?? ''));
    $prenom = trim((string) ($_POST['prenom'] ?? ''));

    if (!hash_equals($_SESSION['jeton'], (string) ($_POST['jeton'] ?? ''))) {
        $erreur = 'La page a expiré : recharge-la et réessaie.';
    } elseif (($_POST['site'] ?? '') !== '') {
        $merci = true; // champ piège rempli : un robot, on ne garde rien
    } elseif (time() - ($_SESSION['dernier_avis'] ?? 0) < 60) {
        $erreur = 'Merci ! Attends une minute avant de donner un autre avis.';
    } elseif ($note < 1 || $note > 5) {
        $erreur = 'Choisis une note de 1 à 5 étoiles.';
    } elseif (mb_strlen($commentaire) > AVIS_LONGUEUR_MAX) {
        $erreur = 'Ton commentaire est trop long (' . AVIS_LONGUEUR_MAX . ' caractères maximum).';
    } elseif (mb_strlen($prenom) > 30) {
        $erreur = 'Ton prénom est trop long (30 caractères maximum).';
    } else {
        ajouter_avis($note, $commentaire, $prenom);
        $_SESSION['dernier_avis'] = time();
        $merci = true;
    }
}
?>
<!DOCTYPE html>
<html lang="fr">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Ton avis — La Constellation des Lutins</title>
    <link rel="stylesheet" href="../style.css?v=<?= filemtime(__DIR__ . '/../style.css') ?>">
</head>
<body>
<header class="entete">
    <h1>Ton avis</h1>
    <p class="sous-titre">La Constellation des Lutins — version bêta</p>
</header>
<main>
<section class="bloc">
    <?php if ($merci): ?>
        <p class="message">Merci pour ton avis ! Il aide l'équipe à améliorer le jeu.</p>
        <p class="centre"><a href="../">Voir le classement de la borne →</a></p>
    <?php else: ?>
        <p>Tu as joué sur la borne d'arcade ? Dis-nous ce que tu en penses : ce qui t'a plu, ce qui t'a gêné,
            tes idées pour la suite. Le jeu est encore en développement.</p>
        <?php if ($erreur): ?><p class="erreur"><?= h($erreur) ?></p><?php endif; ?>
        <form method="post" class="formulaire">
            <input type="hidden" name="jeton" value="<?= h($_SESSION['jeton']) ?>">
            <fieldset class="note-avis">
                <legend>Ta note</legend>
                <div class="etoiles">
                <?php for ($i = 5; $i >= 1; $i--): ?>
                    <input type="radio" id="note<?= $i ?>" name="note" value="<?= $i ?>"<?= $note === $i ? ' checked' : '' ?> required>
                    <label for="note<?= $i ?>" title="<?= $i ?> sur 5">★<span class="invisible"><?= $i ?> sur 5</span></label>
                <?php endfor; ?>
                </div>
            </fieldset>
            <label>Ton commentaire (facultatif)
                <textarea name="commentaire" rows="5" maxlength="<?= AVIS_LONGUEUR_MAX ?>"
                          placeholder="Améliorations, critiques, idées…"><?= h($commentaire) ?></textarea>
            </label>
            <label>Ton prénom ou pseudo (facultatif)
                <input type="text" name="prenom" maxlength="30" value="<?= h($prenom) ?>" autocomplete="nickname">
            </label>
            <label class="piege" aria-hidden="true">Ne pas remplir
                <input type="text" name="site" tabindex="-1" autocomplete="off">
            </label>
            <p class="centre"><button type="submit">Envoyer mon avis</button></p>
        </form>
        <p class="centre"><a href="../">← Classement et statistiques</a></p>
    <?php endif; ?>
</section>
</main>
</body>
</html>
