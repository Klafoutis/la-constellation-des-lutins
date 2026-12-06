# Pont de pierre (étage 1), style KayKit : tablier de grosses dalles chanfreinées (4 x 18 m, dessus au niveau du sol),
# bordures basses de chaque côté avec quelques blocs manquants, épaisseur visible au-dessus du vide, mousse à facettes.
# Repère Blender : z en haut, long selon y, dessus en z = 0.02.
# Usage : blender -b --factory-startup -P pont.py -- apercu.png [sortie.fbx]
import sys, os, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/pont.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
LX, LY, TOP = 4.0, 18.0, 0.02
rnd = random.Random(7)

L.reset()
racine = L.vide("Pont")
masse = [T(B(LX, LY, 0.7, 0.04, (1, 1)), (0, 0, TOP - 0.4 - 0.35))]                   # masse sous le tablier
for y in range(-8, 9, 4):                                                               # chaînages sous le pont
    masse.append(T(B(LX + 0.2, 0.6, 0.5, 0.04, (1, 1)), (0, y, TOP - 0.75)))
ob_m = L.objet("Masse", L.fusionner(*masse), racine); L.plat(ob_m)
L.peindre(ob_m, L.PIERRE_SOMBRE, -1.2, TOP, clair=0.3, sombre=0.85)

dalles = []
for i in range(2):
    for j in range(9):
        x = -1.0 + i * 2.0 + rnd.uniform(-0.02, 0.02); y = -8.0 + j * 2.0
        dalles.append(T(B(1.94, 1.94, 0.4, 0.06, (1, 1), True), (x, y, TOP - 0.4 + rnd.uniform(-0.03, 0.02)), (0, 0, rnd.uniform(-1.5, 1.5))))
bord = []
for s in (-1, 1):
    for j in range(18):
        if rnd.random() < 0.1: continue                                                 # bloc manquant
        bord.append(T(B(0.4, 0.94, 0.32, 0.05, (0.9, 1), True), (s * (LX / 2 - 0.2), -8.5 + j, TOP), (0, 0, rnd.uniform(-2, 2))))
ob = L.objet("Dalles", L.fusionner(*dalles, *bord), racine); L.plat(ob)
L.peindre(ob, L.PIERRE, TOP - 0.4, TOP + 0.32, clair=0.15, sombre=0.7)
L.mousse_nappes(ob, [((-1.6, -6.0), 0.8), ((1.7, 2.5), 0.9), ((-1.5, 5.5), 0.7), ((0.6, -2.0), 0.5), ((1.6, 7.5), 0.6), ((-1.7, -0.5), 0.6)],
                graine=11, epaisseur=0.03, boite=(LX / 2, LY / 2, TOP + 0.05), segs=14, rangs=3, facettes=True, coulure=0.3)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=400, vues=1, yaw=35, pitch=35, marge=0.7)
if FBX: L.exporter(FBX)
