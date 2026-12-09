# Champignons luisants (étage 2), style KayKit (facettes) : touffes de champignons fins à long pied et de gros
# champignons trapus. Chapeaux cyan qui brillent (matériau « lueur » : palette + émission, remappé dans Unity),
# pieds ivoire, petite butte de terre moussue.
# Usage : blender -b --factory-startup -P champignons.py -- <petit|moyen|grand> apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, prisme
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0]
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
CYAN, PIED, LAMES, TERRE = (5, 1), (0, 3), (5, 1), (7, 0)
rnd = random.Random({"petit": 3, "moyen": 5, "grand": 9}[NOM])

lots = {"Chapeaux": [], "Pieds": [], "Lames": [], "Butte": []}

def fin(base, h, r, penche=(0, 0)):
    """Champignon fin : long pied courbe, petit chapeau en cloche."""
    base = Vector(base)
    haut = base + Vector((penche[0] * h, penche[1] * h, h))
    milieu = (base + haut) / 2 + Vector((-penche[0] * h * 0.3, -penche[1] * h * 0.3, 0))
    lots["Pieds"].append(L.tube(tuple(base), tuple(milieu), tuple(haut), r * 0.22, r * 0.14, 6, 5))
    d = (haut - milieu).normalized()
    rot = (math.degrees(-math.asin(max(-1, min(1, d.y)))), math.degrees(math.asin(max(-1, min(1, d.x)))), 0)
    lots["Chapeaux"].append(T(prisme(8, [r * 0.95, r, r * 0.8, r * 0.45, 0.0], [0, r * 0.15, r * 0.45, r * 0.75, r * 0.9]), tuple(haut), rot))
    lots["Lames"].append(T(prisme(8, [r * 0.9, r * 0.2], [0.0, -r * 0.12]), tuple(haut + d * 0.005), rot))

def trapu(base, h, r):
    """Gros champignon trapu : pied épais et ventru, chapeau en dôme aplati."""
    base = Vector(base)
    lots["Pieds"].append(T(prisme(8, [r * 0.42, r * 0.5, r * 0.42, r * 0.35], [0, h * 0.25, h * 0.7, h]), tuple(base)))
    lots["Chapeaux"].append(T(prisme(10, [r * 0.95, r, r * 0.92, r * 0.7, r * 0.35, 0.0],
                                     [0, r * 0.12, r * 0.3, r * 0.48, r * 0.6, r * 0.64]), tuple(base + Vector((0, 0, h)))))
    lots["Lames"].append(T(prisme(10, [r * 0.93, r * 0.35], [0.0, -r * 0.15]), tuple(base + Vector((0, 0, h + 0.003)))))

def butte(r):
    lots["Butte"].append(prisme(8, [r, r * 0.85, r * 0.45, 0.0], [0, r * 0.08, r * 0.16, r * 0.18], rot=0.3))

L.reset()
racine = L.vide({"petit": "ChampignonsPetits", "moyen": "ChampignonsMoyens", "grand": "ChampignonsGrands"}[NOM])
if NOM == "petit":
    butte(0.3)
    fin((0.0, 0.0, 0.04), 0.32, 0.09, (0.05, 0.1))
    fin((0.12, -0.06, 0.03), 0.22, 0.07, (0.25, -0.1))
    trapu((-0.12, 0.05, 0.02), 0.12, 0.12)
elif NOM == "moyen":
    butte(0.55)
    trapu((0.0, 0.05, 0.05), 0.28, 0.26)
    fin((0.28, -0.1, 0.03), 0.6, 0.12, (0.2, -0.1))
    fin((0.22, 0.2, 0.03), 0.45, 0.1, (0.15, 0.2))
    fin((-0.3, -0.12, 0.03), 0.5, 0.1, (-0.25, -0.05))
    trapu((-0.2, 0.28, 0.02), 0.12, 0.13)
else:
    butte(0.9)
    trapu((0.0, 0.1, 0.08), 0.75, 0.55)
    trapu((0.48, -0.25, 0.04), 0.3, 0.26)
    fin((-0.45, -0.3, 0.04), 1.1, 0.18, (-0.15, -0.12))
    fin((-0.55, 0.15, 0.03), 0.8, 0.15, (-0.25, 0.1))
    fin((0.35, 0.45, 0.03), 0.9, 0.16, (0.15, 0.2))
    fin((0.1, -0.55, 0.02), 0.5, 0.11, (0.05, -0.3))
    trapu((-0.15, 0.6, 0.02), 0.15, 0.15)

TEINTES = {"Chapeaux": (CYAN, 0.0, 0.55), "Pieds": (PIED, 0.05, 0.4), "Lames": (LAMES, 0.75, 0.95), "Butte": (TERRE, 0.35, 0.85)}
lueur = L.materiau().copy(); lueur.name = "lueur"
nt = lueur.node_tree
b = nt.nodes["Principled BSDF"]
img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
nt.links.new(img.outputs[0], b.inputs["Emission Color"])
b.inputs["Emission Strength"].default_value = 0.8
for nom, bms in lots.items():
    if not bms: continue
    o = L.objet(nom, L.fusionner(*bms), racine); L.plat(o)
    case, cl, so = TEINTES[nom]
    L.peindre(o, case, clair=cl, sombre=so)
    if nom in ("Chapeaux", "Lames"):
        o.data.materials.clear(); o.data.materials.append(lueur)

print("TRIANGLES", L.triangles())
if SORTIE: L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=1.0)
if FBX: L.exporter(FBX)
