# Kit de décors de l'étage 2 : les terriers

Maison de lutin creusée dans la roche (planchers, poutres, tapis, poteries) et galeries de mine (terre battue, rails, étais, lanternes).
Textures peintes à plat, 256 px par unité, tailles de la fiche du kit modulaire.

## Palette

Bois miel `#C8873F`, poutres `#5A3A22`, terre cuite `#B8603A`, roche `#7A6656`, terre battue `#70523A`, tapis rouge brique `#A83A2C` et ocre `#CE963A`, lanternes `#FFCE60`.

## Matériaux

- `E2_Barriere` (barrière de mine), `E2_Barriere_B` (palissade) et `E2_Barriere_C` (claie tressée) : PNG transparents, matériau **Cutout** (alpha clip).
- Les barrières sont en bois sombre cerné de noir, avec des parties claires (bandes rouges et crème, pointes taillées, osier clair) : elles doivent rester lisibles sur le plancher miel comme sur la terre battue. Une future barrière garde ce contraste.
- Tout le reste : PNG opaques.

## Hauteurs communes

- Murs hauts : poutre en haut (0-72 px), lambris de bois sous une cimaise (548-574 px sur 768), plinthe sombre (748-768).
- Murs bas : la poutre de chapeau finit à 196 px du sol, à la même hauteur que la cimaise des murs hauts. Le lambris continue donc d'un mur haut à un mur bas dans les coins.
- Les murs bas ont tous un demi-poteau à chaque bord : deux murs bas côte à côte forment un poteau entier à la jonction, quelle que soit la variante.

## Piliers

- Un pilier fait 0,5 × 0,5 unité, engagé dans le mur : il ne dépasse que de 0,125 unité devant, centré sur la jonction de deux murs.
- Les motifs des murs hauts restent entre 96 et 416 px, pour que le pilier ne passe jamais devant.

## Placement

- Une seule fois par salle : `E2_Sol_C` (tapis rond), à poser au centre.
- Galeries : `E2_Sol_F` (terre battue) en remplissage, `E2_Sol_E` (rails) posé en file pour faire une voie (les rails vont d'un bord à l'autre, dans le sens de la hauteur de la texture ; tourner la dalle de 90° pour une voie dans l'autre sens).
- `E2_Sol_D` (plancher arraché sur la terre) : une ou deux cases, pour passer du plancher à la galerie.
- Remplissage du plancher : `E2_Sol_A` surtout, un peu de `E2_Sol_B`.
- `E2_Mur_D` (galerie éboulée) : un trou bouché par des pierres, ce n'est pas un passage. Le garder loin des vraies portes pour ne pas tromper le joueur.
- Murs hauts : alterner les variantes ; côté maison `Mur_A`, `Mur_C`, `Mur_F`, côté mine `Mur_B`, `Mur_D`, `Mur_E`.
- Murs bas, piliers, bords et marches : les variantes se mélangent librement (`MurBas_C` roche et `MurBas_D` rondins plutôt côté mine).
