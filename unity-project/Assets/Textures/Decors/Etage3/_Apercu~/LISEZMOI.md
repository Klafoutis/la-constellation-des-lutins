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

## Placement

- Une seule fois par salle : `E3_Sol_E` (flaque), `E3_Sol_F` (trappe).
- `E3_Sol_C` (lianes) : par plaques de quelques cases.
- `E3_Sol_D` (carrelage) : pour paver toute une salle de labo, pas une case isolée.
- Remplissage : `E3_Sol_A` surtout, un peu de `E3_Sol_B`.
- Murs bas, piliers, bords et marches : les variantes se mélangent librement.
