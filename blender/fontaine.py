# Fontaine de la cour intérieure (étage 1), style KayKit : bassin octogonal à margelle épaisse, colonne centrale
# trapue portant une vasque pleine d'eau (sans filets : refusés par Roman), mousse à facettes. Diamètre 4 m, margelle 0.6 m.
# Objets : Pierre, Eau (surface du bassin, en z = 0.5), EauVasque.
# Usage : blender -b --factory-startup -P fontaine.py -- apercu.png [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/fontaine.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
O8 = math.pi / 8
EAU = (5, 1)
k8 = 1 / math.cos(O8)      # rayon au sommet de l'octogone pour un rayon d'apothème donné

L.reset()
racine = L.vide("Fontaine")
p = []
# bassin : margelle extérieure, dessus large, paroi intérieure, fond
p.append(prisme(8, [2.0 * k8, 2.0 * k8, 2.05 * k8, 2.05 * k8, 1.7 * k8, 1.7 * k8, 0.0],
                [0.0, 0.48, 0.5, 0.62, 0.62, 0.2, 0.2], rot=O8))
# colonne centrale : base, fût à 8 pans, vasque, pomme
p.append(prisme(8, [0.5 * k8, 0.5 * k8, 0.36 * k8], [0.2, 0.5, 0.62], rot=O8))
p.append(prisme(8, [0.26 * k8, 0.22 * k8], [0.62, 1.45], rot=O8))
p.append(prisme(8, [0.2 * k8, 0.62 * k8, 0.75 * k8, 0.75 * k8, 0.62 * k8, 0.0], [1.4, 1.58, 1.66, 1.76, 1.76, 1.66], rot=O8))
p.append(prisme(8, [0.12, 0.18, 0.12, 0.0], [1.66, 1.82, 1.98, 2.06], rot=O8))
ob = L.objet("Pierre", L.fusionner(*p), racine); L.plat(ob)
L.peindre(ob, L.PIERRE, 0.0, 2.1, clair=0.15, sombre=0.75)

eau = prisme(8, [1.72 * k8, 0.0], [0.5, 0.5], rot=O8)
ob_e = L.objet("Eau", eau, racine); L.plat(ob_e); L.peindre(ob_e, EAU, clair=0.4, sombre=0.4)
eau_v = prisme(8, [0.64 * k8, 0.0], [1.73, 1.73], rot=O8)
ob_c = L.objet("EauVasque", eau_v, racine); L.plat(ob_c)
L.peindre(ob_c, EAU, clair=0.4, sombre=0.4)

L.mousse_nappes(ob, [((1.6, 0.9), 0.55), ((-1.3, -1.4), 0.5), ((-1.75, 0.8), 0.4)], graine=6, epaisseur=0.03,
                boite=(2.05, 2.05, 0.62), segs=14, rangs=3, facettes=True, coulure=0.25)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=380, vues=2, yaw=35, pitch=35, marge=0.8)
if FBX: L.exporter(FBX)
