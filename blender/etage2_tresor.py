# Étage 2, salle du butin : le grand tas du trésor volé par les gobelins. Une montagne de pièces d'or, des coffres
# ouverts qui débordent d'or (dessus, autour), des coupes, une couronne, des gemmes, des pièces éparpillées au sol.
# Posé au milieu de la salle (environ 4,4 x 3,4 m, 1,5 m de haut) : on peut en faire le tour.
# Repère : caméra du jeu en -x -y. Usage : blender -b --factory-startup -P etage2_tresor.py -- apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)

BOIS_GOBELIN = (7, 3)
FER = (2, 1)
ROUGE = (3, 2)
CYAN = (5, 1)
VIOLET = (3, 1)
VERT = (1, 2)

# Le tas : demi-ellipsoïde bosselé (demi-axes AX, AY, AZ).
AX, AY, AZ = 1.55, 1.15, 0.95


def hauteur_tas(x, y):
    k = 1 - (x / AX) ** 2 - (y / AY) ** 2
    return AZ * math.sqrt(k) if k > 0 else 0.0


def mat(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.85):
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o


def piece(pos, rnd, r=0.07):
    """Pièce d'or : disque à 8 pans, un peu penché."""
    bm = prisme(8, [r, r], [0, 0.018])
    return T(bm, pos, (rnd.uniform(-35, 35), rnd.uniform(-35, 35), rnd.uniform(0, 45)))


def tas(rnd):
    bm = L.bmesh.new()
    L.bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
    L.bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.02], context='VERTS')
    for v in bm.verts:
        z = max(0.0, v.co.z)
        bosse = 1 + rnd.uniform(-0.06, 0.06) + 0.08 * math.sin(v.co.x * 9) * math.cos(v.co.y * 7)
        v.co = Vector((v.co.x * AX * bosse, v.co.y * AY * bosse, z * AZ * bosse))
    bord = [e for e in bm.edges if e.is_boundary]
    if bord: L.bmesh.ops.holes_fill(bm, edges=bord)
    return bm


def coupe(pos, rnd, h=0.26):
    p = [(0.55, 0), (0.6, 0.06), (0.15, 0.12), (0.12, 0.5), (0.5, 0.62), (0.75, 1.0), (0.65, 1.0), (0.42, 0.68), (0, 0.66)]
    bm = L.tour([(a * h * 0.5, z * h) for a, z in p], 10)
    return T(bm, pos, (rnd.uniform(-25, 25), rnd.uniform(-25, 25), 0))


def couronne(pos):
    bms = [prisme(12, [0.16, 0.16, 0.15], [0, 0.07, 0.08])]
    for k in range(6):
        a = 2 * math.pi * k / 6
        bms.append(T(prisme(4, [0.035, 0.0], [0, 0.1]), (math.cos(a) * 0.15, math.sin(a) * 0.15, 0.07)))
    bm = L.fusionner(*bms)
    return T(bm, pos, (14, -8, 20))


def gemme(pos, r):
    bm = L.bmesh.new(); L.bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    return T(bm, pos, (0, 0, 0), (1, 1, 0.75))


def coffre(pos, lacet, penche, rnd, dores, bois, fers):
    """Coffre ouvert qui déborde d'or (couvercle rabattu à l'arrière)."""
    w, d, h = 0.9, 0.56, 0.44
    corps = [B(w, d, 0.06, centre_bas=True),
             T(B(w, 0.06, h, centre_bas=True), (0, -d / 2 + 0.03, 0)), T(B(w, 0.06, h, centre_bas=True), (0, d / 2 - 0.03, 0)),
             T(B(0.06, d, h, centre_bas=True), (-w / 2 + 0.03, 0, 0)), T(B(0.06, d, h, centre_bas=True), (w / 2 - 0.03, 0, 0))]
    # Couvercle bombé ouvert vers l'arrière (charnière en haut du dos).
    cv = L.fusionner(T(B(w + 0.03, d + 0.02, 0.08), (0, -d / 2, 0.04)),
                     T(B(w + 0.03, d - 0.08, 0.07, haut_reduit=(1.0, 0.7)), (0, -d / 2, 0.115)))
    cv = T(cv, (0, 0, 0), (-110, 0, 0))   # ouvert : basculé vers l'arrière autour de la charnière
    cv = T(cv, (0, d / 2, h))
    ferrures = [T(B(0.07, d + 0.02, h + 0.02, centre_bas=True), (x, 0, -0.01)) for x in (-w / 2 + 0.16, w / 2 - 0.16)]
    ferrures.append(T(B(0.12, 0.04, 0.12), (0, -d / 2 - 0.02, h - 0.06)))      # serrure
    # L'or qui déborde : dôme bosselé et pièces qui coulent par-devant.
    dome = L.sphere(1.0, 10, 6, moitie=True)
    for v in dome.verts:
        v.co = Vector((v.co.x * (w / 2 - 0.02), v.co.y * (d / 2 - 0.02), v.co.z * rnd.uniform(0.16, 0.24)))
    dome = T(dome, (0, 0, h - 0.04))
    pieces = [piece((rnd.uniform(-0.38, 0.38), -d / 2 - rnd.uniform(0.0, 0.35), rnd.uniform(0.0, h)), rnd) for _ in range(12)]

    def poser(bms):
        return [T(T(b, (0, 0, 0), (penche, 0, lacet)), pos) for b in bms]
    bois += poser(corps + [cv]); fers += poser(ferrures); dores += poser([dome] + pieces)


def tresor(r, rnd):
    dores, bois, fers = [], [], []
    rouges, cyans, violets, verts = [], [], [], []
    dores.append(tas(rnd))
    # Pièces sur le tas et autour, au sol.
    for _ in range(260):
        a = rnd.uniform(0, 2 * math.pi); t = math.sqrt(rnd.uniform(0, 1)) * 0.98
        x, y = math.cos(a) * AX * t, math.sin(a) * AY * t
        dores.append(piece((x, y, hauteur_tas(x, y) - 0.004), rnd))
    for _ in range(70):
        a = rnd.uniform(0, 2 * math.pi); t = rnd.uniform(1.0, 1.4)
        dores.append(piece((math.cos(a) * AX * t, math.sin(a) * AY * t, 0.0), rnd))
    # Coffres ouverts : un en haut, les autres à moitié enfouis sur les flancs et au pied.
    for x, y, lacet, penche in ((0.05, 0.2, -12, -6), (-1.25, -0.55, 35, 10), (1.2, -0.65, -30, 12),
                                (-0.6, 0.95, 170, 8), (1.45, 0.6, -120, 0), (-1.7, 0.55, 110, 0)):
        z = max(0.0, hauteur_tas(x, y) - 0.22)
        coffre(Vector((x, y, z)), lacet, penche, rnd, dores, bois, fers)
    # Coupes, couronne, gemmes.
    for x, y in ((-0.55, -0.6), (0.75, -0.3), (-0.2, 0.75), (1.75, -0.95), (-1.9, -0.3)):
        dores.append(coupe((x, y, hauteur_tas(x, y) - 0.03), rnd))
    dores.append(couronne((0.35, -0.75, hauteur_tas(0.35, -0.75) - 0.02)))
    for k in range(22):
        a = rnd.uniform(0, 2 * math.pi); t = math.sqrt(rnd.uniform(0, 1)) * 0.95
        x, y = math.cos(a) * AX * t, math.sin(a) * AY * t
        [rouges, cyans, violets, verts][k % 4].append(gemme((x, y, hauteur_tas(x, y) + 0.02), rnd.uniform(0.045, 0.07)))
    mat("Or", dores, r, L.OR, 0, 1.6, clair=0.05, sombre=0.7)
    mat("Coffres", bois, r, BOIS_GOBELIN, 0, 1.4)
    mat("Ferrures", fers, r, FER, 0, 1.4, clair=0.3, sombre=0.9)
    for nom, l, case in (("Rubis", rouges, ROUGE), ("Saphirs", cyans, CYAN), ("Amethystes", violets, VIOLET), ("Emeraudes", verts, VERT)):
        if l: mat(nom, l, r, case, clair=0.1, sombre=0.5)


def principal():
    L.reset()
    r = L.vide("TasTresor")
    tresor(r, random.Random(11))
    L.bpy.context.view_layer.update()
    print("TRIANGLES", L.triangles())
    if SORTIE: L.apercu(SORTIE, taille=600, vues=2, yaw=45, pitch=40, marge=1.05)
    if FBX: L.exporter(FBX)


if __name__ == "__main__":
    principal()
