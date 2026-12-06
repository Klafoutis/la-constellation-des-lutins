# Banc de chapelle (étage 1), style KayKit : bois massif à facettes, deux grosses planches d'assise, pieds en
# planches épaisses avec une découpe, traverse chevillée. Repère Blender : z en haut, long selon x. 3 x 0.6 x 0.5 m.
# Usage : blender -b --factory-startup -P banc.py -- apercu.png [sortie.fbx]
import sys, os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/banc.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)

L.reset()
racine = L.vide("Banc")
p = []
for y in (-0.15, 0.15):
    p.append(T(B(3.0, 0.28, 0.12, 0.03, (1, 1), True), (0, y, 0.38)))                 # planches d'assise
for x in (-1.15, 1.15):
    pied = T(B(0.16, 0.56, 0.38, 0.03, (1, 0.85), True), (x, 0, 0))                     # pied en planche
    pied = L.couper_pieces([pied], [T(B(0.4, 0.24, 0.22), (x, 0, 0))])[0]               # découpe en arche
    p.append(pied)
    p.append(T(B(0.12, 0.12, 0.08, 0.02), (x + (0.17 if x > 0 else -0.17), 0, 0.12)))  # cheville
p.append(T(B(2.5, 0.12, 0.14, 0.03), (0, 0, 0.12)))                                    # traverse
ob = L.objet("Bois", L.fusionner(*p), racine); L.plat(ob)
L.peindre(ob, L.BOIS, 0.0, 0.5, clair=0.2, sombre=0.75)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=340, vues=2, yaw=35, pitch=30, marge=0.8)
if FBX: L.exporter(FBX)
