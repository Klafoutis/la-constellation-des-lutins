<?php
// Proxy du jeu (remplace celui d'Anatidae sur la borne) : le jeu appelle « /proxy?url=<adresse de l'API> ».
// Ici, le jeu et l'API sont sur le même serveur : seules les adresses de cet hôte, sous /api/, sont transmises
// (sinon n'importe qui pourrait se servir du proxy pour attaquer d'autres sites).
header('Content-Type: application/json; charset=utf-8');

$cible = (string)($_GET['url'] ?? '');
$p = parse_url($cible);
$hote = strtolower($_SERVER['HTTP_HOST'] ?? '');
if (!$p || !in_array($p['scheme'] ?? '', ['http', 'https'], true)
    || strtolower(($p['host'] ?? '') . (isset($p['port']) ? ':' . $p['port'] : '')) !== $hote
    || !preg_match('#/api/?$#', $p['path'] ?? '')) {
    http_response_code(400);
    echo '{"erreur":"adresse refusee"}';
    exit;
}

// L'API est sur ce serveur : on l'appelle en local pour éviter un détour par le réseau et les soucis de certificat.
$ch = curl_init($cible);
$options = [
    CURLOPT_RETURNTRANSFER => true,
    CURLOPT_TIMEOUT => 8,
    CURLOPT_FOLLOWLOCATION => false,
];
if (($_SERVER['REQUEST_METHOD'] ?? 'GET') === 'POST') {
    $options[CURLOPT_POST] = true;
    $options[CURLOPT_POSTFIELDS] = file_get_contents('php://input');
    $options[CURLOPT_HTTPHEADER] = ['Content-Type: application/json'];
}
curl_setopt_array($ch, $options);
$corps = curl_exec($ch);
if ($corps === false) {
    http_response_code(502);
    echo '{"erreur":"api injoignable"}';
    exit;
}
http_response_code((int)curl_getinfo($ch, CURLINFO_RESPONSE_CODE));
echo $corps;
