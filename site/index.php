<?php
// Site public du jeu (T64, T65) : meilleurs scores et statistiques des parties jouées sur la borne.
// Direction artistique : la page est la tour. On la lit du haut (étage 4, palais de cristal)
// vers le bas (étage 1, forêt moussue), comme sur les moodboards de la créa.
require __DIR__ . '/lib.php';

$scores = meilleurs_scores(20);
$podium = array_slice($scores, 0, 3);
$suite = array_slice($scores, 3);
$s = statistiques();
$dureeMoyenne = $s['partiesTerminees'] > 0 ? (int) round($s['tempsTotal'] / $s['partiesTerminees']) : 0;
$atteints = $s['etagesAtteints'];
$maxAtteint = max(1, ...array_map('intval', array_values($atteints ?: [0])));

function classe_etage($etage): string
{
    $n = max(1, min(4, (int) $etage));
    return 'etage-' . $n;
}
?>
<!DOCTYPE html>
<html lang="fr">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>La Constellation des Lutins — Classement de la borne</title>
    <meta name="description" content="Les meilleurs lutins de la borne d'arcade du département MMI.">
    <link rel="stylesheet" href="style.css">
</head>
<body>
<div class="ciel" aria-hidden="true"></div>

<header class="entete">
    <svg class="constellation" viewBox="0 0 320 70" aria-hidden="true">
        <polyline points="10,52 62,20 118,38 170,12 226,44 278,22 310,48" />
        <circle cx="10" cy="52" r="2.5" /><circle cx="62" cy="20" r="3.5" /><circle cx="118" cy="38" r="2.5" />
        <circle cx="170" cy="12" r="5" class="grande" /><circle cx="226" cy="44" r="2.5" />
        <circle cx="278" cy="22" r="3.5" /><circle cx="310" cy="48" r="2.5" />
    </svg>
    <h1>La Constellation des Lutins</h1>
    <p class="sous-titre">Le classement de la borne d'arcade — département MMI</p>
</header>

<main>
    <section class="bloc podium-bloc">
        <h2>Les plus hautes étoiles</h2>
        <?php if (!$scores): ?>
            <p class="vide">Personne n'a encore gravi la tour. À toi de jouer sur la borne !</p>
        <?php else: ?>
        <ol class="podium">
            <?php foreach ($podium as $i => $score): ?>
            <li class="marche marche-<?= $i + 1 ?>">
                <span class="etoile" aria-hidden="true">★</span>
                <span class="rang"><?= $i + 1 ?></span>
                <span class="nom"><?= h($score['nom']) ?></span>
                <span class="points"><?= (int) $score['points'] ?> <small>pts</small></span>
                <span class="details">
                    <span class="salle <?= classe_etage($score['etage']) ?>">Salle <?= (int) $score['etage'] ?>-<?= (int) $score['salle'] ?></span>
                    <span class="temps"><?= format_temps((int) $score['temps']) ?></span>
                </span>
            </li>
            <?php endforeach; ?>
        </ol>
        <?php endif; ?>

        <?php if ($suite): ?>
        <table class="classement">
            <thead>
                <tr><th>Rang</th><th>Nom</th><th>Salle atteinte</th><th>Temps</th><th>Points</th></tr>
            </thead>
            <tbody>
            <?php foreach ($suite as $i => $score): ?>
                <tr>
                    <td class="rang"><?= $i + 4 ?></td>
                    <td class="nom"><?= h($score['nom']) ?></td>
                    <td><span class="salle <?= classe_etage($score['etage']) ?>"><?= (int) $score['etage'] ?>-<?= (int) $score['salle'] ?></span></td>
                    <td><?= format_temps((int) $score['temps']) ?></td>
                    <td class="points"><?= (int) $score['points'] ?></td>
                </tr>
            <?php endforeach; ?>
            </tbody>
        </table>
        <?php endif; ?>
    </section>

    <section class="bloc">
        <h2>La tour en chiffres</h2>
        <ul class="stats">
            <li><strong><?= (int) $s['partiesLancees'] ?></strong> parties lancées</li>
            <li><strong><?= (int) $s['partiesTerminees'] ?></strong> parties terminées</li>
            <li><strong><?= (int) $s['victoires'] ?></strong> étoiles sauvées</li>
            <li><strong><?= format_temps($dureeMoyenne) ?></strong> durée moyenne</li>
            <li><strong><?= (int) $s['meilleurEtage'] ?>-<?= (int) $s['meilleureSalle'] ?></strong> salle la plus haute</li>
        </ul>

        <h3>Jusqu'où montent les lutins</h3>
        <div class="tour" role="list">
            <?php for ($e = 4; $e >= 1; $e--): $n = (int) ($atteints[(string) $e] ?? 0); ?>
            <div class="niveau <?= classe_etage($e) ?>" role="listitem">
                <span class="nom-niveau">Étage <?= $e ?></span>
                <span class="jauge"><span style="width: <?= round($n / $maxAtteint * 100) ?>%"></span></span>
                <span class="nombre"><?= $n ?> <?= $n > 1 ? 'parties' : 'partie' ?></span>
            </div>
            <?php endfor; ?>
        </div>
    </section>
</main>

<footer class="pied">
    <p>Joue sur la borne d'arcade du département MMI · seul ou à deux</p>
</footer>
</body>
</html>
