# Enfant au lance-pierre (étage 1) : statue de pierre d'un enfant en petite tunique à capuche rabattue, besace à la
# ceinture, cheveux en bataille. Même style que le gardien et la guerrière (pièces propres, ombrage lissé).
# Version ennemi (yeux bleu clair) ; « dormante » : mousse en volume, fissures, branche du lance-pierre cassée.
# Repère Blender : z en haut, face vers -y, pieds en z = 0. Hauteur ~1.0 m.
# Hiérarchie pour le jeu : LancePierre (pivot, fourche tenue à gauche) > Poche (recule quand l'élastique se tend)
# > CaillouEnPoche (pierre visible pendant la visée). Élastiques G/D : de chaque pointe de fourche vers la poche.
# Usage : blender -b --factory-startup -P lance_pierre.py -- apercu.png [dormante] [tete] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, sphere, prisme, membre, tore, arrondie as A, adoucie as S
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DORMANTE = "dormante" in args
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/lance_pierre.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)

L.reset()
racine = L.vide("Statue_LancePierre")
corps, tete = [], []
def sym(f):
    for s in (-1, 1): f(s)

# ================= Jambes, bottines =================
# Version ennemi : chaque jambe sur un pivot à la hanche (JambeG / JambeD), le jeu la fait marcher.
HANCHE = 0.3
jambes = {-1: [], 1: []}
def jambe(s):
    x = s * 0.075
    dest = corps if DORMANTE else jambes[s]
    dest.append(prisme(10, [0.05, 0.055], [0.06, 0.3], decal=[(x, 0), (x, 0)]))
    dest.append(T(A(0.1, 0.16, 0.08, 0.03, 2, (0.85, 0.75), True), (x, -0.025, 0)))
    dest.append(T(tore(0.055, 0.014, 12, 5), (x, 0, 0.1)))
sym(jambe)

# ================= Tunique (cage subdivisée), ceinture, besace =================
def tunique():
    bm = L.bmesh.new()
    n, rangs = 16, 4
    anneaux = []
    for i in range(rangs + 1):
        v = i / rangs                       # 0 = épaules, 1 = ourlet
        z = 0.64 - v * 0.41
        r = 0.13 + v * 0.07
        a = [bm.verts.new((math.cos(2 * math.pi * k / n) * (r + 0.012 * v * math.sin(5 * 2 * math.pi * k / n)),
                           math.sin(2 * math.pi * k / n) * (r + 0.012 * v * math.sin(5 * 2 * math.pi * k / n)) * 0.85, z)) for k in range(n)]
        anneaux.append(a)
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    bm.faces.new(list(reversed(anneaux[0]))); bm.faces.new(anneaux[-1])
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return S(bm, 1)
corps.append(tunique())
corps.append(T(tore(0.155, 0.018, 16, 5), (0, 0, 0.42), echelle=(1, 0.86, 1)))                  # ceinture
corps.append(T(A(0.045, 0.02, 0.04, 0.008, 1), (0, -0.135, 0.42)))                             # boucle
corps.append(T(A(0.13, 0.07, 0.12, 0.03, 2), (0.15, -0.02, 0.36), (0, 0, -15)))                # besace
corps.append(T(A(0.12, 0.035, 0.05, 0.015, 2), (0.155, -0.045, 0.415), (12, 0, -15)))          # rabat de la besace
corps.append(L.tube((-0.11, -0.03, 0.62), (0.02, -0.14, 0.52), (0.15, -0.03, 0.43), 0.012, 0.012, 8, 8))  # bandoulière
# capuche rabattue : un bourrelet souple sur les épaules et dans le dos
corps.append(T(tore(0.12, 0.04, 18, 8), (0, 0.01, 0.635), (-10, 0, 0), echelle=(1.05, 1.0, 0.8)))
corps.append(T(sphere(0.1, 14, 8, 1.1, 0.55, 0.9), (0, 0.11, 0.58), (15, 0, 0)))
sym(lambda s: corps.append(T(sphere(0.07, 12, 8, 1, 1, 0.9), (s * 0.14, 0, 0.6))))              # épaules
corps.append(prisme(10, [0.045, 0.04], [0.62, 0.7]))                                            # cou

# ================= Tête : grosse tête d'enfant, cheveux en bataille simples =================
tete.append(T(sphere(0.16, 20, 14, 0.95, 0.92, 1.0), (0, 0, 0.84)))
tete.append(T(sphere(0.022, 10, 6, 1, 0.9, 0.9), (0, -0.148, 0.83)))                            # nez
sym(lambda s: tete.append(T(sphere(0.035, 10, 6, 0.6, 0.8, 1), (s * 0.15, 0, 0.83))))           # oreilles
# cheveux en bataille, à facettes (ombrage plat) : une calotte basse résolution dont des sommets du dessus et des
# côtés sont tirés en mèches pointues, dans des directions un peu différentes
import random as _r
rnd = _r.Random(9)
cheveux = L.bmesh.new()
L.bmesh.ops.create_icosphere(cheveux, subdivisions=2, radius=0.165)
for v in cheveux.verts: v.co.z *= 0.82
# mèches pointues (pyramides à facettes) plantées dans la calotte, dressées dans tous les sens
meches = []
for k in range(14):
    az = 2 * math.pi * k / 14 + rnd.uniform(-0.2, 0.2)
    if -0.6 < math.sin(az) and math.cos(az) < -0.8: continue             # rien juste devant le visage
    el = rnd.uniform(0.35, 1.2)                                          # élévation : du côté vers le dessus
    n = Vector((math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el) * 0.9 + 0.1)).normalized()
    base = Vector((n.x * 0.15, n.y * 0.15, n.z * 0.12))
    d = (n + Vector((rnd.uniform(-0.3, 0.3), rnd.uniform(0, 0.35), rnd.uniform(0.1, 0.4)))).normalized()
    p = prisme(4, [rnd.uniform(0.05, 0.065), 0.0], [0, rnd.uniform(0.08, 0.13)], rot=rnd.uniform(0, 1.5))
    L.bmesh.ops.transform(p, matrix=L.Matrix.Translation(base) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=p.verts)
    meches.append(p)
for x, rz in ((-0.07, 25), (0.03, -10)):                                 # frange : deux mèches couchées sur le front
    p = prisme(4, [0.05, 0.0], [0, 0.09], rot=0.4)
    d = Vector((x * 4, -0.8, -0.45)).normalized()
    L.bmesh.ops.transform(p, matrix=L.Matrix.Translation(Vector((x, -0.11, 0.07))) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=p.verts)
    meches.append(p)
cheveux = L.fusionner(cheveux, *meches)
T(cheveux, (0, 0.035, 0.905), (-14, 0, 0))
cheveux_bm = [cheveux]

# ================= Bras : gauche tendu tient la fourche, droit tient la poche =================
LP = Vector((0.05, -0.35, 0.6))
lp = L.vide("LancePierre", tuple(LP), racine)
def l(p): return tuple(Vector(p) - LP)
bras_g = [L.tube((-0.14, 0, 0.6), (-0.1, -0.19, 0.55), (0.03, -0.31, 0.52), 0.058, 0.05, 14, 8),
          T(sphere(0.052, 12, 8), (0.04, -0.34, 0.52))]
bras_d = [L.tube((0.14, 0, 0.6), (0.16, -0.14, 0.52), (0.08, -0.24, 0.63), 0.058, 0.05, 14, 8),
          T(sphere(0.052, 12, 8), (0.065, -0.26, 0.65))]
corps += bras_g + bras_d

# fourche (dans le pivot LancePierre) : manche, deux branches en V
fourche = [L.tube(l((0.05, -0.35, 0.47)), l((0.05, -0.35, 0.53)), l((0.05, -0.35, 0.58)), 0.015, 0.016, 8, 3)]
for s in (-1, 1):
    fourche.append(L.tube(l((0.05, -0.35, 0.57)), l((0.05 + s * 0.045, -0.35, 0.62)), l((0.05 + s * 0.06, -0.35, 0.7)), 0.014, 0.011, 8, 6))
    fourche.append(T(sphere(0.014, 8, 5), l((0.05 + s * 0.06, -0.35, 0.7))))
# poche (pivot enfant) et sa pierre
poche = L.vide("Poche", (0, 0.05, 0.14), lp)
POCHE = LP + Vector((0, 0.05, 0.14))
pochette = [T(sphere(0.035, 12, 8, 1.3, 0.6, 0.9), (0, 0, 0))]
# élastiques : de chaque pointe de la fourche à la poche, pivot à la pointe (le jeu les orientera vers la poche)
elast = {}
for s in (-1, 1):
    pointe = LP + Vector((s * 0.06, 0, 0.1))
    e = L.vide("Elastique" + ("G" if s < 0 else "D"), tuple(pointe - LP), lp)
    elast[s] = (e, [membre((0, 0, 0), tuple(POCHE - pointe), 0.006, 0.006, 6)])

if DORMANTE:
    def fissure(points, r=0.014):
        return [membre(a, b, r, r * 0.7, 3) for a, b in zip(points, points[1:])]
    corps = L.couper_pieces(corps, fissure([(-0.06, -0.15, 0.55), (-0.03, -0.17, 0.45), (-0.07, -0.18, 0.33)]))
    fourche = L.couper_pieces(fourche, [T(L.boite(0.05, 0.08, 0.06), l((0.11, -0.35, 0.69)), (0, 30, 0))])  # branche cassée

ob_corps = L.groupe("Corps", corps, racine)
ob_tete = L.groupe("Tete", tete, racine)
ob_cheveux = L.groupe("Cheveux", cheveux_bm, racine, angle=1)
ob_fourche = L.groupe("Fourche", fourche, lp, angle=50)
ob_poche = L.groupe("Pochette", pochette, poche)
obs = [ob_corps, ob_tete, ob_cheveux, ob_fourche, ob_poche]
if not DORMANTE:
    for s_ in (-1, 1):
        nom = "G" if s_ < 0 else "D"
        piv = L.vide("Jambe" + nom, (s_ * 0.075, 0, HANCHE), racine)
        obs.append(L.groupe("Cuisse" + nom, [T(b, (-s_ * 0.075, 0, -HANCHE)) for b in jambes[s_]], piv))
for s in (-1, 1):
    obs.append(L.groupe("Bande" + ("G" if s < 0 else "D"), elast[s][1], elast[s][0]))
L.peindre_pierre(obs, L.PIERRE, 0.0, 1.05)
caillou = L.objet("CaillouEnPoche", T(sphere(0.03, 10, 7, 1.1, 1, 0.9), (0, -0.005, 0.005)), poche)
L.lisser(caillou, 60); L.peindre(caillou, L.PIERRE_SOMBRE)

if DORMANTE:
    L.mousse_peau([ob_corps, ob_tete, ob_cheveux], graine=21, seuil=0.65, pente=0.5, epaisseur=0.01, exclure=[((0, -0.15, 0.84), 0.07)])
else:
    bleu = L.lumineux("yeux", (0.45, 0.85, 1.0), 6.0)
    sym(lambda s: L.objet("Oeil" + ("G" if s < 0 else "D"), T(sphere(0.02, 8, 5, 1.1, 0.6, 1.2), (s * 0.055, -0.138, 0.86)), racine).data.materials.append(bleu))

print("TRIANGLES", L.triangles(), [(o.name, sum(p.loop_total - 2 for p in o.data.polygons)) for o in obs])
L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=0.8)
if "tete" in args: L.apercu(SORTIE.replace(".png", "_tete.png"), taille=300, yaw=25, pitch=15, cadre=((0, -0.05, 0.85), 0.25))
if FBX: L.exporter(FBX)
