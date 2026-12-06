# Brasero (étage 1), dans le style des assets KayKit (torche, tonneaux) : fer forgé massif à facettes (ombrage
# plat), vasque octogonale à rebord épais, trois pieds carrés écartés, anneau d'entretoise ; braises et feu.
# Le feu garde le dessin souple de l'élémentaire (il ondulera dans le jeu).
# Repère Blender : z en haut, pieds en z = 0. Vasque ~0.9 m de haut et de large (comme dans le jeu).
# Hiérarchie : Brasero > Fer, Braises, Feu > Flammes.
# Usage : blender -b --factory-startup -P brasero.py -- apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, prisme, membre, tore
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/brasero.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
O8 = math.pi / 8

L.reset()
racine = L.vide("Brasero")
fer = []
# vasque trapue et ventrue, gros rebord roulé (style cartoon des assets : traits épais, proportions exagérées)
fer.append(prisme(8, [0.2, 0.42, 0.52, 0.56, 0.56, 0.42, 0.3, 0.0], [0.42, 0.52, 0.66, 0.76, 0.9, 0.9, 0.78, 0.7], rot=O8))
fer.append(T(tore(0.54, 0.07, 8, 4), (0, 0, 0.88), (0, 0, 22.5)))                           # rebord épais
fer.append(T(tore(0.53, 0.06, 8, 4), (0, 0, 0.62), (0, 0, 22.5)))                           # cerclage
for k in range(8):                                                                            # gros rivets
    a = 2 * math.pi * k / 8
    fer.append(T(L.boite(0.09, 0.09, 0.09, 0.02), (math.cos(a) * 0.59, math.sin(a) * 0.59, 0.62), (0, 0, math.degrees(a))))
fer.append(prisme(8, [0.17, 0.17, 0.26], [0.22, 0.36, 0.46], rot=O8))                       # pied central
for k in range(3):
    a = 2 * math.pi * k / 3 + math.pi / 2
    d = Vector((math.cos(a), math.sin(a), 0))
    haut = d * 0.34 + Vector((0, 0, 0.6)); bas = d * 0.5 + Vector((0, 0, 0.1))
    fer.append(membre(tuple(haut), tuple(bas), 0.09, 0.08, 4, rot=math.pi / 4))              # pied carré épais
    fer.append(T(L.boite(0.26, 0.26, 0.14, 0.04, (0.7, 0.7), True), tuple(d * 0.52)))        # gros sabot
fer.append(T(tore(0.43, 0.06, 8, 4), (0, 0, 0.3), (0, 0, 22.5)))                            # anneau
ob_fer = L.objet("Fer", L.fusionner(*fer), racine)
L.plat(ob_fer)
L.peindre(ob_fer, L.PIERRE_SOMBRE, 0.0, 0.95, clair=0.15, sombre=0.8)   # gris fer des assets KayKit

# lit de braises : surface bombée couleur flamme qui remplit la vasque, et morceaux de charbon posés dessus
lit = prisme(8, [0.47, 0.4, 0.22, 0.0], [0.8, 0.84, 0.88, 0.89], rot=O8)
ob_lit = L.objet("Braises", lit, racine); L.plat(ob_lit)
L.peindre(ob_lit, L.FEU, 0.8, 0.9, clair=0.45, sombre=0.95)
ob_lit.data.materials.clear(); ob_lit.data.materials.append(L.materiau_feu(0.25))
rnd = random.Random(4)
charbons = []
for i in range(8):
    a = 2 * math.pi * i / 8 + rnd.uniform(-0.3, 0.3); r = rnd.uniform(0.26, 0.38)
    c = L.bmesh.new(); L.bmesh.ops.create_icosphere(c, subdivisions=1, radius=rnd.uniform(0.08, 0.11))
    charbons.append(T(c, (math.cos(a) * r, math.sin(a) * r, 0.86), (rnd.uniform(0, 40), 0, rnd.uniform(0, 90)), (1.2, 1, 0.6)))
ob_ch = L.objet("Charbons", L.fusionner(*charbons), racine); L.plat(ob_ch)
L.peindre(ob_ch, L.NOIR, 0.8, 0.95, clair=0.3, sombre=0.9)

# feu : une grande flamme et deux petites, même dessin souple que l'élémentaire
feu = L.vide("Feu", (0, 0, 0.84), racine)
flammes = [L.flamme(0.33, 0.95), T(L.flamme(0.2, 0.55, niveaux=1, dos=0.1), (0.24, 0.05, 0), (0, 0, 40)),
           T(L.flamme(0.19, 0.5, niveaux=1, dos=0.1), (-0.23, 0.06, 0), (0, 0, -50))]
ob_feu = L.objet("Flammes", L.fusionner(*flammes), feu); L.lisser(ob_feu, 180)
L.peindre(ob_feu, L.FEU, 0.0, 0.9, clair=0.995, sombre=0.05)
ob_feu.data.materials.clear(); ob_feu.data.materials.append(L.materiau_feu(0.25))

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=1.0)
if FBX: L.exporter(FBX)
