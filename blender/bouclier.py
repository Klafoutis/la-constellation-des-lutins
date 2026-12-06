# Gardien au bouclier (étage 1) : statue de pierre d'un guerrier antique barbu, pavois démesuré.
# Modélisé par pièces propres (cages subdivisées, biseaux arrondis) pour un ombrage lissé net.
# Version ennemi (pierre nette, yeux bleu clair) ; « dormante » : mousse, fissures, morceaux cassés.
# Repère Blender : z en haut, face vers -y, pieds en z = 0. Hauteur ~2.2 m.
# Usage : blender -b --factory-startup -P bouclier.py -- apercu.png [dormante] [tete] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, sphere, prisme, membre, tore, arrondie as A, adoucie as S
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DORMANTE = "dormante" in args
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/bouclier.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)

L.reset()
racine = L.vide("Statue_Bouclier")
corps, tete = [], []

def sym(f):
    for s in (-1, 1): f(s)

# ================= Jambes =================
# Version ennemi : chaque jambe est un objet à part, sur un pivot à la hanche (JambeG / JambeD) : le jeu les fait marcher.
HANCHE = 0.92
jambes = {-1: [], 1: []}
def jambe(s):
    x = s * 0.25
    dest = corps if DORMANTE else jambes[s]
    dest.append(T(A(0.3, 0.44, 0.17, 0.05, 2, (0.85, 0.7), True), (x, -0.07, 0)))     # botte
    dest.append(prisme(10, [0.125, 0.14, 0.155, 0.15], [0.1, 0.25, 0.42, 0.52], decal=[(x, 0)] * 4))
    dest.append(T(A(0.12, 0.09, 0.34, 0.03, 2, (0.75, 1)), (x, -0.13, 0.33)))                  # jambière
    for k in range(2):                                                                         # lanières
        dest.append(T(tore(0.15 + k * 0.006, 0.022, 12, 4), (x, 0, 0.2 + k * 0.13)))
    dest.append(T(sphere(0.135, 12, 7, 1, 1.05, 0.9), (x, -0.07, 0.55)))                     # genou
    dest.append(prisme(10, [0.165, 0.19, 0.19], [0.52, 0.75, 0.92], decal=[(x, 0), (x * 0.95, 0), (x * 0.9, 0)]))
sym(jambe)

# ================= Jupe de lanières (deux rangs) =================
for rang, (r, zh, zb, n) in enumerate(((0.43, 1.0, 0.6, 9), (0.46, 0.97, 0.69, 9))):
    for k in range(n):
        t = 2 * math.pi * (k + rang * 0.5) / n
        b = A(0.2, 0.055, zh - zb, 0.02, 1, (1.12, 1))
        T(b, (0, 0, -(zh - zb) / 2), (-7, 0, 0))
        T(b, (math.cos(t) * r * 1.05, math.sin(t) * r * 0.82, zh), (0, 0, math.degrees(t) + 90))
        corps.append(b)

# ================= Torse =================
corps.append(T(sphere(0.5, 14, 8, 1.0, 0.68, 0.72), (0, 0.02, 1.36)))                        # poitrine
corps.append(prisme(16, [0.39, 0.41, 0.44], [0.9, 1.1, 1.3], ry=0.78))                         # ventre
for k, z in enumerate((1.0, 1.09, 1.18)):                                                      # bandes de plates
    corps.append(T(tore(0.405 + k * 0.016, 0.034, 16, 5), (0, 0, z), echelle=(1, 0.8, 1)))
corps.append(T(tore(0.425, 0.05, 16, 5), (0, 0, 0.93), echelle=(1.02, 0.8, 1)))                # ceinture
corps.append(T(A(0.22, 0.08, 0.17, 0.025, 2), (0, -0.36, 0.93)))                              # boucle
corps.append(T(A(0.12, 0.05, 0.09, 0.015, 2), (0, -0.41, 0.93)))
corps.append(T(A(0.08, 0.11, 0.44, 0.03, 2, (0.8, 1)), (0, -0.3, 1.36), (6, 0, 0)))          # arête du plastron
corps.append(T(tore(0.26, 0.035, 14, 5), (0, -0.02, 1.62), (8, 0, 0), echelle=(1.1, 0.9, 1)))  # col

# ================= Cape (cage subdivisée : plis doux) =================
cape = L.bmesh.new()
cols, lignes = 8, 4
g = []
for i in range(lignes + 1):
    v = i / lignes
    z = 1.64 - v * 1.12
    larg = 0.48 + v * 0.24
    rang = []
    for j in range(cols + 1):
        u = j / cols * 2 - 1
        ang = u * 1.25
        r = 0.4 + v * 0.12
        pli = math.sin(u * 6.0) * 0.045 * (0.25 + v)
        rang.append(cape.verts.new((math.sin(ang) * larg, math.cos(ang) * r * 0.75 + 0.07 + pli + v * 0.1, z)))
    g.append(rang)
for i in range(lignes):
    for j in range(cols):
        cape.faces.new((g[i][j], g[i][j + 1], g[i + 1][j + 1], g[i + 1][j]))
ext = L.bmesh.ops.extrude_face_region(cape, geom=list(cape.faces))
L.bmesh.ops.translate(cape, vec=(0, 0.06, 0), verts=[e for e in ext["geom"] if isinstance(e, L.bmesh.types.BMVert)])
L.bmesh.ops.recalc_face_normals(cape, faces=cape.faces)
corps.append(S(cape, 1))

# ================= Épaulières : trois lames =================
def epauliere(s):
    for k in range(3):
        b = sphere(0.25 - k * 0.03, 12, 5, 1.0, 1.05, 0.55, moitie=True)
        T(b, (s * (0.5 + k * 0.055), 0.02, 1.56 - k * 0.095), (0, s * (22 + k * 13), 0))
        corps.append(b)
sym(epauliere)
corps.append(prisme(10, [0.13, 0.12], [1.58, 1.8]))                                            # cou

# ================= Tête : visage, casque à nasal =================
tete.append(T(sphere(0.175, 16, 10, 0.95, 1.0, 1.12), (0, -0.01, 1.88)))
tete.append(S(T(A(0.3, 0.12, 0.07, 0.02, 1), (0, -0.155, 1.925)), 1))                          # arcade
tete.append(S(T(A(0.06, 0.1, 0.12, 0.02, 1, (0.5, 0.6)), (0, -0.19, 1.83), (-15, 0, 0)), 1))  # nez
sym(lambda s: tete.append(T(sphere(0.06, 8, 5, 1, 0.7, 0.8), (s * 0.08, -0.14, 1.79))))      # pommettes
tete.append(prisme(16, [0.215, 0.21, 0.165, 0.08, 0.0], [1.9, 1.99, 2.1, 2.19, 2.23]))         # bombe du casque
tete.append(T(tore(0.215, 0.036, 20, 6), (0, 0, 1.93)))                                          # bandeau
for k in range(4):                                                                               # nervures
    t = math.pi / 4 + k * math.pi / 2
    tete.append(membre((math.cos(t) * 0.205, math.sin(t) * 0.205, 1.95), (0, 0, 2.225), 0.026, 0.016, 6))
tete.append(T(A(0.055, 0.045, 0.19, 0.018, 2, (0.8, 1)), (0, -0.215, 1.85)))                   # nasal
sym(lambda s: tete.append(T(A(0.045, 0.17, 0.21, 0.02, 2, (1, 0.8)), (s * 0.18, -0.04, 1.84), (0, s * 6, s * -8))))

# ================= Barbe : moustache, masse, trois tresses =================
sym(lambda s: tete.append(membre((s * 0.02, -0.19, 1.78), (s * 0.145, -0.15, 1.7), 0.036, 0.016, 8)))
tete.append(T(sphere(0.16, 12, 8, 1.05, 0.75, 1.0), (0, -0.14, 1.72)))
tete.append(S(prisme(8, [0.15, 0.13, 0.07], [1.74, 1.6, 1.46], ry=0.55, decal=[(0, -0.17), (0, -0.23), (0, -0.28)]), 1))
for s, longueur in ((-1, 5), (0, 7), (1, 5)):
    for k in range(longueur):
        p = Vector((s * (0.08 - k * 0.006), -0.25 - k * 0.012, 1.68 - k * 0.07))
        r = 0.062 - k * 0.004
        tete.append(T(sphere(r, 8, 5, 1.0, 0.85, 0.7), p, (0, s * 12 * (1 if k % 2 else -1), 0)))   # mèche
    k = longueur - 1
    tete.append(T(tore(0.03, 0.015, 10, 4), (s * (0.08 - k * 0.006), -0.25 - k * 0.012, 1.68 - k * 0.07)))

# ================= Bras et pavois (pivot aux épaules, animé par le jeu) =================
pivot = L.vide("Bouclier", (0, -0.3, 1.35), racine)
def loc(p): return (p[0], p[1] + 0.3, p[2] - 1.35)
bras, pav = [], []
def un_bras(s):
    ep, co, ma = Vector((s * 0.56, -0.02, 1.47)), Vector((s * 0.62, -0.28, 1.02)), Vector((s * 0.36, -0.6, 1.14))
    bras.append(L.tube(loc(ep), loc(co), loc(ma), 0.135, 0.11, 14, 10))                    # bras d'un seul tenant
    bras.append(T(sphere(0.11, 12, 8, 1, 1.1, 1), loc(ma)))                                 # poing
sym(un_bras)

lx, lz, ep_b, cz, yb = 1.25, 1.4, 0.12, 0.82, -0.8
def bombe(b, cx=0.0, coupes=5):
    for k in range(-coupes, coupes + 1):
        gg = list(b.verts) + list(b.edges) + list(b.faces)
        L.bmesh.ops.bisect_plane(b, geom=gg, plane_co=(k * lx / (2 * coupes + 2) - cx, 0, 0), plane_no=(1, 0, 0))
    for v in b.verts: v.co.y += ((v.co.x + cx) / (lx / 2)) ** 2 * 0.1
    return b
def yfront(x): return yb - ep_b / 2 + (x / (lx / 2)) ** 2 * 0.1
pav.append(T(bombe(A(lx, ep_b, lz, 0.025, 1)), loc((0, yb, cz))))
for (cx, cz2, sx, sz) in ((0, lz / 2 - 0.055, lx, 0.11), (0, -lz / 2 + 0.055, lx, 0.11), (lx / 2 - 0.055, 0, 0.11, lz), (-lx / 2 + 0.055, 0, 0.11, lz)):
    pav.append(T(bombe(A(sx, 0.08, sz, 0.025, 1), cx, 5 if sx > sz else 0), loc((cx, yb - ep_b / 2 - 0.03, cz + cz2))))
for k in range(12):                                                                              # rivets
    d = k / 12 * 2 * (lx + lz)
    if d < lx: x, z = -lx / 2 + d, lz / 2
    elif d < lx + lz: x, z = lx / 2, lz / 2 - (d - lx)
    elif d < 2 * lx + lz: x, z = lx / 2 - (d - lx - lz), -lz / 2
    else: x, z = -lx / 2, -lz / 2 + (d - 2 * lx - lz)
    x *= 0.912; z *= 0.92
    pav.append(T(sphere(0.042, 6, 4, 1, 0.8, 1), loc((x, yfront(x) - 0.07, cz + z))))
etoile = L.etoile(0.44, 0.18, 0.08)
L._biseau(etoile, 0.012, 1)
pav.append(T(etoile, loc((0, yfront(0) + 0.005, cz + 0.05))))
pav.append(T(sphere(0.17, 16, 8, 1, 0.6, 1), loc((0, yfront(0) - 0.07, cz + 0.05))))          # umbo
pav.append(T(tore(0.19, 0.028, 20, 6), loc((0, yfront(0) - 0.03, cz + 0.05)), (90, 0, 0)))

# ================= Cassures (dormante), objets, peinture =================
if DORMANTE:
    def fissure(points, r=0.024):   # un sillon par segment (chaque coupe doit être un volume fermé sans recouvrement)
        return [membre(a, b, r, r * 0.7, 3) for a, b in zip(points, points[1:])]
    def eclat(pos, taille, rot): return T(L.boite(*taille), pos, rot)
    def surpav(pts): return [loc((x, yfront(x) - 0.012, z)) for x, z in pts]
    tete = L.couper_pieces(tete, [eclat((0.1, -0.02, 2.17), (0.3, 0.36, 0.16), (0, 30, 10)),        # pointe du casque
                                  eclat((-0.05, -0.33, 1.3), (0.14, 0.14, 0.14), (30, 0, 20))])     # bout de tresse
    corps = L.couper_pieces(corps, [eclat((0.72, 0.05, 1.6), (0.22, 0.26, 0.2), (0, -30, 15)),      # épaulière ébréchée
                                    ] + fissure([(-0.2, -0.33, 1.55), (-0.12, -0.34, 1.4), (-0.18, -0.34, 1.27), (-0.1, -0.33, 1.12)]))
    pav = L.couper_pieces(pav, [eclat(loc((0.62, -0.88, 0.1)), (0.6, 0.6, 0.5), (0, 45, 0)),       # coin arraché
                                eclat(loc((-0.25, -0.88, 1.56)), (0.3, 0.6, 0.22), (0, 25, 0)),     # entaille du bord
                                ] + fissure(surpav([(-0.35, 1.38), (-0.25, 1.2), (-0.33, 1.02), (-0.2, 0.85), (-0.27, 0.6)]), 0.03)
                                  + fissure(surpav([(0.12, 0.5), (0.28, 0.34), (0.22, 0.18)]), 0.028))

ob_corps = L.groupe("Corps", corps, racine)
ob_tete = L.groupe("Tete", tete, racine)
ob_bras = L.groupe("Bras", bras, pivot)
ob_pav = L.groupe("Plaque", pav, pivot, angle=40)
obs = [ob_corps, ob_tete, ob_bras, ob_pav]
if not DORMANTE:
    for s in (-1, 1):
        nom = "G" if s < 0 else "D"
        piv = L.vide("Jambe" + nom, (s * 0.25, 0, HANCHE), racine)
        obs.append(L.groupe("Cuisse" + nom, [T(b, (-s * 0.25, 0, -HANCHE)) for b in jambes[s]], piv))

L.peindre_pierre(obs, L.PIERRE, 0.0, 2.2)
if DORMANTE:
    L.mousse_peau(obs, graine=5, seuil=0.55, pente=0.5, epaisseur=0.018)
else:
    bleu = L.lumineux("yeux", (0.45, 0.85, 1.0), 6.0)
    sym(lambda s: L.objet("Oeil" + ("G" if s < 0 else "D"), T(sphere(0.026, 10, 6, 1.3, 0.6, 0.8), (s * 0.065, -0.17, 1.875)), racine).data.materials.append(bleu))

print("TRIANGLES", L.triangles(), [(o.name, sum(p.loop_total - 2 for p in o.data.polygons)) for o in obs])
L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=0.78)
if "tete" in args: L.apercu(SORTIE.replace(".png", "_tete.png"), taille=300, yaw=20, pitch=15, cadre=((0, -0.15, 1.68), 0.42))
if FBX: L.exporter(FBX)
