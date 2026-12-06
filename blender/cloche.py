# Arche de la cloche (rempart couvert, étage 1), style KayKit : deux piliers de pierre, arc en plein cintre de
# claveaux chanfreinés avec clé de voûte, cloche de bronze suspendue (pivot « Cloche » à l'attache : le jeu peut la
# balancer), mousse à facettes sur le dessus. Repère Blender : z en haut, arche dans le plan xz. Largeur ~2.4 m.
# Usage : blender -b --factory-startup -P cloche.py -- apercu.png [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme, tore

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/cloche.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
BRONZE = (1, 3)
X, HP, R = 1.0, 2.0, 1.0        # demi-écart des piliers, hauteur des piliers, rayon de l'arc (axe des claveaux)

L.reset()
racine = L.vide("Arche_Cloche")
p = []
for s in (-1, 1):
    p.append(T(B(0.6, 0.6, 0.2, 0.04, (1, 1), True), (s * X, 0, 0)))                   # base
    p.append(T(B(0.44, 0.44, HP - 0.2, 0.03, (1, 1), True), (s * X, 0, 0.2)))          # pilier
    p.append(T(B(0.56, 0.56, 0.16, 0.03, (1, 1), True), (s * X, 0, HP - 0.1)))         # imposte
# arc : 7 claveaux (le central est la clé, plus haute)
n = 7
for k in range(n):
    a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
    am = (a0 + a1) / 2
    cle = k == n // 2
    lz = 0.5 if cle else 0.4
    c = T(B(lz, 0.46, R * (a1 - a0) * 1.12 - 0.03, 0.03, (1, 1)), (0, 0, 0), (0, 0, 0))
    L.bmesh.ops.transform(c, matrix=L.Matrix.Translation(L.Vector((math.cos(am) * (R + (0.05 if cle else 0)), 0, HP + 0.04 + math.sin(am) * R)))
                          @ L.Matrix.Rotation(-am, 4, 'Y'), verts=c.verts)
    p.append(c)
ob = L.objet("Pierre", L.fusionner(*p), racine); L.plat(ob)
L.peindre(ob, L.PIERRE, 0.0, HP + R + 0.3, clair=0.15, sombre=0.75)
L.mousse_nappes(ob, [((-X - 0.15, 0.1), 0.25), ((X + 0.1, -0.15), 0.2)], graine=3, epaisseur=0.03,
                boite=(X + 0.28, 0.28, HP + 0.06), segs=12, rangs=3, facettes=True, coulure=0.12)
L.mousse_nappes(ob, [((-X + 0.2, -0.25), 0.25), ((X - 0.2, 0.25), 0.25), ((X + 0.2, -0.2), 0.2)], graine=8, epaisseur=0.03,
                boite=(X + 0.3, 0.3, 0.2), segs=12, rangs=3, facettes=True, coulure=0.15)

# cloche : pivot sous la clé de voûte, joug de bois, robe de bronze évasée, battant
ATTACHE = HP + R - 0.3
piv = L.vide("Cloche", (0, 0, ATTACHE), racine)
joug = [T(B(0.5, 0.18, 0.16, 0.03, (1, 1), True), (0, 0, -0.16)), T(tore(0.07, 0.03, 8, 4), (0, 0, -0.02), (90, 0, 0))]
ob_j = L.objet("Joug", L.fusionner(*joug), piv); L.plat(ob_j); L.peindre(ob_j, L.BOIS, clair=0.3, sombre=0.8)
robe = prisme(8, [0.0, 0.2, 0.26, 0.28, 0.33, 0.45, 0.48, 0.4], [0.0, -0.02, -0.12, -0.3, -0.48, -0.66, -0.74, -0.74], rot=math.pi / 8)
T(robe, (0, 0, -0.16), echelle=(0.8, 0.8, 0.8))
battant = T(prisme(6, [0.03, 0.03, 0.08, 0.0], [-0.16, -0.48, -0.58, -0.7]), (0, 0, -0.16))
ob_c = L.objet("Bronze", L.fusionner(robe, battant), piv); L.plat(ob_c)
L.peindre(ob_c, BRONZE, ATTACHE - 1.0, ATTACHE, clair=0.25, sombre=0.85)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=360, vues=2, yaw=30, pitch=20, marge=1.0)
if FBX: L.exporter(FBX)
