# Gobelin aux fioles (étage 2) : corps commun (gobelin_base.py), tablier de toile tachée de poison, bandoulière
# de cuir garnie de fioles, sacoche à la hanche, lunettes de laiton relevées sur le front.
# Tient une fiole par le col dans la main droite du modèle (x < 0) et la lance par-dessus l'épaule.
# Usage : blender -b --factory-startup -P gobelin_fioles.py -- apercu.png [tete|bras|poses] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from gobelin_base import *

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), ICI + "/gobelin_fioles.png")

g = Gobelin()
P = g.P
pts = corps_base(P, epaules=True)
H = pts["H"]


def bezier(a, c, b, t):
    return a * (1 - t) ** 2 + c * 2 * t * (1 - t) + b * t * t


def fiole(bas, r=0.03, col=0.0):
    """Bombe de poison : boule de verre pleine de liquide vert, petit col, bouchon de liège. bas = centre de la boule."""
    P(T(sphere(r, 12, 8), bas), "verre")                                                         # boule pleine de poison
    P(membre(bas + Vector((0, 0, r * 0.8)), bas + Vector((0, 0, r * 1.12)), r * 0.3, r * 0.3, 8), "verre_clair")  # col
    P(membre(bas + Vector((0, 0, r * 1.05)), bas + Vector((0, 0, r * 1.38)), r * 0.33, r * 0.38, 8), "liege")      # bouchon de liège
    P(T(sphere(r * 0.2, 6, 4, 0.6, 0.3, 1.0), bas + Vector((-r * 0.45, -r * 0.75, r * 0.35)), (0, 20, 0)), "ivoire")  # reflet


# --- tablier de toile tachée (devant seulement, du torse à mi-cuisse) ---
def tablier():
    bm = prisme(16, [0.15, 0.178, 0.182, 0.178, 0.16], [0.27, 0.36, 0.46, 0.56, 0.635], ry=0.88,
                decal=[(0, -0.01), (0, -0.02), (0, -0.03), (0, -0.035), (0, -0.04)])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.z) > 0.9], context='FACES')
    dos = [f for f in bm.faces if f.calc_center_median().y > -0.07]
    bmesh.ops.delete(bm, geom=dos, context='FACES')
    ob = L.objet("_t", bm)
    m = ob.modifiers.new("e", 'SOLIDIFY'); m.thickness = 0.01; m.offset = 1
    L.appliquer(ob)
    out = bmesh.new(); out.from_mesh(ob.data); bpy.data.objects.remove(ob)
    return out
P(tablier(), "toile_tachee")
P(T(A(0.08, 0.012, 0.06, 0.008, 1), (0.05, -0.205, 0.4), (6, 0, 0)), "piece_toile")              # poche du tablier
sym(lambda s: P(tube(Vector((s * 0.1, -0.15, 0.63)), Vector((s * 0.09, -0.1, 0.72)), Vector((s * 0.04, -0.02, 0.73)),
                     0.008, 0.008, 6, 8), "toile"))                                                  # bretelles autour du cou

# --- bandoulière de cuir (épaule gauche -> hanche droite) garnie de fioles ---
BA = Vector((0.12, -0.03, 0.735))                    # sur l'épaule gauche
BM = Vector((-0.01, -0.225, 0.535))                  # devant le ventre, par-dessus le tablier
BB = Vector((-0.175, -0.09, 0.4))                    # hanche droite
P(tube(BA, Vector((0.1, -0.2, 0.71)), BM, 0.014, 0.014, 8, 10), "cuir")
P(tube(BM, Vector((-0.13, -0.24, 0.44)), BB, 0.014, 0.014, 8, 10), "cuir")
BK = Vector((-0.01, 0.15, 0.55))                     # dans le dos
P(tube(BA, Vector((0.1, 0.1, 0.72)), BK, 0.014, 0.014, 8, 10), "cuir")
P(tube(BK, Vector((-0.13, 0.15, 0.45)), BB, 0.014, 0.014, 8, 10), "cuir")
for p in (Vector((0.06, -0.215, 0.615)), Vector((-0.04, -0.228, 0.505)), Vector((-0.135, -0.2, 0.425))):
    P(T(A(0.04, 0.012, 0.026, 0.004, 1), p + Vector((0, -0.012, 0))), "cuir")                      # passant
    b = p + Vector((0, -0.05, -0.1))                                                               # pendue sous la bandoulière
    fiole(b, 0.062)                                                                                 # même taille que celle qu'il lance
    P(T(tore(0.022, 0.006, 8, 4), b + Vector((0, 0, 0.062 * 0.95))), "corde")                      # cordelette nouée au col
    P(membre(b + Vector((0, 0, 0.062 * 0.95)), p + Vector((0, -0.015, 0)), 0.006, 0.006, 5), "corde")  # jusqu'au passant

# --- sacoche à la hanche gauche ---
P(T(A(0.06, 0.13, 0.11, 0.02, 2), (0.2, 0.0, 0.37)), "cuir")
P(T(A(0.014, 0.135, 0.065, 0.008, 1), (0.233, 0.0, 0.395)), "piece")                                # rabat
P(T(sphere(0.011, 8, 6), (0.243, 0.0, 0.37)), "laiton")                                            # bouton

# --- lunettes de laiton relevées sur le front (verres posés à plat contre le front, sangle autour de la tête) ---
P(T(tore(1.0, 0.06, 20, 4), H + Vector((0, 0.0, 0.045)), (-8, 0, 0),
    echelle=(0.178 * 0.97, 0.165 * 0.97, 0.22)), "cuir")                                           # sangle
def surface(dx, dz):
    """Point du crâne (ellipsoïde 0.178 x 0.165 x 0.152) devant la tête, et sa normale."""
    k = 1 - (dx / 0.178) ** 2 - (dz / 0.152) ** 2
    y = -0.165 * math.sqrt(k)
    n = Vector((dx / 0.178 ** 2, y / 0.165 ** 2, dz / 0.152 ** 2)).normalized()
    return H + Vector((dx, y, dz)), n
def verre(s):
    p, n = surface(s * 0.066, 0.075)
    rot = [math.degrees(a) for a in n.to_track_quat('Z', 'Y').to_euler()]
    P(membre(p - n * 0.01, p + n * 0.028, 0.044, 0.042, 10), "laiton")                          # monture
    P(T(tore(0.042, 0.009, 12, 4), p + n * 0.028, rot), "laiton")                                # cerclage
    P(T(sphere(0.036, 10, 4, 1, 1, 0.3), p + n * 0.03, rot), "lame")                             # verre
sym(verre)
pg, ng = surface(-0.022, 0.078); pd, nd = surface(0.022, 0.078)
P(membre(pg + ng * 0.02, pd + nd * 0.02, 0.01, 0.01, 6), "laiton")                              # pont

corps = g.assembler("Corps")

# --- fiole tenue dans la main droite, col vers le haut ---
fiole(Vector((0, -0.055, 0.03)), 0.062)
tenue = g.assembler("Fiole")
tenue.location = pts["PO"][-1] + Vector((0, -0.015, -0.045))     # centre du poing

# ================= Squelette, poids, animations =================
arm = equiper(corps, "Gobelin_Fioles", pts)
R.tenir(tenue, arm, "MainD")
anims_communes(arm, libre="G")

# --- Annonce (0,6 s) : bras droit armé derrière la tête, buste tourné, l'autre main vise ---
arme = {"Torse": (-10, 0, -32), "Ventre": (-4, 0, -10), "Tete": (6, 0, 30),
        "BrasD": (-150, 0, 25), "AvantBrasD": (-95, 0, 0), "MainD": (20, 0, 0),
        "BrasG": (-70, 0, -20), "AvantBrasG": (-20, 0, 0),
        "CuisseG": (-30, 0, 0), "JambeG": (30, 0, 0), "CuisseD": (10, 0, 0), "JambeD": (25, 0, 0), "PiedD": (-10, 0, 0),
        "OreilleG": (20, 0, 0), "OreilleD": (20, 0, 0)}
c = R.Clip(arm, "Annonce", 18)
c.pose(0, {})
c.pose(11, arme, {"Bassin": (0, 0.03, -0.03)})
c.pose(15, R.fusion(arme, {"BrasD": (-5, 0, 0), "Torse": (-3, 0, -3)}), {"Bassin": (0, 0.035, -0.035)})
c.pose(18, arme, {"Bassin": (0, 0.03, -0.03)})

# --- Attaque (0,6 s) : lancer par-dessus l'épaule (la fiole part dès le début du clip) ---
c = R.Clip(arm, "Attaque", 18)
c.pose(0, arme, {"Bassin": (0, 0.03, -0.03)})
c.pose(3, {"Torse": (22, 0, 18), "Ventre": (6, 0, 6), "Tete": (-6, 0, -12),
           "BrasD": (-120, 0, -10), "AvantBrasD": (-10, 0, 0), "MainD": (-20, 0, 0),
           "BrasG": (-10, 0, 20), "AvantBrasG": (-30, 0, 0),
           "CuisseG": (-40, 0, 0), "JambeG": (35, 0, 0), "CuisseD": (20, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-15, 0, 0)}, {"Bassin": (0, -0.05, -0.04)})
c.pose(7, {"Torse": (28, 0, 24), "Ventre": (8, 0, 8), "Tete": (-10, 0, -16),
           "BrasD": (-40, 0, -35), "AvantBrasD": (-10, 0, 0), "MainD": (-30, 0, 0),
           "BrasG": (5, 0, 25), "AvantBrasG": (-30, 0, 0),
           "CuisseG": (-40, 0, 0), "JambeG": (35, 0, 0), "CuisseD": (20, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-15, 0, 0)}, {"Bassin": (0, -0.06, -0.04)})
c.pose(18, {})

sortie(args, arm, [corps, tenue], SORTIE,
       [("Attente", 0), ("Attente", 18), ("Attente", 64), ("Marche", 0), ("Marche", 6), ("Marche", 12),
        ("Annonce", 11), ("Attaque", 3), ("Attaque", 7), ("Touche", 3), ("Mort", 24), ("Mort", 54)])
