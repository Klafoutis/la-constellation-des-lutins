# Tombeau à gisant (crypte des bâtisseurs, étage 1), style KayKit : formes massives à facettes, chanfreins francs.
# Cuve sur une plinthe, couvercle débordant, gisant d'un bâtisseur allongé (mains jointes sur une épée, tête sur un
# coussin), mousse à facettes. Repère Blender : z en haut, long selon y (tête vers +y). 1.2 x 2.4 x 0.8 m (cuve).
# Usage : blender -b --factory-startup -P tombeau.py -- apercu.png [sortie.fbx]
import sys, os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, sphere, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/tombeau.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
Z = 0.8   # dessus du couvercle

L.reset()
racine = L.vide("Tombeau")
cuve = [B(1.3, 2.5, 0.12, 0.03, (1, 1), True),                                         # plinthe
        T(B(1.1, 2.3, 0.56, 0.03, (1, 1), True), (0, 0, 0.12)),                        # cuve
        T(B(1.26, 2.46, 0.12, 0.03, (1, 1), True), (0, 0, 0.68))]                       # couvercle
for y in (-0.6, 0.0, 0.6):                                                               # panneaux en creux
    for s in (-1, 1):
        cuve.append(T(B(0.04, 0.4, 0.3, 0.0), (s * 0.55, y, 0.25)))
cuve.append(T(B(0.6, 0.04, 0.3, 0.0), (0, -1.15, 0.25)))
g = [T(B(0.56, 0.34, 0.1, 0.03), (0, 0.95, Z)),                                      # coussin
     T(sphere(0.18, 8, 6, 0.95, 1.05, 0.9), (0, 0.88, Z + 0.24)),                       # tête
     T(B(0.72, 0.45, 0.24, 0.06, (0.85, 0.9), True), (0, 0.48, Z)),                     # épaules et buste
     T(B(0.62, 1.0, 0.2, 0.06, (0.75, 0.9), True), (0, -0.25, Z)),                      # robe
     T(B(0.26, 0.22, 0.16, 0.04), (0, 0.32, Z + 0.24)),                                 # mains jointes
     T(B(0.1, 1.0, 0.06, 0.02), (0, -0.25, Z + 0.22)),                                  # lame de l'épée
     T(B(0.42, 0.1, 0.08, 0.02), (0, 0.26, Z + 0.22)),                                  # garde
     T(B(0.1, 0.22, 0.08, 0.02), (0, 0.4, Z + 0.24))]                                   # poignée
for s in (-1, 1):
    g.append(T(B(0.2, 0.16, 0.24, 0.04, (0.8, 0.8), True), (s * 0.14, -0.84, Z)))       # pieds dressés
ob = L.objet("Pierre", L.fusionner(*cuve), racine); L.plat(ob)
L.peindre(ob, L.PIERRE_SOMBRE, 0.0, Z, clair=0.15, sombre=0.75)
ob_g = L.objet("Gisant", L.fusionner(*g), racine); L.plat(ob_g)
L.peindre(ob_g, L.PIERRE, Z, Z + 0.4, clair=0.15, sombre=0.6)
L.mousse_nappes(ob, [((-0.5, -1.0), 0.35), ((0.5, 0.8), 0.3), ((0.55, -0.3), 0.25)], graine=4, epaisseur=0.025,
                boite=(0.63, 1.23, Z), segs=12, rangs=3, facettes=True, coulure=0.12)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=380, vues=2, yaw=35, pitch=35, marge=0.8)
if FBX: L.exporter(FBX)
