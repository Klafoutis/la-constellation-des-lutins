# Finitions de l'étage 1, style KayKit : grande porte du hall, tapis, gouffre du pont, marchand, escalier.
# Usage : blender -b --factory-startup -P finitions.py -- <nom> [args] apercu.png [sortie.fbx]
#   porte | tapis <largeur> <longueur> | gouffre | marchand | marche | palier | rampe
# Repère Blender : z en haut, l'avant regarde -y (+z dans Unity après l'export).
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0]
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
NUM = [float(a) for a in args[1:] if a.replace(".", "", 1).isdigit()]
O8 = math.pi / 8
ROUGE = (3, 2)
CREME = (0, 3)
VIOLET = (3, 1)
PEAU = (1, 1)
CUIR = (1, 3)
rnd = random.Random(3)

def piece(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.75):
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o); L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o
def mousse(o, nappes, boite, coulure=0.15, graine=1):
    L.mousse_nappes(o, nappes, graine=graine, epaisseur=0.03, boite=boite, segs=12, rangs=3, facettes=True, coulure=coulure)
def joindre(nom):
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in bpy.context.scene.objects: o.select_set(False)
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = nom; o.data.name = nom
    o.parent = None
    return o
def sphere_facettes(r, sub=1):
    b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=sub, radius=r); return b

L.reset()
if NOM == "porte":
    # Grande porte du hall : deux battants de planches cerclés de fer (anneaux des deux côtés), montants de pierre
    # à chapiteau, linteau, seuil. Origine au milieu du seuil, battants centrés en y = 0 (0.3 d'épaisseur).
    r = L.vide("Grande porte")
    pierre = [T(B(4.3, 0.8, 0.08, 0.02, (1, 1), True), (0, 0, -0.02))]                         # seuil
    for s in (-1, 1):
        x = s * 2.5
        pierre += [T(B(1.0, 1.0, 0.22, 0.04, (0.94, 0.94), True), (x, -0.05, 0)),            # socle
                   T(B(0.86, 0.86, 1.3, 0.03, (1, 1), True), (x, -0.05, 0.22)),                # fût
                   T(B(1.0, 1.0, 0.18, 0.04, (1.06, 1.06), True), (x, -0.05, 1.52)),           # chapiteau
                   T(B(0.7, 0.7, 0.16, 0.04, (0.7, 0.7), True), (x, -0.05, 1.7))]              # pointe
    pierre.append(T(B(4.2, 0.5, 0.26, 0.04, (1, 1), True), (0, 0, 1.44)))                      # linteau
    pierre.append(T(B(0.6, 0.6, 0.32, 0.04, (0.8, 0.9), True), (0, 0, 1.5)))                   # clé
    o = piece("Pierre", pierre, r, L.PIERRE, 0, 1.86, 0.15, 0.8)
    mousse(o, [((-2.6, -0.4), 0.35), ((2.4, 0.4), 0.3), ((0.3, -0.3), 0.25)], (3.0, 0.55, 1.9), 0.2)
    planches, fer = [], []
    for s in (-1, 1):
        for k in range(5):                                                                     # planches verticales
            x = s * (0.03 + 0.2 + k * 0.4)
            h = 1.4 + rnd.uniform(-0.03, 0.0)
            planches.append(T(B(0.37, 0.24, h, 0.025, (1, 1), True), (x, rnd.uniform(-0.01, 0.01), 0.04)))
        for y in (-0.135, 0.135):                                                              # cadre (traverses)
            for z in (0.3, 1.0):
                planches.append(T(B(1.95, 0.05, 0.16, 0.015), (s * 1.02, y, z)))
        for y in (-0.16, 0.16):
            for z in (0.3, 1.0):                                                               # pentures
                fer.append(T(B(1.9, 0.03, 0.09, 0.012), (s * 1.02, y, z)))
                fer.append(T(B(0.16, 0.035, 0.16, 0.02), (s * 1.92, y, z)))                    # gond
                for k in range(5):
                    fer.append(T(B(0.05, 0.03, 0.05, 0.012), (s * (0.2 + k * 0.4), y * 1.12, z)))   # clous
        for y in (-1, 1):                                                                      # anneaux
            fer.append(T(prisme(8, [0.07, 0.07], [0, 0.03], rot=O8), (s * 0.3, y * 0.17, 0.92), (90, 0, 0)))
            a = L.tore(0.1, 0.022, 12, 5)
            fer.append(T(a, (s * 0.3, y * 0.2, 0.82), (90, 0, 0)))
    piece("Bois", planches, r, L.BOIS, 0, 1.44, 0.2, 0.85)
    piece("Fer", fer, r, L.PIERRE_SOMBRE, 0, 1.44, 0.15, 0.6)
elif NOM == "tapis":
    # Tapis rouge à bordure dorée, losanges au centre, franges crème aux deux bouts. Long selon y, posé sur z = 0.
    W, LG = NUM[0], NUM[1]
    E = 0.025
    r = L.vide("Tapis")
    piece("Champ", [B(W, LG, E, 0.008, (1, 1), True)], r, ROUGE, clair=0.72, sombre=0.72)
    bord, filet = [], []
    for s in (-1, 1):                                                                          # bordure
        bord.append(T(B(0.13, LG - 0.2, 0.006), (s * (W / 2 - 0.165), 0, E)))
        bord.append(T(B(W - 0.2, 0.13, 0.006), (0, s * (LG / 2 - 0.165), E)))
        filet.append(T(B(0.035, LG - 0.66, 0.005), (s * (W / 2 - 0.36), 0, E)))
        filet.append(T(B(W - 0.68, 0.035, 0.005), (0, s * (LG / 2 - 0.36), E)))
    n = max(1, int((LG - 1.2) / 1.5))
    pas = (LG - 1.0) / n
    for i in range(n):                                                                         # losanges
        y = -LG / 2 + 0.5 + pas * (i + 0.5)
        t = min(0.6, (W - 0.9) * 0.5)
        bord.append(T(B(t, t, 0.006), (0, y, E), (0, 0, 45)))
        filet.append(T(B(t * 0.45, t * 0.45, 0.008), (0, y, E), (0, 0, 45)))
        for s in (-1, 1):
            if i < n - 1: bord.append(T(B(0.09, 0.09, 0.006), (0, y + s * 0 + pas / 2, E), (0, 0, 45)))
    piece("Bordure", bord, r, L.OR, clair=0.35, sombre=0.35)
    piece("Filets", filet, r, ROUGE, clair=0.3, sombre=0.3)
    fr = []
    k = int((W - 0.1) / 0.09)
    for s in (-1, 1):
        for i in range(k):
            x = -W / 2 + 0.05 + (W - 0.1) * (i + 0.5) / k
            fr.append(T(B(0.035, 0.12 + rnd.uniform(-0.02, 0.02), 0.008), (x, s * (LG / 2 + 0.05), 0.003)))
    piece("Franges", fr, r, CREME, clair=0.2, sombre=0.2)
    joindre("Tapis")
elif NOM == "gouffre":
    # Gouffre de 2 x 18 m (ouverture centrée, bord en z = 0) : parois de blocs ébréchés qui plongent dans le noir.
    # Le côté x < 0 longe le pont : sa paroi ne commence qu'en dessous de la masse du pont.
    r = L.vide("Gouffre")
    LX, LY, P = 2.0, 18.0, 4.0
    blocs = []
    def paroi(axe, cote, longueur, z0):
        z = z0
        while z > -P:
            h = rnd.uniform(0.45, 0.8)
            u = -longueur / 2
            decal = rnd.uniform(0, 0.6)
            u += -decal
            while u < longueur / 2:
                w = rnd.uniform(0.6, 1.3)
                c = max(-longueur / 2, u) + 0, min(longueur / 2, u + w)
                if c[1] - c[0] > 0.1:
                    m = (c[0] + c[1]) / 2
                    sail = rnd.uniform(-0.06, 0.1)
                    if axe == 'x':
                        blocs.append(T(B(c[1] - c[0] - 0.04, 0.4, h - 0.04, 0.04 if z > -1.6 else 0), (m, cote * (LY / 2 + 0.2 - sail), z - h / 2)))
                    else:
                        blocs.append(T(B(0.4, c[1] - c[0] - 0.04, h - 0.04, 0.04 if z > -1.6 else 0), (cote * (LX / 2 + 0.2 - sail), m, z - h / 2)))
                u += w
            z -= h
    paroi('y', 1, LY + 0.4, 0.0)        # paroi extérieure (contre le mur de la salle)
    paroi('y', -1, LY + 0.4, -1.0)      # sous le pont
    paroi('x', 1, LX, 0.0)
    paroi('x', -1, LX, 0.0)
    o = piece("Parois", blocs, r, L.PIERRE_SOMBRE, -P, 0.0, 0.25, 1.0)
    rebord = []
    for s in (-1, 1):                                                                          # pierres du rebord
        for x in (-0.5, 0.5):
            rebord.append(T(B(0.97, 0.5, 0.22, 0.04, (0.95, 0.9)), (x + rnd.uniform(-0.03, 0.03), s * (LY / 2 + 0.17), -0.06), (0, 0, rnd.uniform(-3, 3))))
    o2 = piece("Rebord", rebord, r, L.PIERRE, -0.3, 0.05, 0.25, 0.7)
    piece("Fond", [T(B(LX + 1.0, LY + 1.0, 0.1), (0, 0, -P))], r, L.NOIR, clair=1.0, sombre=1.0)
elif NOM == "marchand":
    # Marchand ambulant : petit bonhomme rond en grande cape violette, chapeau pointu à large bord, grande barbe
    # blanche, nez rond, sac à dos chargé de casseroles. Regarde -y. ~1.8 m chapeau compris.
    r = L.vide("Marchand")
    cape = L.tour([(0.5, 0.0), (0.52, 0.08), (0.48, 0.5), (0.4, 0.9), (0.3, 1.1), (0.16, 1.2), (0, 1.22)], 10)
    piece("Cape", [cape], r, VIOLET, 0, 1.22, 0.2, 0.85)
    tete = T(sphere_facettes(0.27), (0, -0.02, 1.32))
    nez = T(sphere_facettes(0.09), (0, -0.3, 1.27))
    mains = [T(sphere_facettes(0.09), (s * 0.38, -0.32, 0.86)) for s in (-1, 1)]
    piece("Peau", [tete, nez] + mains, r, PEAU, 0.8, 1.6, 0.2, 0.6)
    barbe = L.tour([(0.0, 0.55), (0.12, 0.62), (0.26, 0.85), (0.3, 1.05), (0.28, 1.22), (0.0, 1.3)], 8, ry=0.75)
    piece("Yeux", [T(sphere_facettes(0.035, 0), (s * 0.1, -0.24, 1.38)) for s in (-1, 1)], r, L.NOIR, clair=0.8, sombre=0.8)
    piece("Barbe", [T(barbe, (0, -0.18, 0)), T(B(0.38, 0.1, 0.07, 0.02), (0, -0.25, 1.33))], r, CREME, 0.55, 1.35, 0.05, 0.4)
    bras = []
    for s in (-1, 1):
        bras.append(L.membre((s * 0.36, -0.05, 1.08), (s * 0.4, -0.25, 0.88), 0.11, 0.1, 6))
    piece("Manches", bras, r, VIOLET, 0.8, 1.1, 0.25, 0.6)
    chap = [T(prisme(10, [0.52, 0.5], [0, 0.05]), (0, 0, 1.53)),
            T(prisme(10, [0.28, 0.2, 0.1, 0.0], [0.0, 0.25, 0.45, 0.6], decal=[(0, 0), (0, 0.03), (0, 0.12), (0, 0.24)]), (0, 0, 1.58))]
    piece("Chapeau", chap, r, VIOLET, 1.5, 2.15, 0.35, 0.95)
    piece("Ruban", [T(prisme(10, [0.29, 0.28], [0, 0.07]), (0, 0, 1.58))], r, L.OR, clair=0.3, sombre=0.3)
    sac = [T(B(0.6, 0.42, 0.7, 0.06, (0.9, 0.9), True), (0, 0.42, 0.55)), T(B(0.66, 0.46, 0.14, 0.04), (0, 0.42, 1.2))]
    piece("Sac", sac, r, CUIR, 0.5, 1.3, 0.2, 0.8)
    obj = [T(prisme(8, [0.13, 0.13], [0, 0.16], rot=O8), (0.42, 0.45, 0.7), (0, 90, 0)),
           T(prisme(8, [0.1, 0.12], [0, 0.18], rot=O8), (-0.08, 0.5, 1.28)),
           L.membre((0.25, 0.4, 1.25), (0.3, 0.55, 1.75), 0.025, 0.02, 6)]
    piece("Casseroles", obj, r, L.PIERRE_SOMBRE, 0.4, 1.8, 0.2, 0.6)
    piece("Lanterne", [T(B(0.12, 0.12, 0.16, 0.02), (0.3, 0.56, 1.66))], r, L.FEU, clair=0.1, sombre=0.2)
elif NOM == "marche":
    # Marche de l'escalier monumental : 7 x 0.8 m, 8 cm de haut, nez arrondi clair, contremarche sombre.
    r = L.vide("Marche")
    bl, x = [], -3.5
    while x < 3.49:
        w = min(3.5 - x, rnd.choice([1.2, 1.4, 1.75]))
        bl.append(T(B(w - 0.03, 0.78, 0.08, 0.025, (1, 0.96), True), (x + w / 2, 0, 0)))
        x += w
    piece("Pierre", bl, r, L.PIERRE, 0, 0.08, 0.1, 0.85)
elif NOM == "palier":
    # Palier : grandes dalles de 1.5 m encadrées d'une bordure, 8 cm de haut, rosace au centre.
    r = L.vide("Palier")
    bl = []
    for s in (-1, 1):
        bl.append(T(B(9.0, 0.5, 0.08, 0.025, (1, 1), True), (0, s * 2.75, 0)))
        bl.append(T(B(0.5, 5.0, 0.08, 0.025, (1, 1), True), (s * 4.25, 0, 0)))
    o = piece("Bordure", bl, r, L.PIERRE_SOMBRE, 0, 0.08, 0.15, 0.8)
    dl = []
    for i in range(5):
        for j in range(3):
            dl.append(T(B(1.56, 1.62, 0.07, 0.02, (1, 1), True), (-3.2 + i * 1.6, -1.67 + j * 1.67, 0), (0, 0, rnd.uniform(-1, 1))))
    piece("Dalles", dl, r, L.PIERRE, 0, 0.07, 0.12, 0.7)
    piece("Rosace", [T(prisme(16, [1.0, 0.95], [0.0, 0.085]), (0, 0, 0))], r, L.PIERRE_SOMBRE, 0, 0.085, 0.2, 0.6)
    piece("Etoile", [T(L.etoile(0.82, 0.36, 0.012, 8), (0, 0, 0.085), (-90, 0, 0))], r, L.OR, clair=0.35, sombre=0.35)
elif NOM == "rampe":
    # Rampe de l'escalier : balustrade de pierre, 5 m le long de y, 0.9 m de haut : main courante, balustres, socle.
    r = L.vide("Rampe")
    p = [T(B(0.42, 5.0, 0.16, 0.03, (1, 1), True), (0, 0, 0)), T(B(0.44, 5.0, 0.12, 0.03, (1, 1), True), (0, 0, 0.78))]
    for s in (-1, 1):
        p.append(T(B(0.46, 0.46, 0.86, 0.03, (1, 1), True), (0, s * 2.27, 0)))
        p.append(T(B(0.5, 0.5, 0.12, 0.03, (0.8, 0.8), True), (0, s * 2.27, 0.86)))
    for k in range(9):
        y = -1.8 + k * 0.45
        p.append(T(prisme(8, [0.07, 0.11, 0.06, 0.06, 0.1, 0.07], [0.16, 0.3, 0.42, 0.5, 0.66, 0.78], rot=O8), (0, y, 0)))
    o = piece("Pierre", p, r, L.PIERRE, 0, 0.98, 0.12, 0.8)
    mousse(o, [((0.0, -2.2), 0.35), ((0.1, 1.2), 0.3)], (0.3, 2.6, 1.0), 0.15)

print("TRIANGLES", L.triangles())
if SORTIE: L.apercu(SORTIE, taille=360, vues=2, yaw=35, pitch=30, marge=0.9)
if FBX: L.exporter(FBX)
