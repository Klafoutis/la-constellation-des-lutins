# Boss de l'étage 1, première phase : wyvern de pierre géante (statue neuve, animée par le magicien).
# Debout sur ses pattes arrière, appuyé sur les poignets de ses ailes repliées ; tête cornue à ~7 m (lutin : 1,2 m),
# longue queue terminée par une masse de pierre (coup vertical). Étoile gravée sur le poitrail, yeux bleus.
# Deux maillages sur le même squelette : « Corps » (pierre neuve) et « Corps_Abime » (à 75 % de vie : éclats arrachés,
# fissures où brille le feu). Le jeu échange l'un pour l'autre.
# Repère Blender : z en haut, face vers -y, pieds en z = 0 (G retourne tout vers +z à l'export, comme les gobelins).
# Clips (30 i/s) : Attente, Marche, Cote, Course (boucles), Charge (prépare la charge), Pietinement (onde de choc à 1 s),
#   Grogne (fumée), Rugissement, Souffle (cône devant), SouffleCiel (flammes en l'air),
#   Queue (dos tourné vers la cible, queue levée puis abattue derrière lui), Brisure (vacille avant d'exploser).
# Usage : blender -b --factory-startup -P dragon.py -- apercu.png [abime] [profil] [tete] [poses|verifier|clip=Nom] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import lib_lutins as L
from lib_lutins import transformer as T, sphere, membre, arrondie as A
from mathutils import Vector, Matrix
import gobelin_rig as R
from gobelin_base import pieds_au_sol, verifier

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ABIME = "abime" in args
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/dragon.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
ANIME = FBX or any(a in args for a in ("poses", "verifier")) or any(a.startswith("clip=") for a in args)
V = Vector

L.reset()


def sym(f):
    for s in (-1, 1): f(s)


def serpent(points, rayons, n=14, pas=6, ecrase=1.0, bouts=True):
    """Tube lisse passant par tous les points (Catmull-Rom), rayon interpolé, repère transporté (aucune torsion)."""
    P = [V(p) for p in points]
    ext = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]
    pts, rs = [], []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = ext[i], ext[i + 1], ext[i + 2], ext[i + 3]
        for k in range(pas + (1 if i == len(P) - 2 else 0)):
            t = k / pas
            pts.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
            rs.append(rayons[i] + (rayons[i + 1] - rayons[i]) * (3 * t * t - 2 * t ** 3))
    bm = bmesh.new()
    d0 = (pts[1] - pts[0]).normalized()
    x = d0.cross(V((1, 0, 0)) if abs(d0.x) < 0.9 else V((0, 1, 0))).normalized()
    anneaux = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        x = (x - d * x.dot(d)).normalized()
        y = d.cross(x)
        anneau = []
        for k in range(n):
            a = 2 * math.pi * k / n
            o = (x * math.cos(a) + y * math.sin(a)) * rs[i]
            o.z *= ecrase
            anneau.append(bm.verts.new(p + o))
        anneaux.append(anneau)
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    for anneau, dirn, r in ((anneaux[0], -(pts[1] - pts[0]).normalized(), rs[0]), (anneaux[-1], (pts[-1] - pts[-2]).normalized(), rs[-1])):
        c = sum((v.co for v in anneau), V()) / n
        bout = bm.verts.new(c + dirn * r * (0.6 if bouts else 0.05))
        for k in range(n): bm.faces.new((anneau[k], anneau[(k + 1) % n], bout))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def corne(a, b, c, r0, n=8):
    return serpent([a, b, c], [r0, r0 * 0.6, 0.015], n, 5)


def plaque(base, haut, larg, ep):
    """Plaque dorsale : lame triangulaire biseautée, de la base (sur le dos) vers la pointe."""
    base, haut = V(base), V(haut)
    bm = bmesh.new()
    pts = [base + V((0, -larg / 2, 0)), base + V((0, larg / 2, 0)), haut + V((0, larg * 0.1, 0))]
    f, b_ = [], []
    for p in pts:
        f.append(bm.verts.new(p + V((-ep / 2, 0, 0)))); b_.append(bm.verts.new(p + V((ep / 2, 0, 0))))
    bm.faces.new(f); bm.faces.new(b_[::-1])
    for i in range(3):
        j = (i + 1) % 3
        bm.faces.new((f[i], b_[i], b_[j], f[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return L._biseau(bm, ep * 0.3, 1)


def griffe(base, direction, long, r):
    base = V(base); d = V(direction).normalized()
    return serpent([base, base + d * long * 0.55 + V((0, 0, -long * 0.1)), base + d * long + V((0, 0, -long * 0.35))],
                   [r, r * 0.6, 0.01], 8, 4)


# ================= Points clés (communs au maillage et au squelette) =================
H0 = V((0, -5.45, 5.45))                 # centre de la tête avant agrandissement (tête basse et projetée : prédateur)
KT = 1.25                                # tête agrandie autour de la nuque (lisible depuis la caméra haute)
NUQUE = H0 + V((0, 0.5, -0.2))
def grossir(p): return NUQUE + (V(p) - NUQUE) * KT
CHARNIERE = grossir(H0 + V((0, 0.1, -0.33)))
COU = [(0, -1.9, 4.5), (0, -2.75, 5.35), (0, -3.45, 5.8), (0, -4.1, 5.75), (0, -4.6, 5.5)]   # en S, tendu vers l'avant
QUEUE = [(0, 1.8, 3.3), (0, 3.4, 2.9), (0, 5.2, 2.0), (0, 7.0, 1.3), (0, 8.7, 1.0), (0, 10.0, 1.05)]
MASSE = V((0, 10.5, 1.1))
ETOILE = V((0, -2.62, 3.85))           # étoile sertie dans le thorax (os « Etoile » : le jeu y accroche l'étoile)
def patte_pts(s): return V((s * 1.3, 0.9, 3.0)), V((s * 1.75, -0.4, 1.85)), V((s * 1.6, 0.95, 0.75)), V((s * 1.6, 0.25, 0.22))
def aile_pts(s):
    # ailes à demi ouvertes (menaçantes), appuyées sur les poignets
    ep, co, po = V((s * 1.35, -1.6, 4.5)), V((s * 3.1, -0.5, 5.5)), V((s * 2.75, -2.75, 0.5))
    bouts = [V((s * 4.5, 0.7, 7.5)), V((s * 4.8, 2.3, 5.7)), V((s * 4.1, 3.5, 3.7))]
    milieux = [V((s * 3.75, -0.9, 4.5)), V((s * 3.8, 0.5, 3.4)), V((s * 3.3, 1.1, 2.3))]
    return ep, co, po, bouts, milieux
TABLE_OS = []                            # os permis des pièces (groupes « F:n »)
COTE = {-1: "D", 1: "G"}                 # le modèle regarde -y : sa droite est en x < 0

CORPS_OS = ("Bassin", "Torse", "Cou1", "Cou2", "Cou3", "Tete", "Queue1", "Queue2", "Queue3", "Queue4", "Queue5",
            "CuisseG", "CuisseD", "JambeG", "JambeD", "BrasG", "BrasD")
def jambe_os(s): c = COTE[s]; return ("Bassin", "Cuisse" + c, "Jambe" + c, "Pied" + c, "PiedBout" + c)
def aile_os(s): c = COTE[s]; return ("Bras" + c, "AvantBras" + c, "Main" + c, "Doigt1" + c, "Doigt2" + c, "Doigt3" + c)


def marbrer(obs, force=0.11, echelle=1.6):
    """Pierre et pas argile (Roman) : taches de teinte dans la case de palette (bruit 3D), plus une 2e UV « Pierre »
    en projection cubique (une face prend les deux axes de sa normale la moins marquée) pour la texture de grain de
    pierre posée par le shader Monde/Pierre statue (tuile d'environ 1,5 m)."""
    from mathutils import noise
    for o in obs:
        me = o.data
        nom_uv = me.uv_layers.active.name
        me.uv_layers.new(name="Pierre")
        me.uv_layers.active = me.uv_layers[nom_uv]
        uv = me.uv_layers[nom_uv].data
        pierre = me.uv_layers["Pierre"].data
        mw = o.matrix_world
        for p in me.polygons:
            n = p.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for li in p.loop_indices:
                co = mw @ me.vertices[me.loops[li].vertex_index].co
                b = noise.noise(co * echelle) * 0.7 + noise.noise(co * echelle * 3.1) * 0.3
                u, v = uv[li].uv
                lig = int((1 - v) * 1024 // 256)
                bas, haut = 1 - (lig * 256 + 246) / 1024, 1 - (lig * 256 + 10) / 1024
                uv[li].uv = (u, min(haut, max(bas, v + b * force * 236 / 1024)))
                a, c = [i for i in range(3) if i != ax]
                pierre[li].uv = (co[a] / 1.5, co[c] / 1.5)


def construire(abime, nom):
    """Maillage complet, peint, avec un groupe « F:os,... » par pièce (os permis pour ses poids)."""
    lots = {}
    def P(os_permis, bm): lots.setdefault(tuple(os_permis), []).append(bm); return bm
    tete_os, mach_os = ("Tete",), ("Machoire",)

    # --- corps ---
    P(CORPS_OS, T(sphere(1.0, 20, 14, 1.36, 2.3, 1.32), (0, -0.1, 3.45)))                       # tronc
    P(("Torse", "Bassin", "Cou1"), T(sphere(1.0, 20, 14, 1.55, 1.15, 1.25), (0, -1.35, 3.85), (-15, 0, 0)))   # poitrail
    P(("Bassin", "Torse", "Queue1"), T(sphere(1.0, 18, 12, 1.3, 1.2, 1.15), (0, 1.35, 3.2)))     # croupe
    for k in range(6):                                                                            # plaques ventrales
        y = -1.9 + k * 0.62
        z = 2.75 + abs(y + 0.4) * 0.18 - (0.25 if k in (2, 3) else 0)
        P(("Torse", "Bassin"), T(A(1.15 - abs(k - 2.5) * 0.12, 0.5, 0.18, 0.06, 2), (0, y, z - 0.05 * k), (-12 + k * 5, 0, 0)))
    P(("Torse", "Cou1", "Cou2", "Cou3", "Tete"), serpent(COU, [1.0, 0.82, 0.7, 0.6, 0.55], 16, 6))
    P(("Bassin", "Queue1", "Queue2", "Queue3", "Queue4", "Queue5"), serpent(QUEUE, [1.05, 0.8, 0.6, 0.42, 0.3, 0.26], 14, 6))
    P(("Queue5",), T(sphere(0.62, 14, 10, 0.95, 1.25, 0.95), MASSE))                             # masse de la queue
    for k in range(4):
        a = math.radians(45 + 90 * k)
        P(("Queue5",), T(plaque((0, 0, 0), (0, 0, 0.75), 0.9, 0.16), MASSE + V((math.cos(a), 0, math.sin(a))) * 0.45, (0, -math.degrees(a) + 90, 0)))
    P(("Queue5",), T(L.tore(0.34, 0.08, 14, 5), (0, 9.95, 1.06), (90, 0, 0)))                     # anneau sculpté
    dos = [(-3.35, 6.95, 0.42), (-3.0, 6.25, 0.52), (-2.8, 5.45, 0.6), (-2.15, 4.75, 0.72),
           (-1.2, 4.55, 0.85), (-0.2, 4.6, 0.95), (0.8, 4.45, 0.9), (1.8, 4.15, 0.8), (2.9, 3.75, 0.7),
           (4.1, 3.15, 0.6), (5.3, 2.55, 0.5), (6.5, 2.0, 0.42), (7.7, 1.65, 0.34), (8.9, 1.45, 0.28)]
    for y, z, h in dos:                                                                            # plaques dorsales
        if y < -2.0: continue                                       # le cou a ses propres épines (ci-dessous)
        P(CORPS_OS, plaque((0, y, z - 0.15), (0, y + h * 0.5, z + h), h * 1.1, 0.16 + h * 0.08))
    # --- cou : épines dorsales jusqu'au crâne, plaques sous la gorge, écailles sur les côtés ---
    cou = [V(p) for p in COU]
    rc = [1.0, 0.82, 0.7, 0.6, 0.55]
    def sur_cou(t):
        """Point et rayon le long du cou (t de 0 à 4), et direction locale."""
        i = min(3, int(t)); f = t - i
        p = cou[i].lerp(cou[i + 1], f); r = rc[i] + (rc[i + 1] - rc[i]) * f
        return p, r, (cou[i + 1] - cou[i]).normalized()
    for k in range(7):
        t = 0.3 + k * 0.55
        p, r, d = sur_cou(t)
        n = d.cross(V((1, 0, 0))).normalized()                     # normale « dos » du cou
        if n.z < 0: n = -n
        h = 0.75 - k * 0.06
        P(("Torse", "Cou1", "Cou2", "Cou3", "Tete"), plaque(p + n * (r - 0.12), p + n * (r + h) - d * h * 0.55, h * 1.0, 0.18))
        P(("Torse", "Cou1", "Cou2", "Cou3"), T(A(r * 1.5, 0.42, 0.14, 0.05, 2), p - n * (r - 0.06),
                                               (math.degrees(math.atan2(-d.z, -d.y)), 0, 0)))         # plaques de gorge
        for s in (-1, 1):                                                                         # écailles latérales
            q = p + V((s * r * 0.92, 0, r * 0.25))
            P(("Torse", "Cou1", "Cou2", "Cou3"), T(sphere(1.0, 8, 5, 0.1, 0.26, 0.2), q, (0, s * 15, 0)))
    # --- flancs : rangées d'écailles en relief, épaules et croupe ---
    for s in (-1, 1):
        for i in range(5):
            for j in range(3):
                y = -1.6 + i * 0.75 + j * 0.35; z = 3.1 + j * 0.45
                P(CORPS_OS, T(A(0.12, 0.42, 0.32, 0.05, 1), (s * (1.42 - abs(j - 1) * 0.05), y, z), (0, s * (8 - j * 6), 0)))
    # --- queue : épines latérales par paires ---
    for k in range(5):
        p0, p1 = V(QUEUE[k]), V(QUEUE[k + 1])
        p = p0.lerp(p1, 0.5); r = [1.05, 0.8, 0.6, 0.42, 0.3, 0.26][k] * 0.85
        for s in (-1, 1):
            P(("Queue%d" % (k + 1),), griffe(p + V((s * r, 0, 0.05)), (s * 1, 0.8, 0.25), 0.5 - k * 0.06, 0.1 - k * 0.01))
    # --- étoile du thorax : sertie dans une cavité, griffes de pierre qui la tiennent ---
    P(("Torse",), T(L.tore(0.62, 0.15, 18, 6), ETOILE, (90 - 15, 0, 0)))                          # anneau de sertissage
    P(("Torse",), T(sphere(1.0, 14, 6, 0.5, 0.12, 0.5), ETOILE + V((0, 0.08, 0)), (-15, 0, 0)))   # fond de la cavité
    for k in range(5):
        a = math.radians(90 + 72 * k + 36)
        o = V((math.cos(a) * 0.68, 0, math.sin(a) * 0.68))
        o = Matrix.Rotation(math.radians(-15), 3, 'X') @ o
        P(("Torse",), griffe(ETOILE + o + V((0, -0.05, 0)), -o.normalized() * 0.6 + V((0, -0.8, 0)), 0.42, 0.09))

    # --- pattes arrière (digitigrades) ---
    def patte(s):
        hanche, genou, cheville, pied = patte_pts(s)
        os_ = jambe_os(s)
        P(os_[:3], T(sphere(1.0, 16, 12, 0.75, 1.15, 1.0), (s * 1.4, 0.6, 2.75), (25, 0, 0)))    # cuisse
        P(os_[1:3], serpent([hanche, genou], [0.7, 0.48], 14, 6))
        P(os_[1:4], serpent([genou, cheville], [0.46, 0.3], 12, 6))
        P(os_[2:4], serpent([cheville, pied], [0.3, 0.28], 12, 4))
        P(os_[2:4], T(sphere(0.32, 10, 8), cheville))                                            # talon
        P(os_[3:], T(sphere(0.5, 14, 8, 0.95, 1.0, 0.5), (s * 1.6, 0.05, 0.25)))                 # pied
        for k, dx in enumerate((-0.32, 0.0, 0.32)):                                               # trois doigts
            base = V((s * 1.6 + dx * 1.1, -0.2 - (0.12 if k == 1 else 0), 0.22))
            P(os_[4:], serpent([base, base + V((dx * 0.6, -0.55, -0.05))], [0.17, 0.14], 10, 3))
            P(os_[4:], griffe(base + V((dx * 0.65, -0.6, 0.0)), (dx * 0.4, -1, 0), 0.38, 0.11))
        P(os_[3:4], griffe((s * 1.6, 0.6, 0.35), (s * 0.3, 0.6, -0.2), 0.3, 0.09))               # ergot
        P(os_[1:3], griffe(genou + V((0, -0.3, 0.1)), (s * 0.2, -1, 0.5), 0.5, 0.14))           # épine du genou
        P(os_[1:2], griffe(hanche + V((s * 0.55, 0.3, 0.45)), (s * 0.6, 0.6, 0.7), 0.45, 0.12))  # épine de hanche
        d = (pied - cheville).normalized()
        P(os_[2:4], T(L.tore(0.33, 0.07, 14, 5), cheville + (pied - cheville) * 0.4,
                      tuple(math.degrees(a) for a in d.to_track_quat('Z', 'Y').to_euler())))      # bracelet sculpté
    sym(patte)

    # --- ailes repliées ---
    def aile(s):
        ep, co, po, bouts, milieux = aile_pts(s)
        os_ = aile_os(s)
        P(("Torse", os_[0]), T(sphere(0.62, 14, 10, 1.0, 1.1, 0.9), ep))                          # épaule
        P(os_[:2], serpent([ep, co], [0.55, 0.42], 12, 5))                                        # bras
        P(os_[1:3], serpent([co, po], [0.4, 0.28], 12, 6))                                        # avant-bras
        P(os_[2:3], T(sphere(0.33, 12, 8), po))                                                  # poignet
        P(os_[2:3], griffe(po + V((0, -0.2, -0.05)), (s * 0.1, -1, 0), 0.5, 0.15))               # pouce griffu
        P(os_[2:3], griffe(po + V((s * -0.2, -0.1, -0.1)), (s * -0.5, -1, 0), 0.35, 0.1))
        for k, (b_, m) in enumerate(zip(bouts, milieux)):                                         # doigts
            P(os_[2:3] + os_[3 + k:4 + k], serpent([po, m, b_], [0.22, 0.16, 0.08], 10, 6))
            P(os_[3 + k:4 + k], griffe(b_, (0, 0.6, 0.6), 0.3, 0.08))
        def dalle(contour, ep_=0.06):                                                             # membranes épaisses
            bm = bmesh.new()
            f = [bm.verts.new(p + V((-s * ep_ / 2, 0, 0))) for p in contour]
            b_ = [bm.verts.new(p + V((s * ep_ / 2, 0, 0))) for p in contour]
            bm.faces.new(f); bm.faces.new(b_[::-1])
            for i in range(len(contour)):
                j = (i + 1) % len(contour)
                bm.faces.new((f[i], b_[i], b_[j], f[j]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            return bm
        pi = lambda a, b_, t: a + (b_ - a) * t
        P(os_[1:4], dalle([pi(co, po, 0.15), co, pi(co, bouts[0], 0.5) + V((-s * 0.15, -0.3, 0.2)), bouts[0],
                          milieux[0] + V((s * 0.02, 0.5, 0.6)), pi(po, milieux[0], 0.4)]))
        P(os_[3:5], dalle([milieux[0], bouts[0], pi(bouts[0], bouts[1], 0.5) + V((0, 0.2, -0.5)), bouts[1], milieux[1]]))
        P(os_[4:6], dalle([milieux[1], bouts[1], pi(bouts[1], bouts[2], 0.5) + V((0, 0.0, -0.45)), bouts[2], milieux[2]]))
        P(os_[5:6], dalle([milieux[2], bouts[2], V((s * 2.6, 2.7, 2.9)), V((s * 2.1, 1.6, 3.6)), V((s * 2.45, 0.3, 3.4))]))
        # Roman (14/12) : trous dans les ailes. Éventail du poignet (entre la base des doigts) et coin de l'avant-bras,
        # que les panneaux ci-dessus laissaient vides ; ils les recouvrent un peu pour ne pas s'ouvrir en bougeant.
        P(os_[1:3], dalle([pi(co, po, 0.1), po, pi(po, milieux[0], 0.45)]))
        P(os_[2:5], dalle([po, pi(po, milieux[0], 0.35), milieux[0] + (milieux[0] - po).normalized() * 0.15,
                           milieux[1] + (milieux[1] - po).normalized() * 0.15]))
        P(os_[2:3] + os_[4:6], dalle([po, milieux[1] + (milieux[1] - po).normalized() * 0.1,
                                      milieux[2] + (milieux[2] - po).normalized() * 0.1]))
        P(os_[2:3] + os_[5:6], dalle([po, milieux[2], V((s * 2.45, 0.3, 3.4))]))
        # détails : ergot au coude, épines au poignet, bracelet sculpté (statue)
        P(os_[1:2], griffe(co + V((0, 0.1, 0.2)), (s * 0.3, 0.7, 0.8), 0.75, 0.16))
        P(os_[1:2], griffe(co + V((s * 0.1, 0.35, 0.05)), (s * 0.5, 1, 0.2), 0.45, 0.1))
        for k in range(3):
            P(os_[1:3], griffe(co + (po - co) * (0.3 + k * 0.18) + V((s * 0.3, 0.25, 0)), (s * 0.8, 0.8, 0.3), 0.32 - k * 0.05, 0.08))
        d = (po - co).normalized()
        P(os_[2:3], T(L.tore(0.34, 0.07, 14, 5), co + (po - co) * 0.86, tuple(math.degrees(a) for a in d.to_track_quat('Z', 'Y').to_euler())))
    sym(aile)

    # --- tête (construite à la taille d'origine puis agrandie autour de la nuque) ---
    H = H0
    tete, mach = [], []
    tete.append(T(sphere(1.0, 18, 12, 0.62, 0.85, 0.55), H))                                    # crâne
    tete.append(T(sphere(1.0, 16, 10, 0.44, 0.95, 0.34), H + V((0, -0.95, -0.08)), (-4, 0, 0)))  # museau
    tete.append(T(A(0.62, 1.2, 0.2, 0.08, 2, (0.7, 0.85)), H + V((0, -0.95, 0.22)), (-8, 0, 0)))  # chanfrein
    # arcades lourdes, inclinées vers le centre (regard mauvais), qui avancent au-dessus des yeux
    sym(lambda s: tete.append(T(A(0.3, 0.62, 0.2, 0.07, 2, (0.6, 0.8)), H + V((s * 0.33, -0.3, 0.36)), (-14, s * 18, s * -14))))
    sym(lambda s: tete.append(griffe(H + V((s * 0.42, -0.05, 0.42)), (s * 0.5, 1, 0.5), 0.35, 0.08)))   # pointe d'arcade
    tete.append(griffe(H + V((0, -1.45, 0.3)), (0, 0.5, 1), 0.3, 0.09))                          # corne de nez
    tete.append(griffe(H + V((0, -1.15, 0.33)), (0, 0.7, 1), 0.2, 0.06))
    for k in range(4):                                                                            # crête du crâne
        tete.append(plaque(H + V((0, -0.35 + k * 0.32, 0.5 - k * 0.03)), H + V((0, -0.2 + k * 0.32, 0.78 - k * 0.04)), 0.26, 0.08))
    for k in range(4):                                                                            # collerette de piques
        sym(lambda s: tete.append(griffe(H + V((s * 0.58, 0.25 + k * 0.15, -0.3 + k * 0.12)), (s * 0.7, 1, -0.1 + k * 0.15), 0.42 - k * 0.04, 0.07)))
    sym(lambda s: tete.append(T(sphere(1.0, 10, 6, 0.08, 0.12, 0.06), H + V((s * 0.17, -1.78, 0.12)))))  # naseaux
    sym(lambda s: tete.append(T(sphere(1.0, 12, 8, 0.28, 0.5, 0.32), H + V((s * 0.48, 0.15, -0.18)))))  # joues
    sym(lambda s: tete.append(corne(H + V((s * 0.32, 0.35, 0.3)), H + V((s * 0.6, 1.3, 0.75)), H + V((s * 0.5, 2.3, 1.05)), 0.24)))
    sym(lambda s: tete.append(corne(H + V((s * 0.5, 0.45, -0.05)), H + V((s * 0.85, 1.0, -0.1)), H + V((s * 0.95, 1.4, -0.35)), 0.12)))
    sym(lambda s: tete.append(corne(H + V((s * 0.55, -0.1, -0.3)), H + V((s * 0.78, 0.2, -0.42)), H + V((s * 0.85, 0.45, -0.62)), 0.08)))
    mach += [T(sphere(1.0, 14, 8, 0.4, 0.9, 0.16), (0, -0.8, -0.05)), T(sphere(1.0, 10, 6, 0.3, 0.3, 0.14), (0, -1.55, 0.05))]
    for k in range(3):                                                                            # piques du menton
        sym(lambda s: mach.append(griffe((s * 0.32, -0.4 - k * 0.35, -0.1), (s * 0.4, 0.8, -0.6), 0.28, 0.06)))
    for k in range(5):                                                                            # crocs
        for s in (-1, 1):
            y = -0.45 - k * 0.27
            mach.append(membre((s * (0.3 - k * 0.035), y, 0.06), (s * (0.29 - k * 0.035), y - 0.02, 0.24 - (0.04 if k % 2 else 0)), 0.05, 0.008, 5))
            tete.append(membre(H + V((s * (0.33 - k * 0.04), y - 0.15, -0.2)), H + V((s * (0.32 - k * 0.04), y - 0.17, -0.42 + (0.06 if k % 2 else 0))), 0.055, 0.008, 5))
    for b in mach:
        T(b, (0, 0, 0), (-14, 0, 0)); T(b, H + V((0, 0.1, -0.33)))
    tete.append(T(sphere(1.0, 10, 6, 0.3, 0.6, 0.12), H + V((0, -0.55, -0.32))))               # gorge
    for b in tete + mach:
        bmesh.ops.transform(b, matrix=Matrix.Translation(NUQUE) @ Matrix.Scale(KT, 4) @ Matrix.Translation(-NUQUE), verts=b.verts)
    for b in tete: P(tete_os, b)
    for b in mach: P(mach_os, b)

    # --- version abîmée : éclats arrachés, fissures de feu ---
    feu = []
    if abime:
        def eclat(pos, taille, rot): return T(L.boite(*taille), pos, rot)
        coupes = [eclat((0.9, -2.2, 4.6), (0.7, 0.7, 0.6), (20, 30, 10)),           # épaule entamée
                  eclat((0, 7.35, 1.85), (0.5, 0.6, 0.5), (30, 0, 15)),            # plaque de queue
                  eclat((-1.9, 0.0, 1.9), (0.5, 0.5, 0.5), (0, 40, 20)),           # genou
                  eclat(grossir(H + V((0.5, 2.25, 1.0))), (0.5, 0.6, 0.5), (0, 30, 0))]   # bout de corne
        for k in list(lots): lots[k] = L.couper_pieces(lots[k], [c.copy() for c in coupes])
        for c in coupes: c.free()
        def fissure(pts, r=0.1):
            return serpent(pts, [r * 1.2] + [r] * (len(pts) - 2) + [r * 0.5], 6, 3)
        def le_cou(t, cote, dz=0.0):
            p, r, _ = sur_cou(t)
            return p + V((cote * r * 0.95, 0, r * 0.2 + dz))
        def doigt(s, k, ts, dx=0.06):
            _, _, _, bouts, milieux = aile_pts(s)
            return [milieux[k].lerp(bouts[k], t) + V((s * dx, 0, 0)) for t in ts]
        feu = [(("Torse",), fissure([(0.78, -2.42, 4.35), (1.0, -2.3, 4.75), (0.85, -2.15, 5.1), (1.1, -1.95, 5.4)])),
               (("Torse",), fissure([(-0.7, -2.45, 3.4), (-0.95, -2.25, 3.05), (-0.8, -2.0, 2.75)], 0.08)),
               (("Torse", "Bassin"), fissure([(-1.35, -1.4, 4.0), (-1.55, -0.9, 3.6), (-1.45, -0.4, 3.2), (-1.6, 0.1, 2.9)])),
               (("Bassin",), fissure([(1.42, 0.7, 3.6), (1.55, 1.2, 3.2), (1.45, 1.6, 2.7)])),
               (("Queue1", "Queue2"), fissure([(0.38, 3.0, 3.35), (0.5, 3.6, 3.0), (0.35, 4.2, 2.65)], 0.06)),
               (("JambeD",), fissure([(-2.0, -0.6, 1.95), (-1.9, -0.3, 1.5), (-1.95, 0.0, 1.1)], 0.06)),
               (("Cou1", "Cou2"), fissure([le_cou(1.0, 1, 0.1), le_cou(1.4, 1, -0.15), le_cou(1.8, 1, 0.05)], 0.06)),
               (("Torse", "Bassin"), fissure([(0.55, -1.4, 4.75), (0.85, -0.7, 4.85), (0.6, 0.0, 4.88), (0.95, 0.7, 4.7)], 0.11)),
               (("Bassin",), fissure([(-0.5, 0.4, 4.85), (-0.85, 1.0, 4.6), (-0.6, 1.6, 4.35), (-0.95, 2.1, 4.0)], 0.1)),
               (("Bassin",), fissure([(0.45, 1.6, 4.4), (0.8, 2.0, 4.15), (1.1, 2.3, 3.7)], 0.09)),
               (("Queue3",), fissure([(-0.3, 5.2, 2.55), (-0.45, 5.8, 2.25), (-0.25, 6.4, 1.95)], 0.07)),
               (("Doigt1G",), fissure(doigt(1, 0, (0.1, 0.4, 0.7)), 0.07)),
               (("Doigt2D",), fissure(doigt(-1, 1, (0.15, 0.45, 0.75)), 0.07)),
               (("Cou2", "Cou3"), fissure([le_cou(2.2, -1, 0.1), le_cou(2.7, -1, -0.1), le_cou(3.2, -1, 0.1)], 0.07)),
               (tete_os, fissure([grossir(H0 + V(p)) for p in ((0.42, -0.05, 0.33), (0.3, -0.35, 0.45), (0.1, -0.55, 0.43))], 0.05))]

    # --- objets, peinture, fusion ---
    pierre = []
    for i, (os_permis, bms) in enumerate(lots.items()):
        if not bms: continue
        o = L.groupe("p%d" % i, bms, angle=40)
        o["os"] = ",".join(os_permis)
        pierre.append(o)
    L.peindre_pierre(pierre, L.PIERRE, 0.0, 7.5, force_ao=0.8)
    marbrer(pierre)
    autres = []
    bleu = L.lumineux("yeux", (0.45, 0.85, 1.0), 6.0)
    for s in (-1, 1):
        o = L.objet("oeil", T(sphere(1.0, 10, 6, 0.1 * KT, 0.16 * KT, 0.06 * KT), grossir(H + V((s * 0.4, -0.42, 0.2))), (0, 0, s * -20)))
        o.data.materials.append(bleu); o["os"] = "Tete"; autres.append(o)
    # L'étoile elle-même n'est pas dans le maillage : le jeu accroche l'étoile du magicien à l'os « Etoile ».
    # Veines dorées qui rayonnent de la cavité dans la pierre (la magie de l'étoile anime la statue).
    dore = L.lumineux("veines", (1.0, 0.78, 0.35), 5.0)
    rot = Matrix.Rotation(math.radians(-15), 3, 'X')
    for k, (a, l) in enumerate(((20, 0.6), (75, 0.75), (140, 0.55), (200, 0.65), (255, 0.8), (320, 0.6))):
        a = math.radians(a)
        d = V((math.cos(a), 0, math.sin(a)))
        pts = []
        for i in range(4):
            r = 0.78 + l * i / 3
            q = d * r + V((-d.z, 0, d.x)) * (0.12 * (1 if i % 2 else -1) * (i > 0))
            p = ETOILE + rot @ q
            u = min(0.97, (p.x / 1.55) ** 2 + ((p.z - 3.85) / 1.25) ** 2)
            p.y = -1.35 - 1.15 * math.sqrt(1 - u) - 0.03                # posée sur la courbe du poitrail
            pts.append(p)
        o = L.objet("veine", serpent(pts, [0.06, 0.05, 0.04, 0.02], 5, 3)); o.data.materials.append(dore)
        o["os"] = "Torse"; autres.append(o)
    if feu:
        braise = L.lumineux("feu", (1.0, 0.45, 0.1), 8.0)
        for os_permis, bm in feu:
            o = L.objet("fissure", bm); o.data.materials.append(braise); o["os"] = ",".join(os_permis); autres.append(o)
    tous = pierre + autres
    for o in tous:                                   # triangles : Unity rejette les polygones non plans (membranes)
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
        bm.to_mesh(o.data); bm.free()
    for o in tous:
        TABLE_OS.append(o["os"].split(","))
        o.vertex_groups.new(name="F:%d" % (len(TABLE_OS) - 1)).add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o in tous: o.select_set(True)
    bpy.context.view_layer.objects.active = pierre[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = nom; ob.data.name = nom
    return ob


def forces_de(ob):
    """Os permis par sommet (groupes « F: »), puis retrait de ces groupes."""
    forces = {}
    fgs = [g for g in ob.vertex_groups if g.name.startswith("F:")]
    noms = {g.index: TABLE_OS[int(g.name[2:])] for g in fgs}
    for v in ob.data.vertices:
        for gr in v.groups:
            if gr.group in noms: forces[v.index] = noms[gr.group]
    for g in fgs: ob.vertex_groups.remove(g)
    return forces


def squelette_dragon():
    v = V
    os_ = [("Racine", (0, 0, 0), (0, 0, 1.0), None),
           ("Bassin", (0, 1.2, 3.3), (0, -0.4, 3.5), "Racine"),
           ("Torse", (0, -0.4, 3.5), COU[0], "Bassin"),
           ("Cou1", COU[0], COU[1], "Torse"),
           ("Cou2", COU[1], COU[2], "Cou1"),
           ("Cou3", COU[2], tuple(NUQUE), "Cou2"),
           ("Tete", tuple(NUQUE), tuple(grossir(H0 + v((0, -1.9, 0.1)))), "Cou3"),
           ("Machoire", tuple(CHARNIERE), tuple(grossir(H0 + v((0, -1.7, -0.45)))), "Tete"),
           ("Queue1", QUEUE[0], QUEUE[1], "Bassin"),
           ("Queue2", QUEUE[1], QUEUE[2], "Queue1"),
           ("Queue3", QUEUE[2], QUEUE[3], "Queue2"),
           ("Queue4", QUEUE[3], QUEUE[4], "Queue3"),
           ("Queue5", QUEUE[4], tuple(MASSE + v((0, 0.6, 0))), "Queue4"),
           ("Etoile", tuple(ETOILE), tuple(ETOILE + v((0, -0.5, 0.13))), "Torse")]   # point d'accroche de l'étoile
    for s in (-1, 1):
        c = COTE[s]
        hanche, genou, cheville, pied = patte_pts(s)
        ep, co, po, bouts, milieux = aile_pts(s)
        os_ += [("Cuisse" + c, tuple(hanche), tuple(genou), "Bassin"),
                ("Jambe" + c, tuple(genou), tuple(cheville), "Cuisse" + c),
                ("Pied" + c, tuple(cheville), tuple(pied), "Jambe" + c),
                ("PiedBout" + c, tuple(pied), tuple(pied + v((0, -1.2, -0.1))), "Pied" + c),
                ("Bras" + c, tuple(ep), tuple(co), "Torse"),
                ("AvantBras" + c, tuple(co), tuple(po), "Bras" + c),
                ("Main" + c, tuple(po), tuple(po + v((0, -0.6, 0))), "AvantBras" + c)]
        for k in range(3):
            os_.append(("Doigt%d" % (k + 1) + c, tuple(po), tuple(bouts[k]), "Main" + c))
    return os_


# ================= Aperçu statique (sans squelette) =================
if not ANIME:
    ob = construire(ABIME, "Corps")
    print("TRIANGLES", L.triangles())
    L.apercu(SORTIE, taille=420, vues=2, yaw=35, marge=0.62, cadre=((0, 2.5, 4.0), 7.2))
    if "profil" in args:
        L.apercu(SORTIE.replace(".png", "_profil.png"), taille=420, yaw=90, pitch=6, cadre=((0, 2.8, 3.8), 7.6))
        L.apercu(SORTIE.replace(".png", "_face.png"), taille=420, yaw=25, pitch=12, cadre=((0, -1.0, 3.9), 5.0))
    if "poitrail" in args:
        L.apercu(SORTIE.replace(".png", "_poitrail.png"), taille=360, yaw=25, pitch=10, cadre=(ETOILE, 1.8))
        L.apercu(SORTIE.replace(".png", "_jeu.png"), taille=520, yaw=20, pitch=40, cadre=((0, -0.5, 3.5), 7.5))
    if "tete" in args:
        L.apercu(SORTIE.replace(".png", "_tete.png"), taille=360, yaw=25, pitch=12, cadre=(grossir(H0), 1.9))
    sys.exit(0)

# ================= Squelette, poids =================
os_def = squelette_dragon()
arm = R.squelette("Dragon", os_def)
neuf = construire(False, "Corps")
R.habiller(neuf, arm, os_def, None, 0.3, forces_de(neuf))
maillages = [neuf]
if FBX or ABIME:
    abime = construire(True, "Corps_Abime")
    R.habiller(abime, arm, os_def, None, 0.3, forces_de(abime))
    maillages.append(abime)
    if not FBX: neuf.hide_render = True
R.RETARDS.clear()
R.RETARDS.update({"Tete": 1, "Machoire": 2, "Cou3": 1, "Queue2": 1, "Queue3": 2, "Queue4": 3, "Queue5": 4,
                  "Doigt1G": 2, "Doigt1D": 2, "Doigt2G": 2, "Doigt2D": 2, "Doigt3G": 3, "Doigt3D": 3})

# ================= Clips (30 i/s) =================
# Axes du modèle (face -y) : +X = basculer vers l'avant (cou, tête : vers le bas ; queue : bout vers le haut ;
# pattes : vers l'arrière) ; +Z = tourner vers sa gauche (x > 0) ; ailes écartées : G = -Y, D = +Y.
F = R.fusion
def queue(x, z, k=(1, 1, 1.2, 1.3, 1.4)):
    return {"Queue%d" % (i + 1): (x * k[i], 0, z * k[i]) for i in range(5)}
def deux(nom, r, miroir=True):
    """Même rotation des deux côtés (Y et Z en miroir)."""
    x, y, z = r
    return {nom + "G": (x, y, z), nom + "D": (x, -y if miroir else y, -z if miroir else z)}
def ailes(bras, avant, doigts=(0, 0, 0)):
    return F(deux("Bras", bras), deux("AvantBras", avant), deux("Doigt1", doigts), deux("Doigt2", doigts), deux("Doigt3", doigts))

def pas_(g, d, haut):
    """g / d : 'avant', 'arriere', 'leve' ; l'aile opposée accompagne la patte."""
    P_ = {"avant": ((-22, 0, 0), (12, 0, 0), (8, 0, 0)), "arriere": ((18, 0, 0), (-4, 0, 0), (-18, 0, 0)),
          "leve": ((-8, 0, 0), (35, 0, 0), (-25, 0, 0))}
    out = {}
    for c_, p in (("G", g), ("D", d)):
        cu, ja, pi = P_[p]
        out["Cuisse" + c_], out["Jambe" + c_], out["Pied" + c_] = cu, ja, pi
    sens = 1 if g == "avant" else -1 if d == "avant" else 0
    out["AvantBrasG"] = (-10 * -sens, 0, 0); out["AvantBrasD"] = (-10 * sens, 0, 0)
    out["BrasG"] = (-6 * -sens, 0, 0); out["BrasD"] = (-6 * sens, 0, 0)
    out["Bassin"] = (0, 0, 4 * sens); out["Torse"] = (0, 0, -3 * sens); out["Cou1"] = (0, 0, -3 * sens)
    return F(out, queue(0, -5 * sens)), {"Racine": (0, 0, haut)}

# Attente de prédateur (Roman : il ne doit pas avoir l'air d'attendre les coups) : ramassé sur ses pattes, tête basse
# qui ondule de droite à gauche en fixant sa proie, babines retroussées, queue qui fouette, ailes qui frémissent.
ramasse = F(deux("Cuisse", (-8, 0, 0)), deux("Jambe", (12, 0, 0)), deux("Pied", (-4, 0, 0)))
c = R.Clip(arm, "Attente", 72)
c.pose(0, F(ramasse, queue(-3, 10), {"Cou1": (4, 0, 6), "Cou2": (-3, 0, 4), "Cou3": (-4, 0, 3), "Tete": (-2, 0, -10), "Machoire": (6, 0, 0)},
            ailes((-4, -6, 0), (-6, 0, 0))), {"Racine": (0, 0, -0.18)})
c.pose(18, F(ramasse, queue(2, -4), {"Torse": (-3, 0, 0), "Cou1": (6, 0, 0), "Cou2": (-2, 0, 0), "Tete": (-5, 0, 0), "Machoire": (14, 0, 0)},
             ailes((-8, -12, 0), (-10, 0, 0))), {"Racine": (0, 0, -0.1)})
c.pose(36, F(ramasse, queue(-3, -12), {"Cou1": (4, 0, -6), "Cou2": (-3, 0, -4), "Cou3": (-4, 0, -3), "Tete": (-2, 0, 10), "Machoire": (6, 0, 0)},
             ailes((-4, -6, 0), (-6, 0, 0))), {"Racine": (0, 0, -0.18)})
c.pose(54, F(ramasse, queue(2, 4), {"Torse": (-3, 0, 0), "Cou1": (6, 0, 0), "Cou2": (-2, 0, 0), "Tete": (-5, 0, 0), "Machoire": (14, 0, 0)},
             ailes((-8, -12, 0), (-10, 0, 0))), {"Racine": (0, 0, -0.1)})
c.pose(72, F(ramasse, queue(-3, 10), {"Cou1": (4, 0, 6), "Cou2": (-3, 0, 4), "Cou3": (-4, 0, 3), "Tete": (-2, 0, -10), "Machoire": (6, 0, 0)},
             ailes((-4, -6, 0), (-6, 0, 0))), {"Racine": (0, 0, -0.18)})

# Pas chassés (il tourne autour du lutin sans le quitter des yeux) : pattes levées à tour de rôle, corps qui roule.
c = R.Clip(arm, "Cote", 40)
for f, (cg, cd, roule, h) in ((0, ("pose", "pose", 0, -0.18)), (10, ("leve", "pose", 5, 0.05)), (20, ("pose", "pose", 0, -0.18)),
                              (30, ("pose", "leve", -5, 0.05)), (40, ("pose", "pose", 0, -0.18))):
    jambes = {}
    for c_, e in (("G", cg), ("D", cd)):
        cu, ja, pi = ((-14, 0, 0), (30, 0, 0), (-18, 0, 0)) if e == "leve" else ((-8, 0, 0), (12, 0, 0), (-4, 0, 0))
        jambes["Cuisse" + c_], jambes["Jambe" + c_], jambes["Pied" + c_] = cu, ja, pi
    c.pose(f, F(jambes, {"Bassin": (0, roule, 0), "Torse": (0, -roule, 0), "Cou1": (4, 0, 0), "Tete": (-4, 0, 0), "Machoire": (8, 0, 0)},
                queue(-2, roule * 2), ailes((-5, -8, 0), (-8, 0, 0))), {"Racine": (0, 0, h)})

# Course de la charge : grandes foulées, tête basse cornes en avant, ailes plaquées.
c = R.Clip(arm, "Course", 24)
for f, (g, d, h) in ((0, ("avant", "arriere", -0.1)), (6, ("arriere", "leve", 0.35)), (12, ("arriere", "avant", -0.1)),
                     (18, ("leve", "arriere", 0.35)), (24, ("avant", "arriere", -0.1))):
    rot, loc = pas_(g, d, h)
    rot = {k: (v[0] * 1.5, v[1], v[2] * 1.3) for k, v in rot.items()}
    c.pose(f, F(rot, {"Racine": (8, 0, 0), "Cou1": (14, 0, 0), "Cou2": (2, 0, 0), "Tete": (-10, 0, 0), "Machoire": (10, 0, 0)},
                ailes((6, 14, 0), (14, 0, 0)), queue(-6, 0)), loc)

# Préparation de la charge : se cabre un peu, gratte le sol, baisse la tête cornes en avant (0,9 s puis Course).
baisse = F({"Racine": (10, 0, 0), "Torse": (6, 0, 0), "Cou1": (18, 0, 0), "Cou2": (4, 0, 0), "Tete": (-6, 0, 0), "Machoire": (16, 0, 0)},
           deux("Cuisse", (-14, 0, 0)), deux("Jambe", (22, 0, 0)), ailes((4, 10, 0), (10, 0, 0)), queue(-8, 0))
c = R.Clip(arm, "Charge", 27)
c.pose(0, {})
c.pose(8, F({"Racine": (-8, 0, 0), "Cou1": (-10, 0, 0), "Tete": (-12, 0, 0), "Machoire": (34, 0, 0)}, ailes((-14, -24, 0), (-24, 0, 0))),
       {"Racine": (0, 0.3, 0.2)})
c.pose(15, F(baisse, {"CuisseD": (-30, 0, 0), "JambeD": (40, 0, 0), "PiedD": (-20, 0, 0)}), {"Racine": (0, 0, -0.25)})
c.pose(21, F(baisse, {"CuisseD": (20, 0, 0), "JambeD": (-2, 0, 0), "PiedD": (-16, 0, 0)}), {"Racine": (0, 0, -0.3)})
c.pose(27, baisse, {"Racine": (0, 0, -0.3)})

# Piétinement : se dresse ailes grandes ouvertes, puis retombe de tout son poids (impact à 1 s : onde de choc).
dresse = F({"Racine": (-24, 0, 0), "Torse": (-8, 0, 0), "Cou1": (-12, 0, 0), "Tete": (-8, 0, 0), "Machoire": (30, 0, 0)},
           ailes((-30, -45, 0), (-50, 0, 0), (-12, 0, 0)), deux("Cuisse", (14, 0, 0)), deux("Jambe", (-10, 0, 0)), queue(-10, 0))
ecrase = F({"Racine": (12, 0, 0), "Torse": (8, 0, 0), "Cou1": (16, 0, 0), "Tete": (6, 0, 0), "Machoire": (20, 0, 0)},
           ailes((10, 18, 0), (30, 0, 0)), deux("Cuisse", (-16, 0, 0)), deux("Jambe", (24, 0, 0)), queue(6, 0))
c = R.Clip(arm, "Pietinement", 60)
c.pose(0, {})
c.pose(18, dresse, {"Racine": (0, 0.8, 0.7)})
c.pose(25, F(dresse, {"Tete": (-14, 0, 0), "Machoire": (40, 0, 0)}), {"Racine": (0, 0.9, 0.8)})
c.pose(30, ecrase, {"Racine": (0, -0.5, -0.35)}, interp='LINEAR')
c.pose(38, F(ecrase, {"Tete": (12, 0, 0)}), {"Racine": (0, -0.5, -0.3)})
c.pose(60, {})

# Grognement : il souffle de la fumée par les naseaux (le jeu ajoute la fumée vers 0,35 s).
c = R.Clip(arm, "Grogne", 33)
c.pose(0, F(ramasse, {"Tete": (-2, 0, 0)}), {"Racine": (0, 0, -0.18)})
c.pose(8, F(ramasse, {"Torse": (-5, 0, 0), "Cou1": (-6, 0, 0), "Tete": (-14, 0, 0), "Machoire": (6, 0, 0)}), {"Racine": (0, 0, -0.08)})
c.pose(13, F(ramasse, {"Torse": (3, 0, 0), "Cou1": (8, 0, 0), "Tete": (10, 0, 0), "Machoire": (22, 0, 0)}), {"Racine": (0, 0, -0.22)})
c.pose(22, F(ramasse, {"Cou1": (5, 0, 4), "Tete": (4, 0, 8), "Machoire": (12, 0, 0)}), {"Racine": (0, 0, -0.2)})
c.pose(33, F(ramasse, {"Tete": (-2, 0, 0)}), {"Racine": (0, 0, -0.18)})

c = R.Clip(arm, "Marche", 48)                      # pas lourds, ailes en appui alternées
for f, (g, d, h) in ((0, ("avant", "arriere", 0.0)), (12, ("arriere", "leve", 0.22)),
                     (24, ("arriere", "avant", 0.0)), (36, ("leve", "arriere", 0.22)), (48, ("avant", "arriere", 0.0))):
    rot, loc = pas_(g, d, h)
    c.pose(f, rot, loc)

cabre = F({"Racine": (-14, 0, 0), "Torse": (-10, 0, 0), "Cou1": (-15, 0, 0), "Cou2": (-8, 0, 0), "Tete": (-12, 0, 0)},
          ailes((-25, -35, 0), (-40, 0, 0), (-10, 0, 0)), deux("Cuisse", (10, 0, 0)), deux("Jambe", (-8, 0, 0)))
c = R.Clip(arm, "Rugissement", 66)                 # se cabre, ouvre les ailes, rugit
c.pose(0, {})
c.pose(16, cabre, {"Racine": (0, 0.4, 0.3)})
c.pose(24, F(cabre, {"Tete": (14, 0, 0), "Cou3": (10, 0, 0), "Machoire": (38, 0, 0)}), {"Racine": (0, 0.3, 0.3)})
c.pose(34, F(cabre, {"Tete": (18, 0, 6), "Cou3": (10, 0, 0), "Machoire": (42, 0, 0)}), {"Racine": (0, 0.3, 0.3)})
c.pose(44, F(cabre, {"Tete": (14, 0, -6), "Cou3": (10, 0, 0), "Machoire": (40, 0, 0)}), {"Racine": (0, 0.3, 0.3)})
c.pose(54, F(cabre, {"Tete": (6, 0, 0), "Machoire": (8, 0, 0)}), {"Racine": (0, 0.35, 0.3)})
c.pose(66, {})

inspire = F({"Racine": (-6, 0, 0), "Torse": (-6, 0, 0), "Cou1": (-15, 0, 0), "Cou2": (-10, 0, 0), "Cou3": (-5, 0, 0),
             "Tete": (-20, 0, 0), "Machoire": (12, 0, 0)}, queue(6, 0), ailes((-4, -8, 0), (-6, 0, 0)))
crache = F({"Racine": (6, 0, 0), "Torse": (4, 0, 0), "Cou1": (14, 0, 0), "Cou2": (10, 0, 0), "Cou3": (2, 0, 0),
            "Tete": (2, 0, 0), "Machoire": (40, 0, 0)}, queue(-3, 0), deux("Cuisse", (-6, 0, 0)), deux("Jambe", (6, 0, 0)))
c = R.Clip(arm, "Souffle", 78)                     # inspire (0,8 s), crache droit devant (0,87 -> 2 s), se redresse
c.pose(0, {})
c.pose(20, inspire, {"Racine": (0, 0.35, 0.15)})
c.pose(26, crache, {"Racine": (0, -0.35, -0.05)})
c.pose(36, F(crache, {"Tete": (0, 0, 3)}), {"Racine": (0, -0.35, -0.05)})
c.pose(48, F(crache, {"Tete": (0, 0, -3)}), {"Racine": (0, -0.35, -0.05)})
c.pose(60, crache, {"Racine": (0, -0.35, -0.05)})
c.pose(78, {})

accroupi = F({"Torse": (8, 0, 0), "Cou1": (20, 0, 0), "Cou2": (10, 0, 0), "Tete": (15, 0, 0)},
             deux("Cuisse", (-12, 0, 0)), deux("Jambe", (18, 0, 0)), deux("Pied", (-6, 0, 0)), queue(-4, 0))
ciel = F({"Racine": (-8, 0, 0), "Torse": (-6, 0, 0), "Cou1": (-12, 0, 0), "Cou2": (-10, 0, 0), "Cou3": (-6, 0, 0),
          "Tete": (-45, 0, 0), "Machoire": (45, 0, 0)}, ailes((-20, -25, 0), (-30, 0, 0), (-8, 0, 0)),
         deux("Cuisse", (8, 0, 0)), deux("Jambe", (-6, 0, 0)), queue(4, 0))
c = R.Clip(arm, "SouffleCiel", 66)                 # s'accroupit, jette la tête vers le ciel et crache (0,87 -> 1,4 s)
c.pose(0, {})
c.pose(18, accroupi, {"Racine": (0, 0, -0.45)})
c.pose(26, ciel, {"Racine": (0, 0.5, 0.35)})
c.pose(42, F(ciel, {"Tete": (6, 0, 0)}), {"Racine": (0, 0.5, 0.3)})
c.pose(66, {})

leve = F({"Racine": (10, 0, 0), "Cou1": (8, 0, 0), "Cou3": (-10, 0, 0), "Tete": (-10, 0, 0)},
         {"Queue1": (22, 0, 0), "Queue2": (18, 0, 0), "Queue3": (14, 0, 0), "Queue4": (10, 0, 0), "Queue5": (8, 0, 0)},
         deux("Cuisse", (-10, 0, 0)), deux("Jambe", (10, 0, 0)), ailes((0, 0, 0), (-12, 0, 0)))
abat = F({"Racine": (6, 0, 0), "Cou1": (6, 0, 0)},
         {"Queue1": (-4, 0, 0), "Queue2": (-6, 0, 0), "Queue3": (-5, 0, 0), "Queue4": (-3, 0, 0), "Queue5": (-8, 0, 0)},
         deux("Cuisse", (-4, 0, 0)), ailes((0, 0, 0), (-6, 0, 0)))
c = R.Clip(arm, "Queue", 56)                       # lève la queue (0,8 s), tremble, l'abat (impact à 1 s), la relève
c.pose(0, {})
c.pose(20, leve, {"Racine": (0, -0.4, 0.1)})
c.pose(26, F(leve, {"Queue5": (4, 0, 3)}), {"Racine": (0, -0.4, 0.1)})
c.pose(30, abat, {"Racine": (0, -0.2, 0)}, interp='LINEAR')
c.pose(40, F(abat, {"Queue5": (-3, 0, 0)}), {"Racine": (0, -0.2, 0)})
c.pose(56, {})

c = R.Clip(arm, "Brisure", 48)                     # vacille, rugit de douleur, se fige (le jeu le fait exploser)
c.pose(0, {})
c.pose(8, F({"Racine": (-8, 0, 0), "Torse": (-10, 0, 0), "Cou1": (-15, 0, 0), "Tete": (-25, 0, 0), "Machoire": (32, 0, 0)},
            ailes((-10, -20, 0), (-20, 0, 0))), {"Racine": (0, 0.3, 0.1)})
c.pose(20, F({"Racine": (0, 7, 0), "Torse": (-4, 0, 0), "Tete": (10, 0, 15), "Machoire": (20, 0, 0)}, queue(0, 12)))
c.pose(32, F({"Racine": (0, -7, 0), "Torse": (8, 0, 0), "Tete": (15, 0, -12), "Machoire": (25, 0, 0)}, queue(0, -12)))
c.pose(48, F({"Racine": (5, 0, 0), "Cou1": (18, 0, 0), "Tete": (22, 0, 0), "Machoire": (22, 0, 0)},
             deux("Cuisse", (-8, 0, 0)), deux("Jambe", (12, 0, 0))), {"Racine": (0, 0, -0.25)})

# Salle du trésor (Roman, 14/12) : il dort couché au centre, sur le lit d'or, et se réveille quand les lutins entrent.
# Couché : pattes repliées sous lui, cou enroulé sur le côté, tête posée au sol, queue ramenée autour, ailes plaquées ;
# respiration lente (le jeu ajoute la fumée des naseaux). La racine est calée pour que le ventre touche le sol.
couche = F({"Racine": (3, 0, 0), "Torse": (2, 0, 0)},
           deux("Cuisse", (-45, 0, 0)), deux("Jambe", (80, 0, 0)), deux("Pied", (-35, 0, 0)),
           {"Cou1": (38, 0, 20), "Cou2": (30, 0, 18), "Cou3": (18, 0, 14), "Tete": (-26, 0, 12), "Machoire": (0, 0, 0)},
           queue(-1, 16, (1, 1.1, 1.2, 1.3, 1.4)), ailes((12, 22, 0), (34, 0, 0), (6, 0, 0)))
c = R.Clip(arm, "Dort", 96)
c.pose(0, couche)
c.pose(48, F(couche, {"Torse": (-2, 0, 0), "Cou1": (36, 0, 20), "Tete": (-28, 0, 12)}, ailes((9, 18, 0), (30, 0, 0), (6, 0, 0))))
c.pose(96, couche)
# Réveil (2,2 s) : ouvre l'œil, lève la tête, se redresse sur ses pattes et rugit ailes ouvertes.
c = R.Clip(arm, "Reveil", 66)
c.pose(0, couche)
c.pose(14, F(couche, {"Cou1": (10, 0, 12), "Cou2": (6, 0, 10), "Cou3": (0, 0, 6), "Tete": (-12, 0, 6), "Machoire": (6, 0, 0)}))
c.pose(30, F(ramasse, {"Cou1": (-6, 0, 0), "Tete": (-10, 0, 0)}, ailes((-10, -18, 0), (-20, 0, 0)), queue(-3, 6)))
c.pose(40, F(cabre, {"Tete": (14, 0, 0), "Cou3": (10, 0, 0), "Machoire": (40, 0, 0)}), {"Racine": (0, 0.3, 0.3)})
c.pose(54, F(cabre, {"Tete": (10, 0, 0), "Machoire": (34, 0, 0)}), {"Racine": (0, 0.3, 0.3)})
c.pose(66, F(ramasse, queue(-3, 10), {"Tete": (-2, 0, 0)}), {"Racine": (0, 0, -0.18)})


def ventre_au_sol(arm, corps, clips, images, sol=-0.12):
    """Cale la racine pour que le bas du ventre (os Torse, Bassin) soit à `sol` aux images données (couché)."""
    idx = [v.index for v in corps.data.vertices
           if any(corps.vertex_groups[gr.group].name in ("Torse", "Bassin") and gr.weight > 0.5 for gr in v.groups)]
    Rq = arm.pose.bones["Racine"].bone.matrix_local.to_quaternion()
    for nom in clips:
        act = bpy.data.actions.get(nom)
        if act is None: continue
        arm.animation_data.action = act
        fcs = [act.fcurves.find('pose.bones["Racine"].location', index=i) for i in range(3)]
        for f in images.get(nom, ()):
            bpy.context.scene.frame_set(f)
            ev = corps.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            mz = min((corps.matrix_world @ me.vertices[i].co).z for i in idx)
            ev.to_mesh_clear()
            d = Rq.inverted() @ (R.GQ @ Vector((0, 0, sol - mz)))
            for i, fc in enumerate(fcs):
                for k in fc.keyframe_points:
                    if abs(k.co.x - f) < 0.01: k.co.y += d[i]
                fc.update()


def caler_reveil():
    """Dort : ventre au sol à chaque image. Réveil : couché jusqu'à l'image 14, pieds au sol à partir de 30, entre
    les deux la racine passe d'un calage à l'autre."""
    act = bpy.data.actions["Dort"]
    ventre_au_sol(arm, neuf, ("Dort",), {"Dort": range(int(act.frame_range[0]), int(act.frame_range[1]) + 1)})
    act = bpy.data.actions["Reveil"]
    fin = int(act.frame_range[1])
    ventre_au_sol(arm, neuf, ("Reveil",), {"Reveil": range(0, 15)})
    pieds_au_sol(arm, neuf, ("Reveil",))              # tout le clip, puis on remet le début couché
    ventre_au_sol(arm, neuf, ("Reveil",), {"Reveil": range(0, 15)})
    fcs = [act.fcurves.find('pose.bones["Racine"].location', index=i) for i in range(3)]
    for fc in fcs:
        k = {round(p.co.x): p for p in fc.keyframe_points}
        a, b = k[14].co.y, k[30].co.y
        for f in range(15, 30):
            if f in k: k[f].co.y = a + (b - a) * (f - 14) / 16
        fc.update()


def relever(arm, corps, clips, os_nom, groupes, signe, sol=0.03, maxi=45.0):
    """Image par image, ajoute à `os_nom` la plus petite rotation (axe X du modèle, sens `signe`) qui garde au-dessus
    du sol les sommets des os `groupes` (queue qui traîne au sol au lieu de s'y enfoncer, poignets des ailes)."""
    idx = [v.index for v in corps.data.vertices
           if any(corps.vertex_groups[gr.group].name in groupes and gr.weight > 0.3 for gr in v.groups)]
    pb = arm.pose.bones[os_nom]
    Rq = pb.bone.matrix_local.to_quaternion()
    sc = bpy.context.scene
    def bas(f):
        sc.frame_set(f)
        ev = corps.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = ev.to_mesh()
        z = min((corps.matrix_world @ me.vertices[i].co).z for i in idx)
        ev.to_mesh_clear()
        return z
    for nom in clips:
        act = bpy.data.actions.get(nom)
        if act is None: continue
        arm.animation_data.action = act
        fcs = [act.fcurves.find('pose.bones["%s"].rotation_quaternion' % os_nom, index=i) for i in range(4)]
        for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1):
            if bas(f) >= sol: continue
            q0 = Quaternion([fc.evaluate(f) for fc in fcs])
            def poser(a):
                qa = R.GQ @ Euler((math.radians(a * signe), 0, 0)).to_quaternion() @ R.GQ.inverted()
                q = (Rq.inverted() @ qa @ Rq) @ q0
                for i, fc in enumerate(fcs):
                    for k in fc.keyframe_points:
                        if abs(k.co.x - f) < 0.01: k.co.y = q[i]
                    fc.update()
            lo, hi = 0.0, maxi
            for _ in range(7):
                m = (lo + hi) / 2
                poser(m)
                if bas(f) >= sol: hi = m
                else: lo = m
            poser(hi)


from mathutils import Quaternion, Euler
TOUS = ("Attente", "Marche", "Cote", "Course", "Charge", "Pietinement", "Grogne", "Rugissement", "Souffle", "SouffleCiel", "Queue", "Brisure")
R.assouplir(arm, boucles=("Attente", "Marche", "Cote", "Course", "Dort"))
pieds_au_sol(arm, neuf, TOUS)
caler_reveil()
relever(arm, neuf, TOUS + ("Dort", "Reveil"), "Queue1", ("Queue2", "Queue3", "Queue4", "Queue5"), 1)
for c_ in "GD":
    relever(arm, neuf, TOUS + ("Dort", "Reveil"), "AvantBras" + c_, ("Main" + c_, "Doigt1" + c_), -1)
print("TRIANGLES", L.triangles())
if FBX:
    R.exporter(FBX, [arm] + maillages)
elif "verifier" in args:
    verifier(arm, neuf, seuil=-0.05)
elif "poses" in args:
    R.planche(SORTIE, arm, [("Attente", 0), ("Attente", 18), ("Cote", 10), ("Course", 6), ("Charge", 8), ("Charge", 27), ("Pietinement", 25), ("Pietinement", 32), ("Grogne", 8), ("Souffle", 20), ("Souffle", 36),
                            ("SouffleCiel", 30), ("Queue", 22), ("Queue", 32), ("Brisure", 48)],
              taille=260, cadre=((0, 2.5, 4.0), 8.0), yaw=230, pitch=25)
else:
    clip = next((a[5:] for a in args if a.startswith("clip=")), None)
    act = bpy.data.actions[clip]
    R.planche(SORTIE, arm, [(clip, f) for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1, 4)],
              taille=260, cadre=((0, 2.5, 4.0), 8.0), yaw=270, pitch=12)
