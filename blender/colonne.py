# Colonne antique (étage 1), dans le style des assets KayKit : formes massives à facettes (ombrage plat), peu de
# triangles, chanfreins francs. Plinthe et abaque carrés, anneaux octogonaux, fût à 12 pans cannelés.
# Repère Blender : z en haut, base en z = 0. Hauteur 3 m, rayon du fût ~0.55 m (le jeu ajuste l'échelle).
# Usage : blender -b --factory-startup -P colonne.py -- apercu.png [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/colonne.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
H = 3.0
O8 = math.pi / 8

L.reset()
racine = L.vide("Colonne")
p = []
p.append(L.boite(1.5, 1.5, 0.22, 0.05, (1, 1), True))                                         # plinthe
p.append(prisme(8, [0.7, 0.72, 0.66, 0.6], [0.22, 0.3, 0.4, 0.46], rot=O8))                  # tore (octogone)
fut = prisme(12, [0.56, 0.5], [0.46, H - 0.5], rot=math.pi / 12)
# cannelures : chaque pan est creusé (incrustation puis renfoncement)
pans = [f for f in fut.faces if abs(f.normal.z) < 0.5]
r = L.bmesh.ops.inset_individual(fut, faces=pans, thickness=0.06, depth=-0.035)
p.append(fut)
p.append(prisme(8, [0.58, 0.6, 0.6], [H - 0.5, H - 0.5, H - 0.42], rot=O8))                   # astragale
p.append(prisme(8, [0.56, 0.74], [H - 0.42, H - 0.24], rot=O8))                               # échine
p.append(T(L.boite(1.55, 1.55, 0.24, 0.05, (1, 1), True), (0, 0, H - 0.24)))                  # abaque
ob = L.objet("Pierre", L.fusionner(*p), racine)
L.plat(ob)
L.peindre(ob, L.PIERRE, 0.0, H, clair=0.2, sombre=0.75)

# mousse à facettes (comme les touffes d'herbe KayKit) : sur l'abaque (coule sur ses flancs) et la plinthe
L.mousse_nappes(ob, [((-0.55, 0.45), 0.45), ((0.6, -0.3), 0.35)], graine=3, epaisseur=0.035,
                boite=(0.775, 0.775, H), segs=14, rangs=3, facettes=True, coulure=0.2)
L.mousse_nappes(ob, [((0.55, 0.6), 0.4), ((-0.6, -0.5), 0.35), ((-0.65, 0.55), 0.22)], graine=8, epaisseur=0.035,
                boite=(0.75, 0.75, 0.22), segs=14, rangs=3, facettes=True, coulure=0.2)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=300, vues=2, yaw=35, pitch=25, marge=0.85)
if FBX: L.exporter(FBX)
