# Haie en bac de pierre (cour intérieure, étage 1), style KayKit : bac chanfreiné à rebord, terre et
# coussins de mousse bas (discrets). 5 x 1 x 1.1 m, long selon x.
# Usage : blender -b --factory-startup -P haie.py -- apercu.png [sortie.fbx]
import sys, os, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/haie.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
FEUILLE = L.MOUSSE          # même teinte que la mousse
TERRE = (7, 0)               # brun-gris de la terre
rnd = random.Random(3)

L.reset()
racine = L.vide("Haie")
# bac creux : fond, quatre parois à rebord ; la terre affleure sous le rebord
bac = [B(5.0, 1.0, 0.1, 0.03, (1, 1), True)]
for sg in (-1, 1):
    bac.append(T(B(5.0, 0.16, 0.42, 0.03, (1, 1), True), (0, sg * 0.42, 0.1)))
    bac.append(T(B(0.16, 0.7, 0.42, 0.03, (1, 1), True), (sg * 2.42, 0, 0.1)))
    bac.append(T(B(5.1, 0.22, 0.1, 0.03, (1, 1), True), (0, sg * 0.42, 0.48)))
    bac.append(T(B(0.22, 0.66, 0.1, 0.03, (1, 1), True), (sg * 2.44, 0, 0.48)))
ob_b = L.objet("Bac", L.fusionner(*bac), racine); L.plat(ob_b)
L.peindre(ob_b, L.PIERRE, 0.0, 0.58, clair=0.15, sombre=0.75)
terre = L.bmesh.new()
L.bmesh.ops.create_grid(terre, x_segments=12, y_segments=3, size=1)
for v in terre.verts:
    v.co.x *= 2.36; v.co.y *= 0.36; v.co.z = 0.44 + rnd.uniform(0, 0.04)
ob_t = L.objet("Terre", terre, racine); L.plat(ob_t)
L.peindre(ob_t, TERRE, clair=0.55, sombre=0.85)
L.mousse_nappes(ob_b, [((-2.3, 0.4), 0.3), ((2.2, -0.4), 0.25)], graine=2, epaisseur=0.025,
                boite=(2.55, 0.53, 0.58), segs=12, rangs=3, facettes=True, coulure=0.15)

# végétation discrète : des coussins de mousse bas posés sur la terre (même mousse que sur la pierre), la terre
# reste visible autour ; rien ne dépasse beaucoup du rebord
L.mousse_nappes(ob_t, [((-1.7, 0.02), 0.5), ((-0.55, -0.05), 0.42), ((0.6, 0.06), 0.5), ((1.75, -0.03), 0.4)],
                graine=13, epaisseur=0.1, boite=(2.36, 0.36, 0.48), segs=20, rangs=4, coulure=0.0)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=360, vues=2, yaw=30, pitch=30, marge=1.0)
if FBX: L.exporter(FBX)
