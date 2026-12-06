# Petits décors de l'étage 1, style KayKit (facettes, chanfreins francs, mousse à facettes sur la pierre).
# Usage : blender -b --factory-startup -P decors.py -- <nom> apercu.png [sortie.fbx]
#   nom : creneau | niche | autel | foyer | mannequin | bac | ratelier
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0]
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
O8 = math.pi / 8
TISSU = (3, 2)
rnd = random.Random(5)

def piece(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.75):
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o); L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o
def mousse(o, nappes, boite, coulure=0.15, graine=1):
    L.mousse_nappes(o, nappes, graine=graine, epaisseur=0.03, boite=boite, segs=12, rangs=3, facettes=True, coulure=coulure)

L.reset()
if NOM == "creneau":        # merlon de rempart : 0.5 x 1.2 x 0.5 (long selon y), chapeau en bâtière, joint visible
    r = L.vide("Creneau")
    o = piece("Pierre", [B(0.5, 1.2, 0.42, 0.04, (1, 1), True), T(B(0.58, 1.28, 0.1, 0.03, (0.9, 0.96), True), (0, 0, 0.42))],
              r, L.PIERRE, 0, 0.52)
    mousse(o, [((0.1, -0.35), 0.25), ((-0.1, 0.4), 0.2)], (0.29, 0.64, 0.52), 0.08)
elif NOM == "niche":        # niche murale qui abrite une statue : 0.4 x 1.8 x 2.6, ouverte vers +x
    r = L.vide("Niche")
    p = [T(B(0.4, 1.8, 0.2, 0.03, (1, 1), True), (0, 0, 0)), T(B(0.4, 1.8, 0.24, 0.03, (1, 1), True), (0, 0, 2.36)),
         T(B(0.2, 1.4, 2.2, 0.0, (1, 1), True), (-0.1, 0, 0.18))]
    for s in (-1, 1):
        p.append(T(B(0.4, 0.22, 2.2, 0.03, (1, 1), True), (0, s * 0.79, 0.18)))                        # jambages
        p.append(T(B(0.46, 0.3, 0.16, 0.03, (1, 1), True), (0.02, s * 0.75, 2.2)))                     # impostes
    p.append(T(B(0.46, 0.5, 0.3, 0.03, (1, 0.6), True), (0.02, 0, 2.3)))                               # clé
    o = piece("Pierre", p, r, L.PIERRE_SOMBRE, 0, 2.6)
    mousse(o, [((0.0, -0.6), 0.25), ((0.05, 0.55), 0.22)], (0.2, 0.9, 0.2), 0.1)
elif NOM == "autel":        # autel de la chapelle : 3 x 1.2 x 1, nappe rouge qui retombe devant, deux bougies
    r = L.vide("Autel")
    o = piece("Pierre", [B(3.0, 1.2, 0.15, 0.04, (1, 1), True), T(B(2.7, 1.0, 0.7, 0.03, (1, 1), True), (0, 0, 0.15)),
                         T(B(3.1, 1.3, 0.15, 0.04, (1, 1), True), (0, 0, 0.85))]
              + [T(B(0.36, 0.06, 0.5, 0.0), (x, -0.51, 0.25)) for x in (-0.9, 0.9)], r, L.PIERRE, 0, 1)
    mousse(o, [((-1.35, 0.5), 0.3), ((1.4, -0.45), 0.25)], (1.55, 0.65, 1.0), 0.12)
    piece("Nappe", [T(B(3.14, 0.8, 0.04, 0.0), (0, 0.0, 1.0)), T(B(0.9, 0.04, 0.55, 0.0), (0, -0.42, 0.49))], r, TISSU, 0.45, 1.05, 0.3, 0.8)
    for x in (-1.1, 1.1):
        piece("Bougie", [T(prisme(8, [0.07, 0.07], [1.04, 1.3], rot=O8), (x, 0.2, 0))], r, L.BLANC, 1, 1.3, 0.1, 0.4)
elif NOM == "foyer":        # foyer de la forge : 3 x 2 x 1.2, cuve de pierre, cendres et tas de braises froides, hotte basse
    r = L.vide("Foyer")
    p = [B(3.0, 2.0, 0.2, 0.04, (1, 1), True), T(B(2.8, 1.8, 0.9, 0.04, (1, 1), True), (0, 0, 0.2)),
         T(B(3.0, 2.0, 0.12, 0.04, (1, 1), True), (0, 0, 1.08))]
    for s in (-1, 1):
        p.append(T(B(0.3, 0.3, 0.9, 0.03, (0.8, 0.8), True), (s * 1.3, 0.8, 1.2)))                     # montants de hotte
    p.append(T(B(3.0, 0.5, 0.5, 0.04, (0.9, 0.8), True), (0, 0.8, 2.1)))                               # hotte
    o = piece("Pierre", p, r, L.PIERRE_SOMBRE, 0, 2.6)
    mousse(o, [((-1.3, -0.8), 0.3)], (1.5, 1.0, 1.2), 0.15)
    piece("Cendres", [T(B(2.4, 1.4, 0.06, 0.02), (0, -0.1, 1.17))], r, L.NOIR, clair=0.4, sombre=0.7)
    # braises froides : un tas de charbons gris-noir à facettes qui remplit le foyer, quelques-uns sur la margelle
    tas = L.tour([(1.2, 1.17), (1.0, 1.27), (0.6, 1.36), (0.0, 1.4)], 10, True, True, ry=0.6)
    for v in tas.verts: v.co.z += rnd.uniform(-0.02, 0.03); v.co.y -= 0.1
    br = [tas]
    for i in range(60):
        b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=1, radius=rnd.uniform(0.1, 0.17))
        x, y = rnd.uniform(-1.1, 1.1), rnd.uniform(-0.7, 0.45)
        bosse = 0.2 * (1 - (x / 1.2) ** 2) * (1 - ((y + 0.1) / 0.8) ** 2)
        br.append(T(b, (x, y, 1.2 + bosse), (rnd.uniform(0, 40), 0, rnd.uniform(0, 90)), (1.2, 1, 0.6)))
    for x, y in ((1.25, -0.85), (-0.9, -0.92)):
        b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=1, radius=0.09)
        br.append(T(b, (x, y, 1.22), (0, 0, 30), (1.2, 1, 0.6)))
    piece("Braises", br, r, L.NOIR, 1.15, 1.4, 0.3, 0.9)
elif NOM == "mannequin":    # mannequin d'entraînement : poteau, traverse des bras, sac de paille ficelé, socle croisé
    r = L.vide("Mannequin")
    piece("Bois", [prisme(8, [0.12, 0.11], [0.0, 1.7], rot=O8), T(B(1.1, 0.14, 0.14, 0.03), (0, 0, 1.05)),
                   T(B(0.7, 0.16, 0.12, 0.03, (1, 1), True), (0, 0, 0)), T(B(0.16, 0.7, 0.12, 0.03, (1, 1), True), (0, 0, 0))],
          r, L.BOIS, 0, 1.7, 0.2, 0.8)
    sac = L.bmesh.new(); L.bmesh.ops.create_icosphere(sac, subdivisions=1, radius=1)
    paille = [T(sac, (0, 0, 1.5), (0, 0, 15), (0.24, 0.22, 0.26)), T(prisme(8, [0.24, 0.27, 0.27, 0.24], [0.6, 0.65, 1.15, 1.2], rot=O8), (0, 0, 0))]
    piece("Paille", paille, r, (1, 1), 0.6, 1.8, 0.2, 0.7)
    piece("Corde", [T(prisme(8, [0.28, 0.28], [0.82, 0.88], rot=O8), (0, 0, 0)), T(prisme(8, [0.16, 0.16], [1.3, 1.34], rot=O8), (0, 0, 0))],
          r, L.BOIS, clair=0.6, sombre=0.9)
elif NOM == "bac":          # bac de trempe de la forge : 1.6 x 1 x 0.7, planches cerclées de fer, eau sombre
    r = L.vide("Bac")
    bois = [B(1.6, 1.0, 0.1, 0.02, (1, 1), True)]
    for s in (-1, 1):
        bois.append(T(B(1.6, 0.1, 0.6, 0.02, (1, 1), True), (0, s * 0.45, 0.1)))
        bois.append(T(B(0.1, 0.8, 0.6, 0.02, (1, 1), True), (s * 0.75, 0, 0.1)))
    piece("Bois", bois, r, L.BOIS, 0, 0.7, 0.2, 0.8)
    cercles = []
    for z in (0.18, 0.56):                                  # cerclages : quatre bandes autour du bac
        for sg in (-1, 1):
            cercles.append(T(B(1.68, 0.06, 0.08, 0.02, (1, 1), True), (0, sg * 0.52, z)))
            cercles.append(T(B(0.06, 1.08, 0.08, 0.02, (1, 1), True), (sg * 0.82, 0, z)))
    piece("Fer", cercles, r, L.PIERRE_SOMBRE, clair=0.3, sombre=0.7)
    piece("Eau", [T(B(1.4, 0.8, 0.02, 0.0), (0, 0, 0.55))], r, (5, 1), clair=0.3, sombre=0.3)
elif NOM == "ratelier":     # râtelier d'armes de l'armurerie : 1.8 x 0.4 x 1.4, lances, épées et hache posées devant
    r = L.vide("Ratelier")
    bois = []
    for sx in (-1, 1):
        bois.append(T(B(0.14, 0.3, 1.4, 0.025, (1, 1), True), (sx * 0.83, 0, 0)))          # montants
        bois.append(T(B(0.22, 0.55, 0.1, 0.025, (1, 1), True), (sx * 0.83, 0, 0)))         # pieds
    bois.append(T(B(1.9, 0.18, 0.12, 0.03), (0, 0, 1.36)))                                 # chapeau
    bois.append(T(B(1.66, 0.12, 0.1, 0.025), (0, 0, 0.95)))                                # barre d'appui
    bois.append(T(B(1.66, 0.34, 0.08, 0.025), (0, 0, 0.16)))                               # tablette du bas
    piece("Bois", bois, r, L.BOIS, 0, 1.4, 0.2, 0.8)
    manches, fers = [], []
    def poser(bms, x, rx, rz, y=-0.09):
        return [T(b, (x, y, 0.2), (rx, 0, rz)) for b in bms]
    for x, rz in ((-0.6, 4), (-0.42, -3), (-0.24, 2)):                                     # lances
        manches += poser([prisme(6, [0.026, 0.026], [0.0, 1.6])], x, -6, rz)
        fers += poser([prisme(4, [0.055, 0.0], [1.6, 1.85]), T(prisme(6, [0.034, 0.034], [1.55, 1.62]), (0, 0, 0))], x, -6, rz)
    for x, rz in ((0.05, -3), (0.25, 4)):                                                  # épées, pointe en bas
        fers += poser([T(B(0.075, 0.018, 0.78, 0.008, (0.2, 1), True), (0, 0, 0.0)), T(B(0.24, 0.05, 0.05, 0.01), (0, 0, 0.8))], x, -5, rz)
        manches += poser([prisme(6, [0.024, 0.024], [0.82, 1.0]), T(prisme(6, [0.04, 0.04], [1.0, 1.05]), (0, 0, 0))], x, -5, rz)
    manches += poser([prisme(6, [0.03, 0.028], [0.0, 1.05])], 0.55, -7, -5)                # hache
    fers += poser([T(B(0.28, 0.035, 0.2, 0.01, (0.55, 1)), (0.12, 0, 0.92))], 0.55, -7, -5)
    piece("Manches", manches, r, L.BOIS, 0, 1.8, 0.35, 0.85)
    piece("Fer", fers, r, L.PIERRE_SOMBRE, 0, 1.9, 0.25, 0.65)

print("TRIANGLES", L.triangles())
if SORTIE: L.apercu(SORTIE, taille=300, vues=2, yaw=35, pitch=30, marge=0.9)
if FBX: L.exporter(FBX)
