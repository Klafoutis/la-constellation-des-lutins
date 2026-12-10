// Mention « version bêta » et QR code « Ton avis » dans le coin bas gauche de la borne (le coin bas droit affiche les FPS et la seed du jeu) (consigne du cours pour le 18/12 :
// indiquer que c'est une version bêta, et un QR code qui invite les joueurs à commenter le jeu).
// Le QR code renvoie vers la page avis/ du site du jeu. Son adresse vient de config-vps.json (à côté du jeu,
// jamais dans le dépôt) : « https://…/api/ » devient « https://…/avis/ ». Sans ce fichier, seule la mention bêta s'affiche.
(function () {
  "use strict";

  // ---------- Encodeur de QR code (mode octets, correction M), d'après la norme ISO 18004 ----------
  // Capacité en octets de données (correction M) et découpage en blocs, versions 1 à 10.
  var BLOCS = [null,
    { ec: 10, groupes: [[1, 16]] }, { ec: 16, groupes: [[1, 28]] }, { ec: 26, groupes: [[1, 44]] },
    { ec: 18, groupes: [[2, 32]] }, { ec: 24, groupes: [[2, 43]] }, { ec: 16, groupes: [[4, 27]] },
    { ec: 18, groupes: [[4, 31]] }, { ec: 22, groupes: [[2, 38], [2, 39]] }, { ec: 22, groupes: [[3, 36], [2, 37]] },
    { ec: 26, groupes: [[4, 43], [1, 44]] }];
  var ALIGNEMENTS = [null, [], [6, 18], [6, 22], [6, 26], [6, 30], [6, 34], [6, 22, 38], [6, 24, 42], [6, 26, 46], [6, 28, 50]];

  // Corps de Galois GF(256), polynôme 0x11D.
  var EXP = new Array(512), LOG = new Array(256);
  (function () { var x = 1; for (var i = 0; i < 255; i++) { EXP[i] = x; LOG[x] = i; x <<= 1; if (x & 256) x ^= 0x11D; } for (i = 255; i < 512; i++) EXP[i] = EXP[i - 255]; })();
  function mul(a, b) { return a === 0 || b === 0 ? 0 : EXP[LOG[a] + LOG[b]]; }

  function reedSolomon(donnees, n) {
    var gen = [1];
    for (var i = 0; i < n; i++) {
      var g = new Array(gen.length + 1).fill(0);
      for (var j = 0; j < gen.length; j++) { g[j] ^= gen[j]; g[j + 1] ^= mul(gen[j], EXP[i]); }
      gen = g;
    }
    var reste = donnees.slice().concat(new Array(n).fill(0));
    for (i = 0; i < donnees.length; i++) {
      var c = reste[i];
      if (c !== 0) for (j = 0; j < gen.length; j++) reste[i + j] ^= mul(gen[j], c);
    }
    return reste.slice(donnees.length);
  }

  function capacite(v) { var b = BLOCS[v], n = 0; b.groupes.forEach(function (g) { n += g[0] * g[1]; }); return n; }

  function codewords(octets) {
    var v = 1;
    while (v <= 10 && 4 + (v < 10 ? 8 : 16) + 8 * octets.length > 8 * capacite(v)) v++;
    if (v > 10) throw new Error("Adresse trop longue pour le QR code");
    var bits = [];
    function ajouter(valeur, n) { for (var i = n - 1; i >= 0; i--) bits.push((valeur >>> i) & 1); }
    ajouter(4, 4); // mode octets
    ajouter(octets.length, v < 10 ? 8 : 16);
    octets.forEach(function (o) { ajouter(o, 8); });
    var total = 8 * capacite(v);
    ajouter(0, Math.min(4, total - bits.length));
    while (bits.length % 8) bits.push(0);
    var donnees = [];
    for (var i = 0; i < bits.length; i += 8) { var o = 0; for (var j = 0; j < 8; j++) o = (o << 1) | bits[i + j]; donnees.push(o); }
    for (var k = 0; donnees.length < capacite(v); k++) donnees.push(k % 2 ? 0x11 : 0xEC);
    // Blocs, correction d'erreurs, puis entrelacement.
    var blocs = [], ecs = [], pos = 0, b = BLOCS[v];
    b.groupes.forEach(function (g) { for (var n = 0; n < g[0]; n++) { var d = donnees.slice(pos, pos + g[1]); pos += g[1]; blocs.push(d); ecs.push(reedSolomon(d, b.ec)); } });
    var sortie = [], max = Math.max.apply(null, blocs.map(function (d) { return d.length; }));
    for (i = 0; i < max; i++) blocs.forEach(function (d) { if (i < d.length) sortie.push(d[i]); });
    for (i = 0; i < b.ec; i++) ecs.forEach(function (e) { sortie.push(e[i]); });
    return { version: v, codewords: sortie };
  }

  function bitsFormat(masque) { // correction M = 00
    var d = (0 << 3) | masque, r = d << 10;
    for (var i = 14; i >= 10; i--) if ((r >>> i) & 1) r ^= 0x537 << (i - 10);
    return ((d << 10) | r) ^ 0x5412;
  }

  function bitsVersion(v) {
    var r = v << 12;
    for (var i = 17; i >= 12; i--) if ((r >>> i) & 1) r ^= 0x1F25 << (i - 12);
    return (v << 12) | r;
  }

  var MASQUES = [
    function (x, y) { return (x + y) % 2 === 0; }, function (x, y) { return y % 2 === 0; },
    function (x) { return x % 3 === 0; }, function (x, y) { return (x + y) % 3 === 0; },
    function (x, y) { return (Math.floor(x / 3) + Math.floor(y / 2)) % 2 === 0; },
    function (x, y) { return (x * y) % 2 + (x * y) % 3 === 0; },
    function (x, y) { return ((x * y) % 2 + (x * y) % 3) % 2 === 0; },
    function (x, y) { return ((x + y) % 2 + (x * y) % 3) % 2 === 0; }];

  function matrice(texte) {
    var octets = Array.from(new TextEncoder().encode(texte));
    var c = codewords(octets), v = c.version, n = 17 + 4 * v;
    var m = [], fixe = [];
    for (var y = 0; y < n; y++) { m.push(new Array(n).fill(false)); fixe.push(new Array(n).fill(false)); }
    function poser(x, y, noir) { m[y][x] = noir; fixe[y][x] = true; }

    function reperes(cx, cy) {
      for (var dy = -4; dy <= 4; dy++) for (var dx = -4; dx <= 4; dx++) {
        var x = cx + dx, y = cy + dy;
        if (x < 0 || y < 0 || x >= n || y >= n) continue;
        var d = Math.max(Math.abs(dx), Math.abs(dy));
        poser(x, y, d !== 2 && d !== 4);
      }
    }
    reperes(3, 3); reperes(n - 4, 3); reperes(3, n - 4);
    for (var i = 8; i < n - 8; i++) { poser(i, 6, i % 2 === 0); poser(6, i, i % 2 === 0); }
    var al = ALIGNEMENTS[v];
    al.forEach(function (ay, a) { al.forEach(function (ax, b) {
      if ((a === 0 && b === 0) || (a === 0 && b === al.length - 1) || (a === al.length - 1 && b === 0)) return;
      for (var dy = -2; dy <= 2; dy++) for (var dx = -2; dx <= 2; dx++) poser(ax + dx, ay + dy, Math.max(Math.abs(dx), Math.abs(dy)) !== 1);
    }); });

    function format(masque) {
      var f = bitsFormat(masque);
      for (var i = 0; i <= 5; i++) poser(8, i, ((f >>> i) & 1) === 1);
      poser(8, 7, ((f >>> 6) & 1) === 1); poser(8, 8, ((f >>> 7) & 1) === 1); poser(7, 8, ((f >>> 8) & 1) === 1);
      for (i = 9; i < 15; i++) poser(14 - i, 8, ((f >>> i) & 1) === 1);
      for (i = 0; i < 8; i++) poser(n - 1 - i, 8, ((f >>> i) & 1) === 1);
      for (i = 8; i < 15; i++) poser(8, n - 15 + i, ((f >>> i) & 1) === 1);
      poser(8, n - 8, true); // module toujours noir
    }
    format(0); // réserve les zones de format
    if (v >= 7) {
      var vb = bitsVersion(v);
      for (i = 0; i < 18; i++) {
        var bit = ((vb >>> i) & 1) === 1, a2 = n - 11 + (i % 3), b2 = Math.floor(i / 3);
        poser(a2, b2, bit); poser(b2, a2, bit);
      }
    }

    // Données en zigzag, par colonnes de 2 en partant du coin bas droit.
    var k = 0, total = c.codewords.length * 8;
    for (var droite = n - 1; droite >= 1; droite -= 2) {
      if (droite === 6) droite = 5;
      for (var t = 0; t < n; t++) for (var j = 0; j < 2; j++) {
        var x = droite - j, monte = ((droite + 1) & 2) === 0, yy = monte ? n - 1 - t : t;
        if (!fixe[yy][x] && k < total) { m[yy][x] = ((c.codewords[k >>> 3] >>> (7 - (k & 7))) & 1) === 1; k++; }
      }
    }

    // Choix du masque le moins pénalisé.
    var meilleur = null, scoreMin = Infinity;
    for (var mq = 0; mq < 8; mq++) {
      var essai = m.map(function (l) { return l.slice(); });
      for (y = 0; y < n; y++) for (x = 0; x < n; x++) if (!fixe[y][x] && MASQUES[mq](x, y)) essai[y][x] = !essai[y][x];
      var sauve = m; m = essai; format(mq); m = sauve;
      var s = penalite(essai, n);
      if (s < scoreMin) { scoreMin = s; meilleur = essai; }
    }
    return meilleur;
  }

  function penalite(m, n) {
    var s = 0, x, y, noirs = 0;
    for (var sens = 0; sens < 2; sens++) for (var a = 0; a < n; a++) {
      var suite = 1, ligne = [];
      for (var b = 0; b < n; b++) ligne.push(sens ? m[b][a] : m[a][b]);
      for (b = 1; b < n; b++) {
        if (ligne[b] === ligne[b - 1]) { suite++; if (suite === 5) s += 3; else if (suite > 5) s++; } else suite = 1;
      }
      var chaine = ligne.map(function (v) { return v ? "1" : "0"; }).join("");
      s += 40 * ((chaine.match(/(?=10111010000)/g) || []).length + (chaine.match(/(?=00001011101)/g) || []).length);
    }
    for (y = 0; y < n - 1; y++) for (x = 0; x < n - 1; x++) { var c = m[y][x]; if (c === m[y][x + 1] && c === m[y + 1][x] && c === m[y + 1][x + 1]) s += 3; }
    for (y = 0; y < n; y++) for (x = 0; x < n; x++) if (m[y][x]) noirs++;
    return s + 10 * Math.floor(Math.abs(noirs * 20 - n * n * 10) / (n * n));
  }

  function dessiner(texte, taille) {
    var m = matrice(texte), n = m.length, marge = 4, cote = n + 2 * marge;
    var canvas = document.createElement("canvas");
    canvas.width = canvas.height = taille;
    var ctx = canvas.getContext("2d"), module = taille / cote;
    ctx.fillStyle = "#fff"; ctx.fillRect(0, 0, taille, taille);
    ctx.fillStyle = "#000";
    for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) if (m[y][x])
      ctx.fillRect(Math.floor((x + marge) * module), Math.floor((y + marge) * module), Math.ceil(module), Math.ceil(module));
    return canvas;
  }

  // ---------- Bloc affiché sur la borne ----------
  var style = document.createElement("style");
  style.textContent =
    "#beta{position:fixed;left:24px;bottom:24px;z-index:10;pointer-events:none;display:flex;flex-direction:column;" +
    "align-items:center;gap:8px;font:700 16px/1.2 'Segoe UI',system-ui,sans-serif;color:#fff;text-align:center}" +
    "#beta .badge{padding:4px 12px;border-radius:6px;background:#f2bf40;color:#241a33;letter-spacing:.12em;text-transform:uppercase}" +
    "#beta canvas{display:block;border-radius:8px;box-shadow:0 4px 14px rgba(0,0,0,.5)}" +
    "#beta .appel{text-shadow:0 2px 4px #000}";
  document.head.appendChild(style);

  var bloc = document.createElement("div");
  bloc.id = "beta";
  bloc.innerHTML = '<span class="badge">Version bêta</span>';
  document.body.appendChild(bloc);

  fetch("config-vps.json", { cache: "no-store" })
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (config) {
      if (!config || typeof config.url !== "string" || !/\/api\/?$/.test(config.url)) return;
      var adresse = config.url.replace(/\/api\/?$/, "/avis/");
      window.adresseAvis = adresse; // pour vérifier le QR code dans la console
      bloc.appendChild(dessiner(adresse, 132));
      var appel = document.createElement("span");
      appel.className = "appel";
      appel.textContent = "Ton avis sur le jeu ?";
      bloc.appendChild(appel);
    })
    .catch(function () { /* pas de site : seulement la mention bêta */ });

  window.qrMatrice = matrice; // tests
})();
