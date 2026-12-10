<?php
// Site public du jeu (T64, T65) : meilleurs scores et statistiques des parties jouées sur la borne.
// Direction artistique : on descend la tour, un décor par étage, d'après les moodboards de la créa :
//   étage 4 — palais de cristal, ciel pastel, arches blanches  → titre et podium
//   étage 3 — machinerie, tuyaux de cuivre, lueurs vertes     → classement
//   étage 2 — terriers en bois, porte ronde, lanternes        → statistiques
//   étage 1 — ruines moussues, dalles de pierre, lucioles      → jusqu'où montent les lutins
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
    return 'e' . max(1, min(4, (int) $etage));
}
?>
<!DOCTYPE html>
<html lang="fr">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>La Constellation des Lutins — Classement de la borne</title>
    <meta name="description" content="Les meilleurs lutins de la borne d'arcade du département MMI.">
    <link rel="preconnect" href="https://fonts.googleapis.com">
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
    <link href="https://fonts.googleapis.com/css2?family=Cinzel+Decorative:wght@700&family=Cinzel:wght@600;800&family=Nunito:wght@400;700;800&display=swap" rel="stylesheet">
    <link rel="stylesheet" href="style.css?v=<?= filemtime(__DIR__ . '/style.css') ?>">
</head>
<body class="tour">

<!-- ============ ÉTAGE 4 : palais de cristal ============ -->
<section class="etage etage-4">
    <svg class="arches" viewBox="0 0 1200 420" preserveAspectRatio="xMidYMax slice" aria-hidden="true">
        <defs>
            <linearGradient id="rayon" x1="0" y1="0" x2="1" y2="1">
                <stop offset="0" stop-color="#fff" stop-opacity=".7"/><stop offset="1" stop-color="#fff" stop-opacity="0"/>
            </linearGradient>
        </defs>
        <g fill="#f4efff" stroke="#6b5ca8" stroke-width="3">
            <path d="M40 420 V170 Q40 90 120 90 Q200 90 200 170 V420 Z"/>
            <path d="M260 420 V140 Q260 50 350 50 Q440 50 440 140 V420 Z"/>
            <path d="M760 420 V140 Q760 50 850 50 Q940 50 940 140 V420 Z"/>
            <path d="M1000 420 V170 Q1000 90 1080 90 Q1160 90 1160 170 V420 Z"/>
        </g>
        <g fill="#cfe6ff" opacity=".9">
            <path d="M62 420 V176 Q62 112 120 112 Q178 112 178 176 V420 Z"/>
            <path d="M282 420 V146 Q282 72 350 72 Q418 72 418 146 V420 Z"/>
            <path d="M782 420 V146 Q782 72 850 72 Q918 72 918 146 V420 Z"/>
            <path d="M1022 420 V176 Q1022 112 1080 112 Q1138 112 1138 176 V420 Z"/>
        </g>
        <polygon points="300,0 520,0 760,420 470,420" fill="url(#rayon)" opacity=".55"/>
        <polygon points="760,0 880,0 1080,420 930,420" fill="url(#rayon)" opacity=".35"/>
    </svg>

    <svg class="cristaux cristaux-g" viewBox="0 0 220 260" aria-hidden="true">
        <g stroke="#3d2f6b" stroke-width="3" stroke-linejoin="round">
            <polygon points="70,250 50,90 95,20 130,95 120,250" fill="#b9a6ff"/>
            <polygon points="95,20 130,95 120,250 98,250" fill="#8d77e6"/>
            <polygon points="130,250 140,140 175,95 200,150 190,250" fill="#9fd8ff"/>
            <polygon points="175,95 200,150 190,250 172,250" fill="#6fb4ef"/>
            <polygon points="10,250 18,180 40,150 58,190 52,250" fill="#ffc6ec"/>
        </g>
        <polygon points="62,110 82,50 88,62 70,140" fill="#fff" opacity=".7"/>
    </svg>
    <svg class="cristaux cristaux-d" viewBox="0 0 220 260" aria-hidden="true">
        <g stroke="#3d2f6b" stroke-width="3" stroke-linejoin="round">
            <polygon points="150,250 170,70 125,10 90,85 100,250" fill="#9fd8ff"/>
            <polygon points="125,10 90,85 100,250 122,250" fill="#6fb4ef"/>
            <polygon points="20,250 30,160 60,120 85,170 80,250" fill="#b9a6ff"/>
            <polygon points="60,120 85,170 80,250 62,250" fill="#8d77e6"/>
            <polygon points="165,250 175,200 195,180 212,210 205,250" fill="#ffc6ec"/>
        </g>
        <polygon points="150,95 135,40 128,52 142,120" fill="#fff" opacity=".7"/>
    </svg>

    <header class="entete">
        <p class="plaque-etage">Étage 4</p>
        <h1>La Constellation<br>des Lutins</h1>
        <p class="sous-titre">Le classement de la borne d'arcade du département MMI</p>
    </header>

    <div class="contenu">
        <h2 class="titre-cristal">Les plus hautes étoiles</h2>
        <?php if (!$scores): ?>
            <p class="vide">Personne n'a encore gravi la tour. À toi de jouer sur la borne !</p>
        <?php else: ?>
        <ol class="podium">
            <?php foreach ($podium as $i => $score): ?>
            <li class="gemme gemme-<?= $i + 1 ?>">
                <span class="etoile" aria-hidden="true">★</span>
                <span class="rang"><?= $i + 1 ?><sup><?= $i === 0 ? 'er' : 'e' ?></sup></span>
                <span class="nom"><?= h($score['nom']) ?></span>
                <span class="points"><?= (int) $score['points'] ?> pts</span>
                <span class="details">Salle <?= (int) $score['etage'] ?>-<?= (int) $score['salle'] ?> · <?= format_temps((int) $score['temps']) ?></span>
            </li>
            <?php endforeach; ?>
        </ol>
        <?php endif; ?>
    </div>
</section>

<!-- ============ ÉTAGE 3 : machinerie ============ -->
<section class="etage etage-3">
    <svg class="tuyaux" viewBox="0 0 1200 120" preserveAspectRatio="none" aria-hidden="true">
        <defs>
            <linearGradient id="cuivre" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0" stop-color="#f0a46c"/><stop offset=".45" stop-color="#b5653a"/><stop offset="1" stop-color="#5a2a14"/>
            </linearGradient>
            <linearGradient id="violet" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0" stop-color="#9a7cb0"/><stop offset=".5" stop-color="#5e4570"/><stop offset="1" stop-color="#2c1f36"/>
            </linearGradient>
        </defs>
        <rect x="0" y="18" width="1200" height="34" fill="url(#violet)" stroke="#1a1020" stroke-width="3"/>
        <rect x="0" y="66" width="1200" height="22" fill="url(#cuivre)" stroke="#2a1208" stroke-width="3"/>
        <g fill="url(#cuivre)" stroke="#2a1208" stroke-width="3">
            <rect x="180" y="10" width="26" height="50" rx="4"/><rect x="520" y="10" width="26" height="50" rx="4"/>
            <rect x="900" y="10" width="26" height="50" rx="4"/><rect x="360" y="60" width="18" height="34" rx="3"/>
            <rect x="760" y="60" width="18" height="34" rx="3"/><rect x="1080" y="60" width="18" height="34" rx="3"/>
        </g>
        <g class="voyants">
            <circle cx="640" cy="35" r="9" fill="#7dffb0" stroke="#10301e" stroke-width="3"/>
            <circle cx="1010" cy="35" r="9" fill="#7dffb0" stroke="#10301e" stroke-width="3"/>
            <circle cx="90" cy="35" r="9" fill="#7dffb0" stroke="#10301e" stroke-width="3"/>
        </g>
    </svg>

    <div class="contenu">
        <p class="plaque-etage">Étage 3</p>
        <div class="panneau-metal">
            <span class="rivet r1"></span><span class="rivet r2"></span><span class="rivet r3"></span><span class="rivet r4"></span>
            <h2>Le classement</h2>
            <?php if (!$suite && !$scores): ?>
                <p class="vide">Le registre est vide.</p>
            <?php elseif (!$suite): ?>
                <p class="vide">Seuls les trois premiers ont gravé leur nom pour l'instant.</p>
            <?php else: ?>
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
                        <td class="temps"><?= format_temps((int) $score['temps']) ?></td>
                        <td class="points"><?= (int) $score['points'] ?></td>
                    </tr>
                <?php endforeach; ?>
                </tbody>
            </table>
            <?php endif; ?>
        </div>
    </div>
</section>

<!-- ============ ÉTAGE 2 : terriers en bois ============ -->
<section class="etage etage-2">
    <svg class="porte-ronde" viewBox="0 0 200 220" aria-hidden="true">
        <circle cx="100" cy="110" r="96" fill="#7a4a24" stroke="#2a160a" stroke-width="5"/>
        <circle cx="100" cy="110" r="78" fill="#3f7a4a" stroke="#2a160a" stroke-width="4"/>
        <g stroke="#2c5a35" stroke-width="3"><line x1="22" y1="110" x2="178" y2="110"/><line x1="100" y1="32" x2="100" y2="188"/></g>
        <circle cx="100" cy="110" r="11" fill="#f2c04a" stroke="#2a160a" stroke-width="4"/>
    </svg>
    <svg class="lanterne lanterne-g" viewBox="0 0 60 120" aria-hidden="true">
        <line x1="30" y1="0" x2="30" y2="30" stroke="#2a160a" stroke-width="3"/>
        <circle cx="30" cy="70" r="34" fill="#ffb347" opacity=".25"/>
        <rect x="14" y="42" width="32" height="50" rx="6" fill="#ffd27a" stroke="#2a160a" stroke-width="4"/>
        <rect x="10" y="32" width="40" height="12" rx="3" fill="#5a3418" stroke="#2a160a" stroke-width="3"/>
        <rect x="12" y="90" width="36" height="10" rx="3" fill="#5a3418" stroke="#2a160a" stroke-width="3"/>
    </svg>
    <svg class="lanterne lanterne-d" viewBox="0 0 60 120" aria-hidden="true">
        <line x1="30" y1="0" x2="30" y2="30" stroke="#2a160a" stroke-width="3"/>
        <circle cx="30" cy="70" r="34" fill="#ffb347" opacity=".25"/>
        <rect x="14" y="42" width="32" height="50" rx="6" fill="#ffd27a" stroke="#2a160a" stroke-width="4"/>
        <rect x="10" y="32" width="40" height="12" rx="3" fill="#5a3418" stroke="#2a160a" stroke-width="3"/>
        <rect x="12" y="90" width="36" height="10" rx="3" fill="#5a3418" stroke="#2a160a" stroke-width="3"/>
    </svg>

    <div class="contenu">
        <p class="plaque-etage">Étage 2</p>
        <h2 class="titre-bois">La tour en chiffres</h2>
        <ul class="ecriteaux">
            <li><strong><?= (int) $s['partiesLancees'] ?></strong> parties lancées</li>
            <li><strong><?= (int) $s['partiesTerminees'] ?></strong> parties terminées</li>
            <li><strong><?= (int) $s['victoires'] ?></strong> étoiles sauvées</li>
            <li><strong><?= format_temps($dureeMoyenne) ?></strong> durée moyenne</li>
            <li><strong><?= (int) $s['meilleurEtage'] ?>-<?= (int) $s['meilleureSalle'] ?></strong> salle la plus haute</li>
        </ul>
    </div>
</section>

<!-- ============ ÉTAGE 1 : ruines moussues ============ -->
<section class="etage etage-1">
    <div class="lucioles" aria-hidden="true"><i></i><i></i><i></i><i></i><i></i><i></i><i></i><i></i></div>
    <div class="contenu">
        <p class="plaque-etage">Étage 1</p>
        <h2 class="titre-pierre">Jusqu'où montent les lutins</h2>
        <div class="pile" role="list">
            <?php for ($e = 4; $e >= 1; $e--): $n = (int) ($atteints[(string) $e] ?? 0); ?>
            <div class="bloc-pierre e<?= $e ?>" role="listitem">
                <span class="nom-niveau">Étage <?= $e ?></span>
                <span class="jauge"><span style="width: <?= round($n / $maxAtteint * 100) ?>%"></span></span>
                <span class="nombre"><?= $n ?> <?= $n > 1 ? 'parties' : 'partie' ?></span>
            </div>
            <?php endfor; ?>
        </div>
    </div>
    <svg class="mousse" viewBox="0 0 1200 90" preserveAspectRatio="none" aria-hidden="true">
        <path d="M0 90 V55 Q40 30 80 50 Q120 20 170 45 Q210 25 260 48 Q300 30 350 52 Q400 22 450 46 Q500 28 550 50 Q600 18 660 47 Q700 30 750 52 Q800 24 850 48 Q900 30 950 50 Q1000 20 1050 46 Q1100 30 1150 50 Q1180 40 1200 50 V90 Z" fill="#4f7a2c" stroke="#1d2a10" stroke-width="3"/>
        <g fill="#f2d14a"><circle cx="140" cy="40" r="5"/><circle cx="480" cy="36" r="5"/><circle cx="820" cy="38" r="5"/><circle cx="1110" cy="40" r="5"/></g>
    </svg>
    <footer class="pied">Joue sur la borne d'arcade du département MMI · seul ou à deux · <a href="avis/">Donne ton avis</a></footer>
</section>

</body>
</html>
