// Résolution de rendu adaptative : le jeu vise 60 images par seconde.
// Mesures (Chrome, PC du projet, salle d'entrée de l'étage 1) : le coût vient surtout du nombre de pixels
// (≈ 20 FPS en 1920 × 1080, ≈ 37 FPS à 75 %). La page baisse donc la résolution de calcul quand le jeu rame
// et la remonte quand il a de la marge. L'image reste affichée en 1920 × 1080 (agrandie si besoin).
// - Sous 55 FPS pendant 2 s : −10 % (jusqu'à 60 % au minimum).
// - À 58 FPS ou plus pendant 5 s : +5 % (jusqu'à 100 %). Si cette hausse fait retomber sous 55,
//   on redescend et on ne réessaie pas avant 20 s.
// Adresse : ?res=0.75 fixe la résolution (pas d'adaptation), ?adapt=0 garde 100 %.
// window.echelleRendu donne l'échelle actuelle (affichée par le compteur de l'entrée de test).
window.ResolutionAdaptative = function (unityInstance) {
  var MIN = 0.6, MAX = 1, BAS = 55, HAUT = 58;
  var fixe = parseFloat((location.search.match(/[?&]res=([0-9.]+)/) || [])[1]);
  var adapte = !fixe && !/[?&]adapt=0/.test(location.search);
  var echelle = fixe || 1;
  function appliquer(e) {
    echelle = Math.round(Math.min(MAX, Math.max(MIN, e)) * 100) / 100;
    unityInstance.Module.devicePixelRatio = echelle;
    window.echelleRendu = echelle;
  }
  appliquer(echelle);
  if (!adapte) return;

  var prec = 0, debut = 0, images = 0, bonnes = 0, mauvaises = 0, derniereHausse = -1e9, bloqueJusqua = 0;
  function tick(t) {
    requestAnimationFrame(tick);
    if (!prec) { prec = debut = t; return; }
    var dt = t - prec; prec = t;
    if (dt > 250) { debut = t; images = 0; return; } // chargement, onglet caché : on ne juge pas
    images++;
    if (t - debut < 1000) return;
    var fps = images * 1000 / (t - debut);
    debut = t; images = 0;
    if (fps < BAS) {
      bonnes = 0;
      if (++mauvaises >= 2 && echelle > MIN) {
        mauvaises = 0;
        if (t - derniereHausse < 4000) bloqueJusqua = t + 20000; // la dernière hausse était de trop
        appliquer(echelle - 0.1);
      }
    } else if (fps >= HAUT) {
      mauvaises = 0;
      bonnes++;
      if (bonnes >= 5 && echelle < MAX && t >= bloqueJusqua) {
        appliquer(echelle + 0.05);
        derniereHausse = t;
        bonnes = 0;
      }
    } else bonnes = mauvaises = 0;
  }
  requestAnimationFrame(tick);
};
