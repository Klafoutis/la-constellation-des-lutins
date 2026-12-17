// Compteur d'images par seconde, chargé par index.html sur l'entrée de test d'Anatidae (dossier …-test)
// ou avec ?fps dans l'adresse. Il est ajouté par la page, pas par le jeu.
// - FPS : instantané, recalculé 4 fois par seconde.
// - moy 10 s : moyenne glissante sur les 10 dernières secondes, avec la pire image de cette période.
// - moy partie : moyenne depuis le chargement du jeu (les pauses de plus d'1 s, chargement ou onglet caché,
//   ne comptent pas).
(function () {
  var el = document.createElement("div");
  el.style.cssText = "position:fixed;right:8px;top:50%;z-index:10;pointer-events:none;" +
    "font:bold 20px/1.3 monospace;padding:6px 10px;border-radius:6px;background:rgba(0,0,0,.6);white-space:pre";
  document.body.appendChild(el);
  var FENETRE = 10000, PAUSE = 1000;
  var temps = [], durees = [];          // images des 10 dernières secondes
  var prec = 0, affiche = 0, instDebut = 0, instImages = 0, inst = 0;
  var totalImages = 0, totalTemps = 0;
  function couleur(f) { return f >= 55 ? "#8f8" : f >= 30 ? "#fd6" : "#f77"; }
  function tick(t) {
    requestAnimationFrame(tick);
    if (!prec) { prec = instDebut = affiche = t; return; }
    var dt = t - prec; prec = t;
    if (dt > PAUSE) { temps.length = durees.length = 0; instDebut = t; instImages = 0; return; }
    temps.push(t); durees.push(dt);
    while (temps.length && t - temps[0] > FENETRE) { temps.shift(); durees.shift(); }
    totalImages++; totalTemps += dt; instImages++;
    if (t - instDebut >= 250) { inst = instImages * 1000 / (t - instDebut); instDebut = t; instImages = 0; }
    if (t - affiche < 250) return;
    affiche = t;
    var somme = 0, pire = 0;
    for (var i = 0; i < durees.length; i++) { somme += durees[i]; if (durees[i] > pire) pire = durees[i]; }
    var moy = somme > 0 ? durees.length * 1000 / somme : 0;
    var partie = totalTemps > 0 ? totalImages * 1000 / totalTemps : 0;
    el.style.color = couleur(moy);
    el.textContent = Math.round(inst) + " FPS\n" +
      "moy 10 s  " + moy.toFixed(1) + "  (pire " + Math.round(pire) + " ms)\n" +
      "moy partie " + partie.toFixed(1) +
      (window.echelleRendu ? "\nrendu " + Math.round(window.echelleRendu * 100) + " %" : "");
  }
  requestAnimationFrame(tick);
})();
