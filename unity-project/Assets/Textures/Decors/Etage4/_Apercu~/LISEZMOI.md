# Kit de décors de l'étage 4 : le temple céleste

Textures peintes à plat, 256 px par unité, tailles de la fiche du kit modulaire.

## Matériaux

- `E4_Barriere`, `E4_Barriere_B` et `E4_Barriere_C` : PNG transparents, matériau **Cutout** (alpha clip).
- Tout le reste : PNG opaques.
- Le marbre est clair : vérifier en jeu qu'il ne brûle pas au blanc avec la lumière de la tour (réglable dans le back-office).

## Piliers

- Un pilier fait 0,5 × 0,5 unité. Il est engagé dans le mur et ne dépasse que de 0,125 unité devant, centré sur la jonction de deux murs.
- Vu en isométrique, il cache alors au plus 96 px de chaque mur. Les motifs des murs hauts (arches, médaillon, panneau, engrenages, étagères) restent entre 96 et 416 px, pour que le pilier ne passe jamais devant.
- Un pilier qui dépasse plus (par exemple centré sur la ligne du mur, 0,25 devant) cacherait jusqu'à 128 px et mordrait sur les motifs.
- Un futur mur (avec porte, etc.) garde cette zone libre : de 0 à 96 px et de 416 à 512 px, seulement le fond, les tuyaux et la végétation.

## Placement

- Une seule fois par salle : `E4_Sol_C` (grande étoile), à poser au centre.
- `E4_Sol_E` (dalles fendues) : quelques cases, pas plus.
- Remplissage : `E4_Sol_A`, `E4_Sol_B` et `E4_Sol_D` (marbre uni) mélangés.
- Murs hauts : alterner les variantes ; éviter deux murs identiques côte à côte.
- Murs bas, piliers, bords et marches : les variantes se mélangent librement.
