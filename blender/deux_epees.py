# Guerrière aux deux épées (étage 1) : statue de pierre d'une femme élancée, longue jupe drapée, deux lames longues
# et fines, diadème serti d'un saphir. Même style que le gardien (pièces propres, ombrage lissé, une seule pierre).
# Version ennemi (yeux bleu clair) ; « dormante » : mousse en volume, fissures, pointe de lame cassée.
# Repère Blender : z en haut, face vers -y, pieds en z = 0. Hauteur ~1.75 m.
# Chaque bras et son épée sont sur un pivot à l'épaule (EpeeG / EpeeD) : le jeu les fait frapper.
# Usage : blender -b --factory-startup -P deux_epees.py -- apercu.png [dormante] [tete] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, sphere, prisme, membre, tore, arrondie as A, adoucie as S
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DORMANTE = "dormante" in args
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/deux_epees.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)

L.reset()
racine = L.vide("Statue_DeuxEpees")
corps, tete = [], []
def sym(f):
    for s in (-1, 1): f(s)

# ================= Longue jupe drapée (cage subdivisée) =================
def jupe():
    bm = L.bmesh.new()
    n, rangs = 28, 7
    anneaux = []
    for i in range(rangs + 1):
        v = i / rangs                       # 0 = taille, 1 = ourlet
        z = 0.98 - v * 0.95
        r = 0.15 + v * 0.27 + v * v * 0.04
        a = []
        for k in range(n):
            t = 2 * math.pi * k / n
            pli = 0.03 * v * math.sin(t * 7) + 0.012 * v * math.sin(t * 13 + 1)   # plis souples, plus marqués vers le bas
            avance = -0.04 * v if math.sin(t) < 0 else 0.03 * v  # la jupe s'écarte un peu vers l'avant (pas)
            a.append(bm.verts.new((math.cos(t) * (r + pli), math.sin(t) * (r + pli) * 0.9 + avance, z)))
        anneaux.append(a)
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    bm.faces.new(list(reversed(anneaux[0]))); bm.faces.new(anneaux[-1])
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return S(bm, 1)
corps.append(jupe())
# pointes des pieds ; version ennemi : chacune sur un pivot (JambeG / JambeD) que le jeu fait glisser sous la jupe
pieds = {-1: [], 1: []}
sym(lambda s: (corps if DORMANTE else pieds[s]).append(T(A(0.11, 0.2, 0.08, 0.035, 2, (0.8, 0.7), True), (s * 0.1, -0.33, 0))))
corps.append(T(tore(0.185, 0.03, 18, 6), (0, 0, 0.97), echelle=(1, 0.9, 1)))                          # ceinture
corps.append(T(A(0.1, 0.05, 0.1, 0.02, 2), (0, -0.18, 0.97)))                                          # fermoir
corps.append(S(prisme(6, [0.07, 0.06, 0.08], [0.95, 0.65, 0.4], ry=0.35, decal=[(0, -0.19), (0, -0.25), (0, -0.31)]), 1))  # pan d'étoffe

# ================= Buste, plastron léger =================
corps.append(prisme(16, [0.17, 0.16, 0.2], [0.9, 1.08, 1.2], ry=0.9))                                # taille
corps.append(T(sphere(0.24, 16, 10, 1.0, 0.72, 0.85), (0, 0.0, 1.28)))                                # poitrine
corps.append(T(tore(0.15, 0.025, 16, 6), (0, -0.01, 1.43), (6, 0, 0), echelle=(1.15, 0.9, 1)))        # encolure
def epaule(s):
    b = sphere(0.12, 14, 6, 1.0, 1.1, 0.6, moitie=True)
    corps.append(T(b, (s * 0.25, 0.0, 1.4), (0, s * 28, 0)))
    corps.append(T(sphere(0.085, 12, 6, 1, 1, 0.55, moitie=True), (s * 0.29, 0.0, 1.35), (0, s * 45, 0)))
sym(epaule)
corps.append(prisme(12, [0.065, 0.055], [1.4, 1.53]))                                                  # cou

# ================= Tête, chevelure, diadème =================
tete.append(T(sphere(0.115, 18, 12, 0.82, 0.95, 1.12), (0, -0.01, 1.6)))                              # visage
tete.append(S(T(A(0.025, 0.045, 0.06, 0.01, 1, (0.45, 0.5)), (0, -0.112, 1.592), (-14, 0, 0)), 1))     # nez
tete.append(T(sphere(0.07, 12, 8), (0, 0.11, 1.64)))                                                  # chignon
tete.append(T(sphere(0.126, 20, 12, 0.92, 0.95, 0.98), (0, 0.025, 1.615)))                         # chevelure : une masse lisse
tete.append(L.tube((0, 0.12, 1.6), (0, 0.19, 1.4), (0, 0.17, 1.12), 0.045, 0.02, 12, 10))            # longue natte (lisse)
tete.append(T(tore(0.024, 0.01, 12, 5), (0, 0.17, 1.13)))
# diadème : bandeau fin, pointe frontale qui porte le saphir
tete.append(T(tore(0.118, 0.009, 28, 6), (0, -0.002, 1.668), (-12, 0, 0), echelle=(0.86, 1.0, 1)))
tete.append(T(tore(0.03, 0.008, 16, 5), (0, -0.124, 1.7), (78, 0, 0)))                                   # chaton du saphir
sym(lambda s: tete.append(L.tube((s * 0.028, -0.122, 1.69), (s * 0.05, -0.12, 1.705), (s * 0.075, -0.105, 1.69), 0.007, 0.004, 6, 5)))  # volutes

# ================= Bras et épées (pivot à chaque épaule) =================
pivots, bras_ep = {}, {}
LAME, LARG = 0.95, 0.055
def epee(s):
    nom = "EpeeG" if s < 0 else "EpeeD"
    ep = Vector((s * 0.27, 0.0, 1.36))
    piv = L.vide(nom, tuple(ep), racine)
    pivots[s] = piv
    co = Vector((s * 0.33, -0.08, 1.12)); ma = Vector((s * 0.3, -0.2, 0.96))
    def loc(p): return tuple(Vector(p) - ep)
    l = [L.tube(loc(ep), loc(co), loc(ma), 0.055, 0.042, 12, 8)]                    # bras
    l.append(T(sphere(0.048, 10, 7, 1, 1.1, 1.1), loc(ma)))                         # main
    # épée tenue en avant et vers le bas : poignée, garde, lame longue et fine en losange, pointe
    d = Vector((s * 0.12, -1.0, -0.35)).normalized()
    q = d.to_track_quat('Z', 'Y')
    def le_long(bm, a):
        L.bmesh.ops.transform(bm, matrix=L.Matrix.Translation(Vector(loc(ma)) + d * a) @ q.to_matrix().to_4x4(), verts=bm.verts)
        return bm
    l.append(le_long(prisme(8, [0.02, 0.02], [-0.1, 0.06]), 0))                    # poignée
    l.append(le_long(T(sphere(0.03, 8, 6), (0, 0, -0.11)), 0))                       # pommeau
    l.append(le_long(T(A(0.2, 0.04, 0.035, 0.012, 1), (0, 0, 0.07)), 0))             # garde
    lame = prisme(4, [LARG / 2, LARG / 2, LARG * 0.42, 0.0], [0, LAME * 0.6, LAME * 0.92, LAME], ry=0.28, rot=0)
    l.append(le_long(lame, 0.08))
    bras_ep[s] = l
sym(epee)

# ================= Cassures (dormante) =================
if DORMANTE:
    def fissure(points, r=0.02):
        return [membre(a, b, r, r * 0.7, 3) for a, b in zip(points, points[1:])]
    def eclat(pos, taille, rot): return T(L.boite(*taille), pos, rot)
    corps = L.couper_pieces(corps, fissure([(-0.12, -0.33, 0.55), (-0.08, -0.36, 0.38), (-0.14, -0.4, 0.22), (-0.1, -0.42, 0.06)])
                                   + fissure([(0.28, 0.12, 0.7), (0.33, 0.14, 0.5), (0.3, 0.16, 0.3)]))
    tete = L.couper_pieces(tete, [eclat((0.07, -0.08, 1.7), (0.06, 0.08, 0.05), (0, 20, 30))])   # éclat du diadème
    # pointe de la lame droite cassée
    s = 1; d = Vector((s * 0.12, -1.0, -0.35)).normalized()
    pointe = (Vector((s * 0.3, -0.2, 0.96)) + d * (0.08 + LAME * 0.78)) - Vector((s * 0.27, 0.0, 1.36))
    bras_ep[1] = L.couper_pieces(bras_ep[1], [membre(tuple(pointe), tuple(pointe + d * 0.5), 0.07, 0.07, 4)])

ob_corps = L.groupe("Corps", corps, racine)
ob_tete = L.groupe("Tete", tete, racine)
obs = [ob_corps, ob_tete]
for s in (-1, 1):
    o = L.groupe("Bras_Epee" + ("G" if s < 0 else "D"), bras_ep[s], pivots[s], angle=40)
    obs.append(o)
if not DORMANTE:
    for s in (-1, 1):
        nom = "G" if s < 0 else "D"
        piv = L.vide("Jambe" + nom, (s * 0.1, -0.25, 0), racine)
        obs.append(L.groupe("Pied" + nom, [T(b, (-s * 0.1, 0.25, 0)) for b in pieds[s]], piv))

L.peindre_pierre(obs, L.PIERRE, 0.0, 1.8)

# saphir taillé (facettes nettes), serti dans la pointe du diadème
saphir = L.bmesh.new()
bmesh = L.bmesh
haut = saphir.verts.new((0, 0, 0.022)); bas = saphir.verts.new((0, 0, -0.03))
couronne = [saphir.verts.new((math.cos(2 * math.pi * k / 8) * 0.022, math.sin(2 * math.pi * k / 8) * 0.022, 0)) for k in range(8)]
for k in range(8):
    saphir.faces.new((couronne[k], couronne[(k + 1) % 8], haut))
    saphir.faces.new((couronne[(k + 1) % 8], couronne[k], bas))
bmesh.ops.recalc_face_normals(saphir, faces=saphir.faces)
T(saphir, (0, -0.128, 1.7), (78, 0, 0))
ob_saphir = L.objet("Saphir", saphir, racine)
ob_saphir.data.materials.append(L.lumineux("saphir", (0.08, 0.25, 0.95), 0.0 if DORMANTE else 1.5))

if DORMANTE:
    L.mousse_peau([ob_corps, ob_tete], graine=11, seuil=0.6, pente=0.55, finesse=1, exclure=[((0, -0.12, 1.69), 0.1)])
else:
    bleu = L.lumineux("yeux", (0.45, 0.85, 1.0), 6.0)
    sym(lambda s: L.objet("Oeil" + ("G" if s < 0 else "D"), T(sphere(0.016, 8, 5, 1.4, 0.6, 0.7), (s * 0.042, -0.108, 1.615)), racine).data.materials.append(bleu))

print("TRIANGLES", L.triangles(), [(o.name, sum(p.loop_total - 2 for p in o.data.polygons)) for o in obs])
L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=0.8)
if "tete" in args: L.apercu(SORTIE.replace(".png", "_tete.png"), taille=300, yaw=25, pitch=12, cadre=((0, -0.05, 1.58), 0.22))
if FBX: L.exporter(FBX)
