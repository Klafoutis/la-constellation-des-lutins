# Socle de statue (étage 1), dans le style des assets KayKit : bloc massif à facettes (ombrage plat), chanfreins
# francs, une marche à la base et un rebord en haut. Mousse à facettes sur le dessus.
# Repère Blender : z en haut, base en z = 0. 1.4 x 1.4 x 0.4 m (comme dans le jeu).
# Usage : blender -b --factory-startup -P socle.py -- apercu.png [sortie.fbx]
import sys, os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/socle.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)

L.reset()
racine = L.vide("Socle")
p = [L.boite(1.4, 1.4, 0.1, 0.03, (1, 1), True),                                  # marche
     T(L.boite(1.24, 1.24, 0.24, 0.03, (1, 1), True), (0, 0, 0.1)),               # corps
     T(L.boite(1.36, 1.36, 0.08, 0.03, (1, 1), True), (0, 0, 0.32))]              # rebord
ob = L.objet("Pierre", L.fusionner(*p), racine)
L.plat(ob)
L.peindre(ob, L.PIERRE, 0.0, 0.4, clair=0.2, sombre=0.75)

# mousse à facettes (comme les touffes d'herbe KayKit) : nappes sur le dessus qui coulent sur les flancs
L.mousse_nappes(ob, [((-0.5, 0.45), 0.42), ((0.6, -0.1), 0.3), ((-0.15, -0.62), 0.3), ((0.4, 0.62), 0.22)],
                graine=7, epaisseur=0.03, boite=(0.68, 0.68, 0.4), segs=14, rangs=3, facettes=True, coulure=0.07)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=340, vues=2, yaw=35, pitch=35, marge=0.85)
if FBX: L.exporter(FBX)
