# Kit de décors de l'étage 3 : la machinerie

Textures peintes à plat, 256 px par unité, tailles de la fiche du kit modulaire.

## Matériaux

- `E3_Barriere` et `E3_Barriere_B` : PNG transparents, matériau **Cutout** (alpha clip).
- `E3_Barriere_C` (barrière laser) : sa lueur est semi-transparente, il lui faut un matériau **Transparent**. C'est la seule pièce dans ce cas.
- Tout le reste : PNG opaques.

## Tuyaux

Les tuyaux de cuivre sont aux mêmes hauteurs sur toutes les pièces, pour continuer d'un mur à l'autre :

- murs hauts (`E3_Mur_*`) et piliers (`E3_Pilier*`) : tuyau du haut à 150 px, tuyau du bas à 632 px (sur 768) ;
- murs bas (`E3_MurBas_*`) : tuyau à 120 px (sur 256), à la même hauteur que le tuyau du bas des murs hauts.

Un futur mur avec porte doit garder ces hauteurs.

## Piliers

- Un pilier fait 0,5 × 0,5 unité. Il est engagé dans le mur et ne dépasse que de 0,125 unité devant, centré sur la jonction de deux murs.
- Vu en isométrique, il cache alors au plus 96 px de chaque mur. Les motifs des murs hauts (arches, médaillon, panneau, engrenages, étagères) restent entre 96 et 416 px, pour que le pilier ne passe jamais devant.
- Un pilier qui dépasse plus (par exemple centré sur la ligne du mur, 0,25 devant) cacherait jusqu'à 128 px et mordrait sur les motifs.
- Un futur mur (avec porte, etc.) garde cette zone libre : de 0 à 96 px et de 416 à 512 px, seulement le fond, les tuyaux et la végétation.

## Placement

- Une seule fois par salle : `E3_Sol_E` (flaque), `E3_Sol_F` (trappe).
- `E3_Sol_C` (lianes) : par plaques de quelques cases.
- `E3_Sol_D` (tôles cassées, avec un trou sur un tuyau) : une ou deux cases par salle, de préférence hors du centre du combat.
- Remplissage : `E3_Sol_A` surtout, un peu de `E3_Sol_B`.
- Murs bas, piliers, bords et marches : les variantes se mélangent librement.
