# Gobelin à l'épée (étage 2) : corps commun (gobelin_base.py), gilet de cuir rapiécé, épaulière de fer rouillé
# tenue par des cordes. Épée courte rouillée à la pointe cassée, dans la main gauche du modèle (x > 0).
# Usage : blender -b --factory-startup -P gobelin_epee.py -- apercu.png [tete|bras|poses] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from gobelin_base import *

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), ICI + "/gobelin_epee.png")

g = Gobelin()
P = g.P
pts = corps_base(P)

# --- gilet de cuir ouvert, rapiécé ---
def gilet():
    bm = prisme(16, [0.168, 0.178, 0.165, 0.125], [0.44, 0.53, 0.63, 0.705], ry=0.84,
                decal=[(0, -0.02), (0, -0.03), (0, -0.03), (0, -0.05)])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.z) > 0.9], context='FACES')  # sans fond ni dessus
    ouv = [f for f in bm.faces if f.calc_center_median().y < -0.1 and abs(f.calc_center_median().x) < 0.045]
    bmesh.ops.delete(bm, geom=ouv, context='FACES')
    ob = L.objet("_g", bm)
    m = ob.modifiers.new("e", 'SOLIDIFY'); m.thickness = 0.014; m.offset = 1
    L.appliquer(ob)
    out = bmesh.new(); out.from_mesh(ob.data); bpy.data.objects.remove(ob)
    return out
P(gilet(), "cuir")
P(T(A(0.07, 0.012, 0.08, 0.008, 1), (0.1, -0.15, 0.56), (0, 0, -32)), "piece")                  # pièces cousues
P(T(A(0.06, 0.012, 0.055, 0.008, 1), (-0.13, 0.12, 0.6), (0, 0, 35)), "piece")

# --- épaulière de fer rouillé (gauche), tenue par des cordes ---
EPL = pts["EP"][-1] + Vector((-0.015, 0, 0.035))
P(T(sphere(0.095, 14, 8, 1.1, 1.05, 0.6, moitie=True), EPL, (0, -24, 0)), "rouille")
P(T(sphere(0.075, 14, 6, 1.0, 1.0, 0.5, moitie=True), EPL + Vector((-0.05, 0, -0.05)), (0, -48, 0)), "rouille")
for k, d in enumerate((-0.04, 0.04)):                                                           # rivets
    P(T(sphere(0.011, 8, 6), EPL + Vector((-0.02, d, 0.055))), "rouille")
P(tube(EPL + Vector((0.03, -0.06, 0.0)), (0.02, -0.2, 0.6), (0.12, -0.11, 0.5), 0.012, 0.012, 8, 10), "corde")   # baudrier de corde

corps = g.assembler("Corps")

# --- épée courte rouillée, pointe cassée (dans la main droite) ---
def lame():
    prof = [(-0.026, 0.0), (0.026, 0.0), (0.024, 0.25), (0.012, 0.285), (0.004, 0.27), (-0.008, 0.3), (-0.024, 0.265)]
    bm = bmesh.new()
    av = [bm.verts.new((x, -0.006, z)) for x, z in prof]
    ar = [bm.verts.new((x, 0.006, z)) for x, z in prof]
    arete = [bm.verts.new((0, -0.011, 0.02)), bm.verts.new((0, -0.011, 0.24))]   # arête centrale
    n = len(prof)
    bm.faces.new(list(reversed(ar)))
    bm.faces.new(av)
    for k in range(n): bm.faces.new((av[k], av[(k + 1) % n], ar[(k + 1) % n], ar[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
P(T(lame(), (0, 0, 0.05)), "lame")
P(T(A(0.13, 0.03, 0.025, 0.008, 1), (0, 0, 0.04)), "rouille")                                  # garde
P(membre((0, 0, -0.07), (0, 0, 0.03), 0.017, 0.017, 8), "poignee")
P(T(sphere(0.024, 10, 6), (0, 0, -0.08)), "rouille")                                           # pommeau
epee = g.assembler("Epee")
epee.data.transform(Matrix.Rotation(math.radians(45), 4, 'X') @ Matrix.Rotation(math.radians(90), 4, 'Z') @ Matrix.Translation((0, 0, 0.02)))  # poignée dans l'axe du poing : lame vers l'avant et le haut, plat sur les côtés
epee.location = pts["PO"][1] + Vector((0, -0.015, -0.045))   # centre de la poignée = centre du poing


# ================= Squelette, poids, animations =================
arm = equiper(corps, "Gobelin_Epee", pts)
R.tenir(epee, arm, "MainG")
anims_communes(arm, libre="D")

# --- Annonce (0,7 s) : s'accroupit, arme ramenée en arrière, regard vers la cible ---
arme_levee = {"Bassin": (0, 0, 0), "CuisseG": (-30, 0, 0), "JambeG": (48, 0, 0), "PiedG": (-18, 0, 0),
              "CuisseD": (-18, 0, 0), "JambeD": (40, 0, 0), "PiedD": (-20, 0, 0),
              "Torse": (14, 0, 30), "Ventre": (4, 0, 8), "BrasG": (-70, 0, 75), "AvantBrasG": (-35, 0, 0),
              "BrasD": (-45, 0, 25), "AvantBrasD": (-30, 0, 0), "Tete": (-12, 0, -28), "OreilleG": (25, 0, 0), "OreilleD": (25, 0, 0)}
c = R.Clip(arm, "Annonce", 20)
c.pose(0, {})
c.pose(12, arme_levee, {"Bassin": (0, 0.02, -0.05)})
c.pose(16, R.fusion(arme_levee, {"Torse": (2, 0, 4), "BrasG": (0, 0, 6)}), {"Bassin": (0, 0.02, -0.055)})
c.pose(20, arme_levee, {"Bassin": (0, 0.02, -0.05)})

# --- Combo : 1 = taille de droite à gauche, 2 = revers de gauche à droite, 3 = coup vertical sauté ---
jambes_fente = {"CuisseG": (-38, 0, 0), "JambeG": (40, 0, 0), "CuisseD": (20, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-15, 0, 0)}
c = R.Clip(arm, "Attaque1", 18)
c.pose(0, arme_levee, {"Bassin": (0, 0.02, -0.05)})
c.pose(4, R.fusion(jambes_fente, {"Torse": (18, 0, 0), "BrasG": (-88, 0, 0), "AvantBrasG": (-5, 0, 0), "BrasD": (-20, 0, 20), "Tete": (-10, 0, 0)}), {"Bassin": (0, -0.05, -0.04)})
c.pose(8, R.fusion(jambes_fente, {"Torse": (20, 0, -38), "Ventre": (4, 0, -10), "BrasG": (-78, 0, -75), "AvantBrasG": (-25, 0, 0), "BrasD": (-10, 0, 30), "Tete": (-6, 0, 20)}), {"Bassin": (0, -0.06, -0.04)})
c.pose(18, {})
c = R.Clip(arm, "Attaque2", 18)
c.pose(0, R.fusion(jambes_fente, {"Torse": (18, 0, -38), "BrasG": (-78, 0, -75), "AvantBrasG": (-25, 0, 0)}), {"Bassin": (0, -0.03, -0.04)})
c.pose(4, R.fusion(sym_(jambes_fente), {"Torse": (18, 0, 0), "BrasG": (-88, 0, 0), "AvantBrasG": (-5, 0, 0)}), {"Bassin": (0, -0.05, -0.04)})
c.pose(8, R.fusion(sym_(jambes_fente), {"Torse": (18, 0, 36), "Ventre": (4, 0, 10), "BrasG": (-72, 0, 80), "AvantBrasG": (-20, 0, 0), "BrasD": (-30, 0, -10), "Tete": (-6, 0, -20)}), {"Bassin": (0, -0.06, -0.04)})
c.pose(18, {})
c = R.Clip(arm, "Attaque3", 24)
c.pose(0, {"Torse": (-12, 0, 0), "BrasG": (-165, 0, 0), "AvantBrasG": (-70, 0, 0), "BrasD": (-150, 0, -20), "AvantBrasD": (-60, 0, 0), "Tete": (-14, 0, 0),
           "CuisseG": (-20, 0, 0), "JambeG": (40, 0, 0), "CuisseD": (-20, 0, 0), "JambeD": (40, 0, 0)}, {"Bassin": (0, 0, -0.04)})
c.pose(5, {"Torse": (-16, 0, 0), "BrasG": (-175, 0, 0), "AvantBrasG": (-80, 0, 0), "BrasD": (-160, 0, -20), "AvantBrasD": (-70, 0, 0), "Tete": (-18, 0, 0),
           "CuisseG": (-30, 0, 0), "JambeG": (50, 0, 0), "CuisseD": (-30, 0, 0), "JambeD": (50, 0, 0), "PiedG": (30, 0, 0), "PiedD": (30, 0, 0)}, {"Bassin": (0, 0, 0.1)})
c.pose(9, R.fusion(jambes_fente, {"Torse": (38, 0, 0), "Ventre": (8, 0, 0), "BrasG": (-55, 0, 0), "AvantBrasG": (0, 0, 0), "BrasD": (-50, 0, 0), "Tete": (10, 0, 0),
           "CuisseD": (0, 0, 0), "JambeD": (60, 0, 0)}), {"Bassin": (0, -0.06, -0.09)})
c.pose(14, R.fusion(jambes_fente, {"Torse": (36, 0, 0), "BrasG": (-50, 0, 0), "BrasD": (-45, 0, 0), "Tete": (8, 0, 0), "JambeD": (60, 0, 0)}), {"Bassin": (0, -0.06, -0.09)})
c.pose(24, {})

sortie(args, arm, [corps, epee], SORTIE,
       [("Attente", 0), ("Attente", 18), ("Attente", 64), ("Marche", 0), ("Marche", 6), ("Marche", 12),
        ("Annonce", 16), ("Attaque1", 4), ("Attaque1", 8), ("Attaque2", 8), ("Attaque3", 5), ("Attaque3", 9),
        ("Touche", 3), ("Mort", 5), ("Mort", 24), ("Mort", 34), ("Mort", 54), ("Attente", 120)])
