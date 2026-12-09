# Gobelin aux pavés (étage 2) : très grand (~2.6 m), voûté, bras démesurés dont les poings touchent le sol.
# Même tête que les autres gobelins (à l'échelle 1.6). Pagne de toile et ceinture de corde, épaulière de planches
# posées sur l'épaule gauche et tenues par une sangle de cuir qui fait le tour du torse, manille de fer rouillé au
# poignet droit. Il arrache les pavés du sol de la main droite (le pavé tenu est ajouté dans Unity).
# Usage : blender -b --factory-startup -P gobelin_paves.py -- apercu.png [tete|bras|poses|verifier] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from gobelin_base import *

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), ICI + "/gobelin_paves.png")
K = 1.6                      # échelle de la tête
R.ECHELLE_LOC = 2.3          # déplacements des poses communes (Touche, Mort) : gobelin 2.3 fois plus grand

g = Gobelin()
P = g.P

# --- tête, cou ---
H = Vector((0, -0.5, 2.1))
tete(P, H, K)
P(membre((0, -0.3, 1.86), H + Vector((0, 0.06, -0.2)), 0.12, 0.1, 12), "peau")

# --- tronc voûté, torse en tonneau ---
tronc = S(prisme(16, [0.25, 0.33, 0.38, 0.36, 0.24], [0.92, 1.2, 1.5, 1.75, 1.95], ry=0.8,
                 decal=[(0, 0.0), (0, -0.05), (0, -0.12), (0, -0.2), (0, -0.3)]), 1)
P(tronc, "peau")
axe = lambda z: Vector((0, -0.3 * max(0.0, min(1.0, (z - 0.92) / 1.03)) ** 1.3, z))   # axe du torse penché

# --- bras démesurés (poings au sol), grosses mains ---
EP = {s: Vector((s * 0.4, -0.24, 1.8)) for s in (-1, 1)}
CO = {s: Vector((s * 0.62, -0.3, 1.08)) for s in (-1, 1)}
PO = {s: Vector((s * 0.64, -0.46, 0.36)) for s in (-1, 1)}
epaules = {}
def bras(s):
    epaules[s] = P(T(sphere(0.15, 14, 10, 1.15, 1.0, 0.9), EP[s] + Vector((-s * 0.03, 0, 0)), (0, s * 20, 0)), "peau")
    P(membre_lisse(EP[s], 2 * CO[s] - (EP[s] + PO[s]) / 2, PO[s], 0.13, 0.1, 12, 16), "peau")
    m = PO[s] + Vector((0, -0.03, -0.15))
    P(T(sphere(0.14, 12, 8, 0.85, 1.0, 1.15), m), "peau")                                            # poing en moufle
    P(T(sphere(0.06, 10, 6, 1, 1, 1.3), m + Vector((-s * 0.09, -0.08, 0.04))), "peau")                  # pouce
sym(bras)

# --- jambes courtes et arquées, grands pieds ---
HA = {s: Vector((s * 0.2, 0.02, 0.98)) for s in (-1, 1)}
GE = {s: Vector((s * 0.29, -0.12, 0.55)) for s in (-1, 1)}
CH = {s: Vector((s * 0.26, 0.02, 0.15)) for s in (-1, 1)}
def jambe(s):
    P(membre_lisse(HA[s], 2 * GE[s] - (HA[s] + CH[s]) / 2, CH[s], 0.14, 0.09, 12, 12), "peau")
    P(T(sphere(0.15, 14, 8, 0.85, 1.6, 0.55), (s * 0.27, -0.13, 0.08)), "peau")
sym(jambe)

# --- pagne de toile, ceinture de corde ---
P(S(prisme(16, [0.27, 0.3, 0.29], [0.8, 0.92, 1.05], ry=0.82), 1), "toile")                          # culotte courte
P(T(A(0.36, 0.03, 0.42, 0.02, 2), (0, -0.25, 0.8), (-6, 0, 0)), "toile")                              # pan devant
P(T(A(0.38, 0.03, 0.38, 0.02, 2), (0, 0.24, 0.82), (6, 0, 0)), "toile")                               # pan derrière
P(T(A(0.12, 0.012, 0.1, 0.008, 1), (0.08, -0.272, 0.74), (-6, 0, 8)), "piece_toile")                  # pièce rapiécée
P(T(tore(0.3, 0.03, 24, 6), (0, -0.01, 1.0), echelle=(1, 0.84, 1)), "corde")
P(T(A(0.08, 0.03, 0.07, 0.01, 1), (0, -0.27, 1.0)), "rouille")                                        # boucle

# --- épaulière de planches posées sur l'épaule gauche ---
tir = rayons([tronc, epaules[1], epaules[-1]])
planches = []
for dx, dy in ((-0.1, 0.0), (0.0, 0.0), (0.1, 0.0)):
    x = EP[1].x + dx
    hit = tir((x, EP[1].y + dy, 3.0), (0, 0, -1))
    p, n = hit
    ay = (Vector((0, 1, 0)) - n * n.y).normalized()          # longueur de la planche : d'avant en arrière
    ax = ay.cross(n)
    m = Matrix((ax, ay, n)).transposed().to_4x4()
    m.translation = p + n * 0.02
    pl = A(0.11, 0.38, 0.035, 0.01, 1)
    bmesh.ops.transform(pl, matrix=m, verts=pl.verts)
    planches.append(P(pl, "bois"))

# --- sangle de cuir : boucle qui fait le tour du torse, de l'épaule gauche (sur les planches) à l'aisselle droite ---
tir_s = rayons([tronc, epaules[1], epaules[-1]] + planches)
pts, nrm = [], []
for i in range(48):
    t = 2 * math.pi * i / 48
    z = 1.62 + 0.36 * math.cos(t)                         # haut sur l'épaule gauche (t = 0), bas sous le bras droit
    d = Vector((math.cos(t), math.sin(t), 0))
    c = axe(z)
    hit = tir_s(c + d * 1.5 + Vector((0, 0, 0.9 * max(0.0, math.cos(t)) ** 4)), (c - (c + d * 1.5 + Vector((0, 0, 0.9 * max(0.0, math.cos(t)) ** 4)))))
    if hit is None: continue
    p, n = hit
    pts.append(p + n * 0.012); nrm.append(n)
P(sangle(pts, nrm, 0.07, 0.018), "cuir")

# --- manille de fer rouillé au poignet droit ---
P(T(tore(0.12, 0.03, 16, 6), PO[-1] + Vector((0, 0.0, 0.06)), (12, 0, 0)), "rouille")

corps = g.assembler("Corps")

# ================= Squelette, poids, animations =================
pts = dict(H=H, EP=EP, CO=CO, PO=PO, HA=HA, GE=GE, CH=CH)
colonne = [Vector((0, 0.02, 0.92)), Vector((0, -0.04, 1.2)), Vector((0, -0.12, 1.5)), Vector((0, -0.26, 1.82))]
pieds = {s: Vector((s * 0.27, -0.36, 0.05)) for s in (-1, 1)}
arm = equiper(corps, "Gobelin_Paves", pts, K, colonne, pieds, marge=0.09)
anims_touche_mort(arm, mort=False)

# --- Mort (2 s) : titube en arrière, tombe à genoux, puis s'écroule face contre terre, bras le long du corps ---
c = R.Clip(arm, "Mort", 60)
c.pose(0, {})
c.pose(6, {"Torse": (-22, 0, 10), "Ventre": (-8, 0, 0), "Tete": (-30, 0, 6), "BrasG": (18, -12, 0), "BrasD": (18, 12, 0),
           "AvantBrasG": (-25, 0, 0), "AvantBrasD": (-25, 0, 0), "OreilleG": (-25, 0, 0), "OreilleD": (-25, 0, 0),
           "CuisseD": (-20, 0, 0), "JambeD": (25, 0, 0)}, {"Bassin": (0, 0.05, 0)})
c.pose(12, {"Torse": (-12, 0, -6), "Tete": (-20, 0, -10), "BrasG": (8, -6, 0), "BrasD": (8, 6, 0),
            "CuisseG": (-25, 0, 0), "JambeG": (35, 0, 0)}, {"Bassin": (0, 0.06, 0)})
genoux = {"CuisseG": (-80, 0, 0), "JambeG": (115, 0, 0), "PiedG": (-30, 0, 0), "CuisseD": (-80, 0, 0), "JambeD": (115, 0, 0), "PiedD": (-30, 0, 0)}
c.pose(22, R.fusion(genoux, {"Torse": (18, 0, 0), "Ventre": (8, 0, 0), "Tete": (20, 0, 0), "BrasG": (-30, -10, 0), "BrasD": (-30, 10, 0),
                             "OreilleG": (20, 0, 0), "OreilleD": (20, 0, 0)}), {"Bassin": (0, 0, -0.25)})
c.pose(28, R.fusion(genoux, {"Torse": (8, 0, 0), "Tete": (-10, 0, 0), "BrasG": (-20, -10, 0), "BrasD": (-20, 10, 0)}), {"Bassin": (0, 0, -0.25)})
couche = {"Racine": (90, 0, 0), "Tete": (-35, 0, -25), "Cou": (-10, 0, 0), "Torse": (4, 0, 0),
          "BrasG": (10, -18, 0), "AvantBrasG": (-6, 0, 0), "BrasD": (10, 18, 0), "AvantBrasD": (-6, 0, 0),
          "CuisseG": (-10, 0, 0), "JambeG": (20, 0, 0), "PiedG": (40, 0, 0), "CuisseD": (-6, 0, 0), "JambeD": (14, 0, 0), "PiedD": (40, 0, 0),
          "OreilleG": (30, 0, 0), "OreilleD": (30, 0, 0)}
c.pose(36, R.fusion(couche, {"Racine": (-35, 0, 0), "Torse": (10, 0, 0)}, {k: v for k, v in genoux.items()}), {"Racine": (0, -0.05, 0.1)})
c.pose(42, couche, {"Racine": (0, -0.1, 0.05)})
c.pose(46, R.fusion(couche, {"Racine": (-5, 0, 0), "Tete": (6, 0, 0)}), {"Racine": (0, -0.1, 0.06)})
c.pose(52, couche, {"Racine": (0, -0.1, 0.05)})
c.pose(60, couche, {"Racine": (0, -0.1, 0.05)})

# --- Attente (boucle 4 s) : souffle lourd, regarde autour de lui, poings posés au sol qui se déplacent un peu ---
c = R.Clip(arm, "Attente", 120)
souffle = lambda k: {"Torse": (2 + 3 * k, 0, 0), "Ventre": (1 * k, 0, 0), "BrasG": (-3 * k, 0, 0), "BrasD": (-3 * k, 0, 0)}
c.pose(0, souffle(0))
c.pose(20, R.fusion(souffle(1), {"Tete": (0, 4, 28), "Cou": (0, 0, 10), "OreilleG": (0, 0, 10)}), {"Bassin": (0, 0, 0.01)})
c.pose(40, R.fusion(souffle(0), {"Tete": (6, -4, -26), "Cou": (0, 0, -10), "OreilleD": (0, 0, -12)}))
c.pose(60, R.fusion(souffle(1), {"Torse": (0, 6, 0), "BrasG": (-8, 0, 0), "AvantBrasG": (-6, 0, 0), "Tete": (-6, 0, 0)}), {"Bassin": (0.02, 0, 0.01)})
c.pose(80, R.fusion(souffle(0), {"Torse": (0, -6, 0), "BrasD": (-8, 0, 0), "AvantBrasD": (-6, 0, 0), "Tete": (-4, 0, 8),
                                 "OreilleG": (0, 0, -8), "OreilleD": (0, 0, 8)}), {"Bassin": (-0.02, 0, 0)})
c.pose(100, souffle(1), {"Bassin": (0, 0, 0.01)})
c.pose(120, souffle(0))

# --- Marche (boucle 0,8 s) : pas lourds, buste qui roule, bras qui balancent (les poings rasent le sol) ---
c = R.Clip(arm, "Marche", 24)
pas = {"CuisseG": (-28, 0, 0), "JambeG": (10, 0, 0), "PiedG": (16, 0, 0),
       "CuisseD": (22, 0, 0), "JambeD": (34, 0, 0), "PiedD": (-12, 0, 0),
       "BrasG": (16, 0, 0), "AvantBrasG": (-6, 0, 0), "BrasD": (-20, 0, 0), "AvantBrasD": (-14, 0, 0),
       "Torse": (6, -5, -9), "Ventre": (2, -2, -4), "Tete": (-4, 4, 8), "OreilleG": (0, 0, 8), "OreilleD": (0, 0, 8)}
passe = {"CuisseG": (-4, 0, 0), "JambeG": (6, 0, 0), "CuisseD": (-24, 0, 0), "JambeD": (55, 0, 0), "PiedD": (-10, 0, 0),
         "BrasG": (-10, 0, 0), "BrasD": (-10, 0, 0), "AvantBrasG": (-8, 0, 0), "AvantBrasD": (-8, 0, 0),
         "Torse": (8, 0, 0), "Tete": (-5, 0, 0)}
c.pose(0, pas, {"Bassin": (0, 0, -0.03)})
c.pose(6, passe, {"Bassin": (0, 0, 0.04)})
c.pose(12, sym_(pas), {"Bassin": (0, 0, -0.03)})
c.pose(18, sym_(passe), {"Bassin": (0, 0, 0.04)})
c.pose(24, pas, {"Bassin": (0, 0, -0.03)})

# --- Annonce lancer (0,9 s) : se penche, ramasse un pavé de la main droite, l'arme au-dessus de l'épaule ---
penche = {"Torse": (22, 0, -10), "Ventre": (10, 0, 0), "Tete": (-18, 0, 0),
          "BrasD": (-58, 0, 4), "AvantBrasD": (-10, 0, 0), "MainD": (20, 0, 0), "BrasG": (-62, 0, -6), "AvantBrasG": (-10, 0, 0),
          "CuisseG": (-30, 0, 0), "JambeG": (45, 0, 0), "PiedG": (-15, 0, 0),
          "CuisseD": (-30, 0, 0), "JambeD": (45, 0, 0), "PiedD": (-15, 0, 0)}
arme = {"Torse": (-10, 0, -28), "Ventre": (-4, 0, -10), "Tete": (8, 0, 24),
        "BrasD": (-160, 0, 20), "AvantBrasD": (-75, 0, 0), "MainD": (20, 0, 0),
        "BrasG": (-45, 0, -15), "AvantBrasG": (-20, 0, 0),
        "CuisseG": (-18, 0, 0), "JambeG": (22, 0, 0), "PiedG": (-4, 0, 0), "CuisseD": (8, 0, 0), "JambeD": (14, 0, 0),
        "OreilleG": (20, 0, 0), "OreilleD": (20, 0, 0)}
c = R.Clip(arm, "AnnonceLancer", 27)
c.pose(0, {})
c.pose(9, penche, {"Bassin": (0, 0.02, -0.12)})
c.pose(13, R.fusion(penche, {"MainD": (15, 0, 0), "AvantBrasD": (-6, 0, 0)}), {"Bassin": (0, 0.02, -0.12)})
c.pose(22, arme, {"Bassin": (0, 0.03, -0.03)})
c.pose(27, R.fusion(arme, {"BrasD": (-5, 0, 0), "Torse": (-3, 0, -3)}), {"Bassin": (0, 0.03, -0.035)})

# --- Attaque lancer (0,6 s) : le pavé part au début du clip ---
lance = {"Torse": (24, 0, 20), "Ventre": (8, 0, 8), "Tete": (-8, 0, -14),
         "BrasD": (-95, 0, -10), "AvantBrasD": (-5, 0, 0), "BrasG": (-45, 0, 15), "AvantBrasG": (-10, 0, 0),
         "CuisseG": (-34, 0, 0), "JambeG": (34, 0, 0), "PiedG": (-6, 0, 0), "CuisseD": (14, 0, 0), "JambeD": (24, 0, 0), "PiedD": (-12, 0, 0)}
c = R.Clip(arm, "Attaque", 18)
c.pose(0, arme, {"Bassin": (0, 0.03, -0.03)})
c.pose(4, lance, {"Bassin": (0, -0.08, -0.06)})
c.pose(8, R.fusion(lance, {"BrasD": (45, 0, -20), "Torse": (4, 0, 4)}), {"Bassin": (0, -0.09, -0.06)})
c.pose(18, {})

# --- Annonce balayage (0,9 s) : lève les deux bras au-dessus de la tête, se ramasse ---
leve = {"Torse": (-14, 0, 0), "Ventre": (-6, 0, 0), "Tete": (10, 0, 0),
        "BrasG": (-155, 0, -25), "AvantBrasG": (-35, 0, 0), "BrasD": (-155, 0, 25), "AvantBrasD": (-35, 0, 0),
        "CuisseG": (-22, 0, 0), "JambeG": (30, 0, 0), "PiedG": (-8, 0, 0), "CuisseD": (-22, 0, 0), "JambeD": (30, 0, 0), "PiedD": (-8, 0, 0),
        "OreilleG": (25, 0, 0), "OreilleD": (25, 0, 0)}
c = R.Clip(arm, "AnnonceBalayage", 27)
c.pose(0, {})
c.pose(18, leve, {"Bassin": (0, 0.02, -0.06)})
c.pose(23, R.fusion(leve, {"BrasG": (-6, 0, 0), "BrasD": (-6, 0, 0), "Torse": (-3, 0, 0)}), {"Bassin": (0, 0.02, -0.065)})
c.pose(27, leve, {"Bassin": (0, 0.02, -0.06)})

# --- Attaque balayage (0,6 s) : les bras s'abattent devant lui et balaient le sol de droite à gauche ---
abat = {"Torse": (26, 0, -12), "Ventre": (10, 0, 0), "Tete": (-16, 0, 0),
        "BrasG": (-82, 0, 30), "AvantBrasG": (-14, 0, 0), "BrasD": (-78, 0, 10), "AvantBrasD": (-14, 0, 0),
        "CuisseG": (-34, 0, 0), "JambeG": (45, 0, 0), "PiedG": (-12, 0, 0), "CuisseD": (-34, 0, 0), "JambeD": (45, 0, 0), "PiedD": (-12, 0, 0),
        "OreilleG": (-20, 0, 0), "OreilleD": (-20, 0, 0)}
c = R.Clip(arm, "AttaqueBalayage", 18)
c.pose(0, leve, {"Bassin": (0, 0.02, -0.06)})
c.pose(3, abat, {"Bassin": (0, -0.06, -0.1)})
c.pose(5, R.fusion(abat, {"Torse": (0, 0, 10), "BrasG": (-12, 0, 5), "BrasD": (-12, 0, 8)}), {"Bassin": (0, -0.06, -0.1)})
c.pose(8, R.fusion(abat, {"Torse": (0, 0, 26), "BrasG": (-10, 0, 14), "BrasD": (-10, 0, 22)}), {"Bassin": (0, -0.06, -0.1)})
c.pose(18, {})

sortie(args, arm, [corps], SORTIE,
       [("Attente", 0), ("Attente", 60), ("Marche", 0), ("Marche", 6), ("AnnonceLancer", 9), ("AnnonceLancer", 22),
        ("Attaque", 4), ("Attaque", 8), ("AnnonceBalayage", 18), ("AttaqueBalayage", 3), ("AttaqueBalayage", 8), ("Touche", 3),
        ("Mort", 5), ("Mort", 24), ("Mort", 54)], e=2.4,
       pieds_poses=("Attente", "Marche", "AnnonceLancer", "Attaque", "AnnonceBalayage", "AttaqueBalayage", "Touche"))
