# La Constellation des Lutins — consignes de travail

Jeu vidéo de borne d'arcade (Unity, built-in render pipeline, build WebGL), projet de fin d'étude.
Le projet Unity est dans `unity-project/` ; MCP for Unity est disponible pour la scène et la console.

## Règles
- Répondre en français.
- Ne jamais commiter ni pousser sans demande explicite de Roman. Branche de base : `develop`.
- Commits et PR : aucune mention de Claude (pas de `Co-Authored-By`, pas de « Generated with Claude Code »).
- Ne pas inclure dans les commits : les modifications de `Assets/TextMesh Pro/`, `Packages/manifest.json` et
  `Packages/packages-lock.json` (MCP Unity local), `unity-project.slnx`.
- Ne jamais recompiler (scripts .cs) pendant que Unity est en Play : vérifier `EditorApplication.isPlaying`
  avant ; si Play tourne, attendre ou demander d'arrêter Play.
- Captures d'écran et vérification des 30 seeds (menu « Monde > Vérifier la génération de l'étage (en Play) », ou
  « … des étages 1 et 2 » ; progressive : une seed par image, résultat dans la console à la fin)
  uniquement au moment d'un commit, pas à chaque retouche. En cours de travail : compiler et lire la console.
- Prefabs de salles dans `Assets/Prefabs/Salles/EtageN/` (spéciales dans `Speciales/`), retouchés à la main :
  ne jamais lancer « Reconstruire … (écrase les prefabs) » sans accord.
- Quand on retouche une salle, garder à jour les `zonesBloquees` de son `ModeleSalle` (pas de porte ni d'ennemi
  sur un obstacle ou du vide).

## Architecture de la génération (`Assets/Scripts/Monde/Generation/`)
- `GenerateurEtage` (sur l'objet Etage) tire les salles d'une `BanqueSalles` (`Assets/Data/Salles/`) et les
  enchaîne par des couloirs dans une direction principale (cap +z ou +x) : hall d'entrée, 10 salles, marchand,
  boss. Il construit sols, murs et portes ; seed par partie.
- `ModeleSalle` (racine d'un prefab) : rectangles du sol, zones bloquées, coffre ; les murs n'y sont pas.
- `BrouillardEtage` montre ou cache chaque `ZoneEtage` (salle, couloir) quand un lutin y entre.
- Roche : un plan dessiné en fond (shader `Assets/Shaders/RocheFond.shader`), la scène découverte passe par-dessus.
- Murs : caméra yaw 45°, pitch 40° vers +x +z. Côté caméra (-x, -z) bas (1 m), sinon hauts (3 m). Un mur droit a
  une seule hauteur ; dos à dos avec un autre espace il est bas ; s'il cache assez de sol d'un espace (4 m, 8 m²)
  il s'abaisse quand celui-ci est découvert ; un pan aligné sur un mur bas ou abaissé suit sa hauteur.

## Astuces MCP for Unity
- `execute_code` compile en C# 6 (CodeDom) : accéder aux types du jeu par réflexion sur les assemblies,
  `UnityEngine.Object.FindObjectOfType(type)` (`Object` seul est ambigu).
- Après modification de scripts : `refresh_unity` (mode force, compile request) puis lire la console.
- L'écran titre met `Time.timeScale = 0` : le remettre à 1 pour tester.
- Captures (`manage_camera` screenshot) : dossier projet `Captures`, à déplacer hors du projet ensuite,
  puis supprimer `Captures` et `Captures.meta`.
