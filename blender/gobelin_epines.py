# Gobelin aux épines (étage 2) : brute trapue et très large (~1.8 m), tête enfoncée entre les épaules.
# Même tête que les autres gobelins (à l'échelle 1.3), casque de fer rouillé à pointe. Cuirasse en tonneau
# hérissée d'épines, grosses épaulières à piques, brassards et genouillères à épines, ceinture de cuir, pagne.
# Il blesse au contact et fonce tête baissée (ruée courte).
# Usage : blender -b --factory-startup -P gobelin_epines.py -- apercu.png [tete|bras|poses|verifier|clip=Nom] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from gobelin_base import *

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), ICI + "/gobelin_epines.png")
K = 1.3                      # échelle de la tête
R.ECHELLE_LOC = 1.7          # déplacements des poses communes (Touche, Mort)

g = Gobelin()
P = g.P

def epine(base, d, long=0.15, r=0.045, os=None):
    """Pique conique de fer rouillé plantée en base, pointée vers d (os : os imposé, pièce rigide)."""
    d = Vector(d).normalized()
    return P(membre(Vector(base) - d * 0.02, Vector(base) + d * long, r, 0.004, 8), "rouille", os)

# --- tête enfoncée entre les épaules, casque à pointe ---
H = Vector((0, -0.2, 1.56))
tete(P, H, K)
P(membre((0, -0.06, 1.2), H + Vector((0, 0.04, -0.12)), 0.21, 0.17, 12), "peau")
P(T(sphere(0.175 * K, 18, 10, 1.1, 1.05, 0.95, moitie=True), H + Vector((0, 0.012, 0.05 * K))), "rouille", "Tete")   # calotte
P(T(tore(0.18 * K, 0.018 * K, 20, 6), H + Vector((0, 0.012, 0.05 * K)), echelle=(1.1, 1.05, 1)), "rouille", "Tete")   # bord
epine(H + Vector((0, 0.01, 0.2 * K)), (0, -0.15, 1), 0.2, 0.05, "Tete")                                           # pointe du casque

# --- tronc en tonneau, cuirasse hérissée d'épines ---
tronc = S(prisme(16, [0.45, 0.57, 0.61, 0.56, 0.38], [0.62, 0.8, 1.0, 1.2, 1.36], ry=0.9,
                 decal=[(0, -0.02), (0, -0.05), (0, -0.06), (0, -0.05), (0, -0.07)]), 1)
P(tronc, "peau")
cuirasse = S(prisme(16, [0.54, 0.63, 0.66, 0.61, 0.45], [0.72, 0.86, 1.02, 1.2, 1.33], ry=0.9,
                    decal=[(0, -0.04), (0, -0.06), (0, -0.06), (0, -0.05), (0, -0.07)]), 1)
P(cuirasse, "rouille")
P(T(tore(0.54, 0.028, 24, 6), (0, -0.04, 0.73), echelle=(1, 0.9, 1)), "rouille")                     # bord bas
P(T(tore(0.45, 0.028, 24, 6), (0, -0.07, 1.33), echelle=(1, 0.9, 1)), "rouille")                    # bord haut

# --- épaules, bras épais (droite = x < 0), grosses mains ---
EP = {s: Vector((s * 0.58, -0.04, 1.22)) for s in (-1, 1)}
CO = {s: Vector((s * 0.8, -0.1, 0.88)) for s in (-1, 1)}
PO = {s: Vector((s * 0.82, -0.22, 0.54)) for s in (-1, 1)}
epaulieres = []
def bras(s):
    cote = "D" if s < 0 else "G"
    P(T(sphere(0.2, 14, 10, 1.1, 1.0, 0.9), EP[s] + Vector((-s * 0.05, 0, 0))), "peau")
    cb = 2 * CO[s] - (EP[s] + PO[s]) / 2
    P(membre_lisse(EP[s], cb, PO[s], 0.17, 0.13, 12, 14), "peau")
    m = PO[s] + Vector((0, -0.03, -0.13))
    P(T(sphere(0.14, 12, 8, 0.85, 1.0, 1.15), m), "peau")                                            # poing en moufle
    P(T(sphere(0.05, 10, 6, 1, 1, 1.3), m + Vector((-s * 0.08, -0.07, 0.04))), "peau")                  # pouce
    # épaulière en coupole, trois piques
    c = EP[s] + Vector((s * 0.03, 0.0, 0.1))
    epaulieres.append(P(T(sphere(0.28, 16, 10, 1.0, 1.0, 0.75, moitie=True), c, (0, s * 28, 0)), "rouille", "Bras" + cote))
    for a, l in ((-35, 0.2), (0, 0.26), (35, 0.2)):
        d = Vector((s * 0.55, math.sin(math.radians(a)) * 0.9, 1.0))
        epine(c + d.normalized() * 0.19, d, l, 0.055, "Bras" + cote)
    # brassard à épines sur l'avant-bras
    # brassard qui suit la courbe du bras (avant-bras : t de 0,62 à 0,92), un peu plus large que lui
    bez = lambda t: (1 - t) ** 2 * EP[s] + 2 * (1 - t) * t * cb + t * t * PO[s]
    t0, t1 = 0.62, 0.92
    a0, a1, am = bez(t0), bez(t1), bez((t0 + t1) / 2)
    ray = lambda t: 0.17 + (0.13 - 0.17) * t + 0.035
    P(membre_lisse(a0, 2 * am - (a0 + a1) / 2, a1, ray(t0), ray(t1), 14, 4), "rouille", "AvantBras" + cote)
    ax = (a1 - a0).normalized()
    dehors = (Vector((s, 0, 0)) - ax * ax.x * s).normalized()
    for t in (0.3, 0.7):
        epine(a0 + (a1 - a0) * t + dehors * 0.17, dehors, 0.13, 0.04, "AvantBras" + cote)
    devant = (Vector((0, -1, 0.3)) - ax * ax.dot(Vector((0, -1, 0.3)))).normalized()
    epine(a0 + (a1 - a0) * 0.5 + devant * 0.17, devant, 0.11, 0.035, "AvantBras" + cote)
sym(bras)

# --- jambes courtes et épaisses, grands pieds, genouillères à pique ---
HA = {s: Vector((s * 0.28, 0.02, 0.64)) for s in (-1, 1)}
GE = {s: Vector((s * 0.35, -0.08, 0.38)) for s in (-1, 1)}
CH = {s: Vector((s * 0.34, 0.02, 0.13)) for s in (-1, 1)}
def jambe(s):
    P(membre_lisse(HA[s], 2 * GE[s] - (HA[s] + CH[s]) / 2, CH[s], 0.2, 0.13, 12, 12), "peau")
    P(T(sphere(0.16, 14, 8, 0.95, 1.6, 0.55), (s * 0.35, -0.12, 0.08)), "peau")
    g0 = GE[s] + Vector((0, -0.12, 0.02))
    P(T(sphere(0.15, 12, 8, 1.0, 0.6, 1.1, moitie=True), g0, (90, 0, 0)), "rouille")
    epine(g0 + Vector((0, -0.06, 0)), (0, -1, 0.15), 0.12, 0.04)
sym(jambe)

# --- pagne de toile, ceinture de cuir à grosse boucle ---
P(S(prisme(16, [0.46, 0.5, 0.51], [0.5, 0.6, 0.72], ry=0.9, decal=[(0, -0.02)] * 3), 1), "toile")
P(T(A(0.36, 0.03, 0.34, 0.02, 2), (0, -0.47, 0.48), (-5, 0, 0)), "toile")                              # pan devant
P(T(A(0.38, 0.03, 0.32, 0.02, 2), (0, 0.43, 0.5), (5, 0, 0)), "toile")                                 # pan derrière
P(T(A(0.12, 0.012, 0.1, 0.008, 1), (-0.1, -0.492, 0.44), (-5, 0, -8)), "piece_toile")                  # pièce rapiécée
P(S(prisme(16, [0.53, 0.54], [0.66, 0.76], ry=0.9, decal=[(0, -0.03)] * 2), 1), "cuir")
P(T(A(0.14, 0.04, 0.12, 0.015, 1), (0, -0.53, 0.71)), "rouille")                                     # boucle
P(T(A(0.07, 0.03, 0.05, 0.01, 1), (0, -0.545, 0.71)), "cuir")

# --- épines de la cuirasse : trois rangs tout autour (il pique de tous les côtés) ---
tir = rayons([cuirasse])
for z, n, dec, l in ((0.86, 10, 0.0, 0.2), (1.06, 10, 0.5, 0.23), (1.24, 8, 0.0, 0.18)):
    c = Vector((0, -0.03, z))
    for i in range(n):
        a = 2 * math.pi * (i + dec) / n
        d = Vector((math.cos(a), math.sin(a), 0))
        if abs(d.x) > 0.8 and z > 1.15: continue              # pas sous les épaulières
        hit = tir(c + d * 1.5, -d)
        if hit is None: continue
        p, nr = hit
        epine(p, nr + Vector((0, 0, 0.15)), l, 0.055)

corps = g.assembler("Corps")

# ================= Squelette, poids, animations =================
pts = dict(H=H, EP=EP, CO=CO, PO=PO, HA=HA, GE=GE, CH=CH)
colonne = [Vector((0, 0.02, 0.64)), Vector((0, 0.0, 0.86)), Vector((0, -0.03, 1.06)), Vector((0, -0.06, 1.3))]
pieds = {s: Vector((s * 0.35, -0.34, 0.05)) for s in (-1, 1)}
arm = equiper(corps, "Gobelin_Epines", pts, K, colonne, pieds, marge=0.08, forces=g.forces)
anims_touche_mort(arm)

# --- Attente (boucle 4 s) : souffle lourd, épaules qui roulent, gratte le sol du pied ---
c = R.Clip(arm, "Attente", 120)
souffle = lambda k: {"Torse": (3 * k, 0, 0), "Ventre": (1 * k, 0, 0), "BrasG": (-4 * k, -3 * k, 0), "BrasD": (-4 * k, 3 * k, 0),
                     "AvantBrasG": (-10, 0, 0), "AvantBrasD": (-10, 0, 0)}
c.pose(0, souffle(0))
c.pose(20, R.fusion(souffle(1), {"Tete": (0, 0, 20), "Cou": (0, 0, 8)}), {"Bassin": (0, 0, 0.012)})
c.pose(40, R.fusion(souffle(0), {"Tete": (4, 0, -22), "Cou": (0, 0, -8), "OreilleD": (0, 0, -10)}))
c.pose(55, R.fusion(souffle(1), {"CuisseD": (-18, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-10, 0, 0), "Torse": (4, -4, 0)}), {"Bassin": (0.02, 0, 0.01)})
c.pose(64, R.fusion(souffle(1), {"CuisseD": (8, 0, 0), "JambeD": (24, 0, 0), "PiedD": (-6, 0, 0), "Torse": (4, -4, 0)}), {"Bassin": (0.02, 0, 0.01)})
c.pose(74, R.fusion(souffle(0), {"Torse": (0, 0, 0)}))
c.pose(95, R.fusion(souffle(1), {"Torse": (0, 5, 0), "Tete": (-6, 0, 6), "OreilleG": (0, 0, 8), "OreilleD": (0, 0, -8)}), {"Bassin": (-0.015, 0, 0.012)})
c.pose(120, souffle(0))

# --- Marche (boucle 1 s) : pas lourds et écartés, le buste roule d'un côté à l'autre ---
c = R.Clip(arm, "Marche", 30)
pas = {"CuisseG": (-26, 0, 0), "JambeG": (10, 0, 0), "PiedG": (14, 0, 0),
       "CuisseD": (20, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-12, 0, 0),
       "BrasG": (14, -4, 0), "AvantBrasG": (-14, 0, 0), "BrasD": (-16, 4, 0), "AvantBrasD": (-22, 0, 0),
       "Torse": (8, -8, -8), "Ventre": (2, -4, -4), "Tete": (-6, 6, 8), "OreilleG": (0, 0, 8), "OreilleD": (0, 0, 8)}
passe = {"CuisseG": (-4, 0, 0), "JambeG": (6, 0, 0), "CuisseD": (-26, 0, 0), "JambeD": (50, 0, 0), "PiedD": (-10, 0, 0),
         "BrasG": (-2, 0, 0), "BrasD": (-2, 0, 0), "AvantBrasG": (-16, 0, 0), "AvantBrasD": (-16, 0, 0),
         "Torse": (10, 0, 0), "Tete": (-7, 0, 0)}
c.pose(0, pas, {"Bassin": (0.03, 0, -0.03)})
c.pose(8, passe, {"Bassin": (0, 0, 0.03)})
c.pose(15, sym_(pas), {"Bassin": (-0.03, 0, -0.03)})
c.pose(23, sym_(passe), {"Bassin": (0, 0, 0.03)})
c.pose(30, pas, {"Bassin": (0.03, 0, -0.03)})

# --- Annonce (0,75 s) : se ramasse tête baissée, pointe du casque en avant, racle le sol du pied droit ---
baisse = {"Torse": (18, 0, 0), "Ventre": (8, 0, 0), "Cou": (-6, 0, 0), "Tete": (0, 0, 0),
          "BrasG": (-30, -14, 0), "AvantBrasG": (-45, 0, 0), "BrasD": (-30, 14, 0), "AvantBrasD": (-45, 0, 0),
          "CuisseG": (-38, 0, 0), "JambeG": (50, 0, 0), "PiedG": (-14, 0, 0),
          "CuisseD": (-10, 0, 0), "JambeD": (40, 0, 0), "PiedD": (-20, 0, 0),
          "OreilleG": (28, 0, 0), "OreilleD": (28, 0, 0)}
racle = R.fusion(baisse, {"CuisseD": (14, 0, 0), "JambeD": (38, 0, 0), "PiedD": (-12, 0, 0)})
c = R.Clip(arm, "Annonce", 22)
c.pose(0, {})
c.pose(7, baisse, {"Bassin": (0, 0.03, -0.08)})
c.pose(12, racle, {"Bassin": (0, 0.03, -0.08)})
c.pose(16, baisse, {"Bassin": (0, 0.03, -0.08)})
c.pose(19, racle, {"Bassin": (0, 0.03, -0.08)})
c.pose(22, baisse, {"Bassin": (0, 0.03, -0.08)})

# --- Attaque (1 s) : ruée tête baissée (0,45 s, foulées rapides) puis arrêt brutal, reprend son souffle ---
course = {"Torse": (24, 0, -6), "Ventre": (8, 0, 0), "Cou": (-12, 0, 0), "Tete": (-6, 0, 0),
          "BrasG": (-50, -18, 0), "AvantBrasG": (-50, 0, 0), "BrasD": (-20, 18, 0), "AvantBrasD": (-55, 0, 0),
          "CuisseG": (-55, 0, 0), "JambeG": (40, 0, 0), "PiedG": (-6, 0, 0),
          "CuisseD": (25, 0, 0), "JambeD": (45, 0, 0), "PiedD": (-18, 0, 0),
          "OreilleG": (45, 0, 0), "OreilleD": (45, 0, 0)}
foulee = R.fusion(sym_(course), {"Torse": (24, 0, 6), "Ventre": (8, 0, 0), "Cou": (-12, 0, 0), "Tete": (-6, 0, 0)})
arret = {"Torse": (-10, 0, 0), "Ventre": (-4, 0, 0), "Tete": (-14, 0, 0), "BrasG": (-25, -20, 0), "BrasD": (-25, 20, 0),
         "AvantBrasG": (-30, 0, 0), "AvantBrasD": (-30, 0, 0),
         "CuisseG": (-40, 0, 0), "JambeG": (30, 0, 0), "PiedG": (8, 0, 0), "CuisseD": (-6, 0, 0), "JambeD": (36, 0, 0),
         "OreilleG": (-20, 0, 0), "OreilleD": (-20, 0, 0)}
c = R.Clip(arm, "Attaque", 30)
c.pose(0, baisse, {"Bassin": (0, 0.03, -0.08)})
c.pose(3, course, {"Bassin": (0, 0.0, -0.04)})
c.pose(6, foulee, {"Bassin": (0, 0.0, 0.0)})
c.pose(9, course, {"Bassin": (0, 0.0, -0.04)})
c.pose(12, foulee, {"Bassin": (0, 0.0, 0.0)})
c.pose(16, arret, {"Bassin": (0, 0.0, -0.06)})
c.pose(22, R.fusion(arret, {"Torse": (12, 0, 0), "Tete": (-4, 0, 0), "BrasG": (-6, -10, 0), "BrasD": (-6, 10, 0)}), {"Bassin": (0, 0, -0.03)})
c.pose(30, {})

sortie(args, arm, [corps], SORTIE,
       [("Attente", 0), ("Attente", 55), ("Marche", 0), ("Marche", 8), ("Annonce", 12), ("Annonce", 22),
        ("Attaque", 3), ("Attaque", 6), ("Attaque", 16), ("Touche", 3), ("Mort", 5), ("Mort", 24), ("Mort", 46)], e=1.6,
       pieds_poses=("Attente", "Marche", "Annonce", "Attaque", "Touche"))
