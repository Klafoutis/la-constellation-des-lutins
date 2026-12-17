# Sol de l'étage 1 : grandes dalles de pierre irrégulières, fissurées, parfois soulevées ou cassées, avec herbes
# et mousse intégrées (joints, fissures, trous) et gravats. Ambiance donjon ancien abandonné.
#
# Chaque modèle est un module carré de 2 x 2 m qui remplace une dalle KayKit « floor_tile_small » dans
# Habillage_Etage1 (liste « dalles ») : même pose par le code (carrés de 2 m, quart de tour au hasard).
#   - origine au sol (z = 0 = dessus du cube « Sol »), emprise exacte de -1 à 1 (plaque de terre du fond) ;
#   - fond des joints : terre à 1 cm ; bas des dalles à 2 cm (= hauteurJoints : les herbes du code suivent
#     les arêtes du bas des dalles), dessus des dalles vers 5,5 cm ;
#   - modules sans « weeds » dans le nom : rien ne dépasse 7 cm (on peut poser un tapis dessus), herbe courte ;
#   - modules « weeds » (végétaux pour le code : jamais contre un mur, sous un tapis ou un obstacle) :
#     dalles soulevées ou enfoncées (relief), herbes hautes, touffes sur les dalles, gravats.
# Usage : blender -b --factory-startup -P etage1_sol.py -- <dossier de sortie>
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))  # lib_lutins.py (dossier blender/ du dépôt)
import lib_lutins as L
import bpy, bmesh
from mathutils import Vector, Matrix, noise

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ETAGE2 = "etage2" in args   # étage 2 : joints de terre brune, aucune herbe, dalles salies (retour de Roman, 10/12)
# étage 3 (ateliers des gnomes, retour de Roman du 17/12 : « trop carrelage de métal ») : le même pavé de pierre
# irrégulier, joints de suie, ni herbe ni mousse ; de rares incrustations de laiton (filet dans un joint, rosace,
# plaque de repère) au lieu des dalles de métal.
ETAGE3 = "etage3" in args
args = [a for a in args if a not in ("etage2", "etage3")]
SORTIE = (args[0] if args else os.path.dirname(os.path.dirname(os.path.abspath(__file__)))).replace("\\", "/")

J = 0.05        # largeur moyenne d'un joint
TERRE = 0.01    # fond des joints (plaque de terre)
BAS = 0.02      # bas des dalles (hauteurJoints dans Unity)
HAUT = 0.055    # dessus moyen d'une dalle
CHANF = 0.016   # chanfrein du dessus (hauteur)
PLAFOND = 0.068 # modules non « weeds » : rien au-dessus (tapis posés à 7 cm)

PIERRE = L.PIERRE_CHAUDE
MOUSSE = L.MOUSSE
LICHEN = L.LICHEN
TERRE_BRUNE = (7, 3)   # brun terre de la palette
SALETE = (7, 0)        # gris brun des taches
if ETAGE2: MOUSSE = LICHEN = TERRE_BRUNE
SUIE = (0, 0)          # joints de l'étage 3
LAITON3, BRONZE3, CUIVRE3 = (5, 2), (1, 3), (2, 0)
if ETAGE3: MOUSSE = LICHEN = SUIE


def uv_val(case, f, bord=False):
    col, lig = case
    if ETAGE2 and case == TERRE_BRUNE: f = 0.55 + f * 0.4   # terre sombre, pas orange
    f = min(0.98, max(0.02, f))
    u = (col * 128 + (118 if bord else 60)) / 1024
    v = 1 - (lig * 256 + 10 + f * 236) / 1024
    return (u, v)


class Maille:
    """Un seul maillage par module ; chaque face a ses propres sommets (ombrage plat) et sa teinte."""
    def __init__(s):
        s.bm = bmesh.new()
        s.uv = s.bm.loops.layers.uv.new("UVMap")

    def face(s, pts, case, f, bord=False):
        vs = [s.bm.verts.new(Vector(p)) for p in pts]
        try:
            fa = s.bm.faces.new(vs)
        except ValueError:
            return None
        fs = f if isinstance(f, (list, tuple)) else [f] * len(pts)
        for l, ff in zip(fa.loops, fs): l[s.uv].uv = uv_val(case, ff, bord)
        return fa


# ---------- polygones 2D convexes (listes de Vector 2D, sens trigonométrique) ----------

def aire(P):
    return 0.5 * sum(P[i].x * P[(i + 1) % len(P)].y - P[(i + 1) % len(P)].x * P[i].y for i in range(len(P)))


def centre(P):
    return sum(P, Vector((0, 0))) / len(P)


def dedans(P, p, marge=0.0):
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        e = b - a
        if e.length < 1e-9: continue
        if (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / e.length < marge: return False
    return True


def couper(P, q, n):
    """Partie de P où (p - q).n >= 0."""
    out = []
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        da, db = (a - q).dot(n), (b - q).dot(n)
        if da >= 0: out.append(a)
        if (da >= 0) != (db >= 0):
            out.append(a + (b - a) * (da / (da - db)))
    return out


def retrecir(P, d):
    """Polygone convexe rentré de d (bords décalés vers l'intérieur). None si dégénéré."""
    n = len(P)
    lignes = []
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]
        e = b - a
        if e.length < 1e-6: return None
        nn = Vector((-e.y, e.x)).normalized()
        lignes.append((a + nn * d, e))
    out = []
    for i in range(n):
        (p1, e1), (p2, e2) = lignes[i - 1], lignes[i]
        den = e1.x * e2.y - e1.y * e2.x
        if abs(den) < 1e-9:
            out.append(p2.copy()); continue
        t = ((p2.x - p1.x) * e2.y - (p2.y - p1.y) * e2.x) / den
        out.append(p1 + e1 * t)
    if aire(out) < aire(P) * 0.25: return None
    for i in range(n):  # pas de retournement
        if (out[(i + 1) % n] - out[i]).dot(P[(i + 1) % n] - P[i]) < 0: return None
    return out


def nettoyer(P, eps=0.004):
    out = []
    for p in P:
        if not out or (p - out[-1]).length > eps: out.append(p)
    if len(out) > 1 and (out[0] - out[-1]).length <= eps: out.pop()
    return out


# ---------- pièces de pierre ----------

class Piece:
    def __init__(s, P, f, z0, pente=Vector((0, 0)), ref=Vector((0, 0)), eclat=False):
        s.P, s.f, s.z0, s.pente, s.ref, s.eclat = P, f, z0, pente, ref, eclat

    def z(s, p):
        return s.z0 + s.pente.dot(p - s.ref)


def incliner(piece, rnd, montee, descente=0.0):
    """Le plan du dessus pivote sur un bord : un côté reste à z0, l'opposé monte (ou descend)."""
    a = rnd.uniform(0, 2 * math.pi)
    d = Vector((math.cos(a), math.sin(a)))
    ds = [p.dot(d) for p in piece.P]
    lo, hi = min(ds), max(ds)
    if hi - lo < 1e-3: return
    if descente and rnd.random() < 0.4:
        h = -rnd.uniform(0.3, 1.0) * descente
        piece.pente = d * (h / (hi - lo)); piece.ref = d * hi
    else:
        h = rnd.uniform(0.35, 1.0) * montee
        piece.pente = d * (h / (hi - lo)); piece.ref = d * lo


def dalle(M, pc, rnd):
    P = pc.P
    haut = retrecir(P, 0.012 if pc.eclat else 0.02)
    if haut is None:
        c = centre(P); haut = [c + (p - c) * 0.85 for p in P]
    n = len(P)
    zt = [max(BAS + CHANF + 0.006, pc.z(p)) for p in haut]
    zo = [max(BAS + 0.006, pc.z(p) - CHANF) for p in P]
    c = centre(haut)
    zc = max(BAS + CHANF + 0.006, pc.z(c)) + rnd.uniform(-0.005, 0.004)
    # dessus : éventail autour d'un centre un peu bombé ou creusé (facettes qui accrochent la lumière)
    for i in range(n):
        j = (i + 1) % n
        M.face([(haut[i].x, haut[i].y, zt[i]), (haut[j].x, haut[j].y, zt[j]), (c.x, c.y, zc)],
               PIERRE, [pc.f + 0.16, pc.f + 0.16, pc.f] if ETAGE2 else pc.f + rnd.uniform(-0.035, 0.035))   # étage 2 : crasse sur les bords
        # chanfrein (bande claire des bords de la palette)
        M.face([(P[i].x, P[i].y, zo[i]), (P[j].x, P[j].y, zo[j]), (haut[j].x, haut[j].y, zt[j]), (haut[i].x, haut[i].y, zt[i])],
               PIERRE, pc.f + 0.05, bord=True)
        # flanc, plus sombre vers le bas
        M.face([(P[i].x, P[i].y, BAS), (P[j].x, P[j].y, BAS), (P[j].x, P[j].y, zo[j]), (P[i].x, P[i].y, zo[i])],
               PIERRE, [0.95, 0.95, pc.f + 0.28, pc.f + 0.28])


def caillou(M, rnd, p, r, z0, f):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    for v in bm.verts:
        v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * r * 0.22
        v.co.z *= 0.62
    m = Matrix.Translation(Vector((p.x, p.y, z0 + r * 0.3))) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') \
        @ Matrix.Rotation(rnd.uniform(-0.4, 0.4), 4, 'X')
    bm.transform(m)
    for fa in bm.faces:
        pts = [v.co.copy() for v in fa.verts]
        if any(abs(q.x) > 0.998 or abs(q.y) > 0.998 for q in pts): continue
        if all(q.z < z0 + 0.004 for q in pts): continue   # dessous enterré : jamais vu
        zz = sum(q.z for q in pts) / 3
        M.face(pts, PIERRE, f + (0.18 if zz < z0 + r * 0.2 else 0) + rnd.uniform(-0.04, 0.04))
    bm.free()


def brin(M, rnd, base, h, dirn, z0=TERRE, case=MOUSSE, larg=0.02, penche=0.5):
    """Brin plat à deux faces qui s'effile et se courbe vers dirn (2 triangles, 6 s'il est assez haut)."""
    def borne(v): return Vector((max(-0.998, min(0.998, v.x)), max(-0.998, min(0.998, v.y)), v.z))
    d3 = Vector((dirn.x, dirn.y, 0))
    cote = Vector((-dirn.y, dirn.x, 0)) * larg * rnd.uniform(0.7, 1.2)
    cote.rotate(Matrix.Rotation(rnd.uniform(-0.6, 0.6), 3, 'Z'))
    b0 = Vector((base.x, base.y, z0))
    p0, p1 = borne(b0 - cote), borne(b0 + cote)
    fb, fh = 0.92, rnd.uniform(0.12, 0.38)
    pen = penche * rnd.uniform(0.5, 1.2)
    apex = borne(b0 + d3 * h * pen + Vector((0, 0, h * (1 - 0.35 * pen))))
    if h < 0.15:
        M.face([p0, p1, apex], case, [fb, fb, fh]); M.face([p1, p0, apex], case, [fb, fb, fh])
        return
    mil = b0 + d3 * h * pen * 0.25 + Vector((0, 0, h * 0.55))
    m0, m1 = borne(mil - cote * 0.55), borne(mil + cote * 0.55)
    fm = (fb + fh) / 2
    M.face([p0, p1, m1, m0], case, [fb, fb, fm, fm]); M.face([m0, m1, apex], case, [fm, fm, fh])
    M.face([p1, p0, m0, m1], case, [fb, fb, fm, fm]); M.face([m1, m0, apex], case, [fm, fm, fh])


def touffe(M, rnd, p, hmin, hmax, z0=TERRE, n=None, etal=0.018, z_sol=None):
    if ETAGE2 or ETAGE3: return   # pas d'herbe aux étages 2 et 3
    """Touffe qui s'ouvre en gerbe : brins du centre plus hauts et droits, ceux du bord plus courts et couchés
    vers l'extérieur. Deux verts mêlés."""
    n = n or rnd.randint(3, 6)
    a0 = rnd.uniform(0, 6.3)
    for k in range(n):
        a = a0 + 2 * math.pi * k / n + rnd.uniform(-0.4, 0.4)
        d = Vector((math.cos(a), math.sin(a)))
        r = rnd.uniform(0, 1) ** 0.7
        q = p + d * etal * r
        h = hmin + (hmax - hmin) * (1 - 0.6 * r) * rnd.uniform(0.55, 1.0)
        case = LICHEN if rnd.random() < 0.22 else MOUSSE
        z = z_sol(q) if z_sol else z0
        brin(M, rnd, q, h, d, z, case, penche=0.25 + 0.6 * r)


def coussin(M, rnd, p, r, z, h, case):
    """Coussinet de mousse bas : pyramide à 5 pans au bord irrégulier, sommet décentré (5 triangles)."""
    n = 5
    a0 = rnd.uniform(0, 6.3)
    bas = []
    for k in range(n):
        a = a0 + 2 * math.pi * k / n + rnd.uniform(-0.25, 0.25)
        k_ = rnd.uniform(0.75, 1.15)
        v = Vector((p.x + math.cos(a) * r * k_, p.y + math.sin(a) * r * k_, z - 0.002))
        v.x = max(-0.998, min(0.998, v.x)); v.y = max(-0.998, min(0.998, v.y))
        bas.append(v)
    som = Vector((p.x + rnd.uniform(-0.2, 0.2) * r, p.y + rnd.uniform(-0.2, 0.2) * r, z + h))
    fc = rnd.uniform(0.42, 0.6)
    for k in range(n):
        M.face([bas[k], bas[(k + 1) % n], som], case, [fc + 0.3, fc + 0.3, fc])


def mousse_rampante(M, rnd, centre_, rayon, z_sol, hmax, n, le_long=None):
    """Nappe de coussinets serrés autour d'un point (souvent un joint) : chaque coussinet se pose sur ce qu'il y a
    dessous (joint ou dalle), la mousse sort des joints et grimpe sur les bords des dalles."""
    case = LICHEN if rnd.random() < 0.25 else MOUSSE
    pts = []
    for _ in range(n):
        if le_long is not None:   # nappe étirée le long du joint
            u, v = rnd.uniform(-1, 1), rnd.uniform(-0.45, 0.45)
            q = centre_ + le_long * u * rayon * 1.7 + Vector((-le_long.y, le_long.x)) * v * rayon
            dist = rayon * min(1.0, (u * u + v * v) ** 0.5)
        else:
            a = rnd.uniform(0, 6.3); dist = rayon * rnd.uniform(0, 1) ** 0.8
            q = centre_ + Vector((math.cos(a), math.sin(a))) * dist
        if abs(q.x) > 0.97 or abs(q.y) > 0.97: continue
        r = rayon * rnd.uniform(0.45, 0.7) * (1 - 0.4 * dist / rayon)
        z = z_sol(q)
        coussin(M, rnd, q, r, z, min(hmax, r * rnd.uniform(0.25, 0.4)), case)
        pts.append((q, z))
    return pts


# ---------- découpe d'un module 2 x 2 m ----------

def decouper(rnd, n_vise):
    rects = [(-1.0, -1.0, 1.0, 1.0)]
    for _ in range(40):
        trop = [r for r in rects if max(r[2] - r[0], r[3] - r[1]) > 1.5 + 1e-6]
        coupables = [r for r in rects if max(r[2] - r[0], r[3] - r[1]) > 1.2]
        if not trop and (len(rects) >= n_vise or not coupables): break
        r = rnd.choice(trop or coupables)
        x0, y0, x1, y1 = r
        w, h = x1 - x0, y1 - y0
        selon_x = w > h + 0.05 or (abs(w - h) <= 0.05 and rnd.random() < 0.5)
        lg = w if selon_x else h
        if lg < 1.2: continue
        t = rnd.uniform(0.6, lg - 0.6)
        t = round(t / 0.05) * 0.05
        rects.remove(r)
        if selon_x: rects += [(x0, y0, x0 + t, y1), (x0 + t, y0, x1, y1)]
        else: rects += [(x0, y0, x1, y0 + t), (x0, y0 + t, x1, y1)]
    return rects


def contour(rnd, r):
    """Rectangle rentré d'un demi-joint irrégulier, coins usés, sommets un peu bougés."""
    x0, y0, x1, y1 = r
    g = lambda: J / 2 + rnd.uniform(-0.006, 0.01)
    x0 += g(); y0 += g(); x1 -= g(); y1 -= g()
    coins = [Vector((x0, y0)), Vector((x1, y0)), Vector((x1, y1)), Vector((x0, y1))]
    P = []
    for i, c in enumerate(coins):
        a, b = coins[i - 1], coins[(i + 1) % 4]
        if rnd.random() < 0.4:
            d = rnd.uniform(0.03, 0.11)
            P.append(c + (a - c).normalized() * d)
            P.append(c + (b - c).normalized() * d * rnd.uniform(0.6, 1.4))
        else:
            P.append(c + Vector((rnd.uniform(-0.01, 0.01), rnd.uniform(-0.01, 0.01))))
    return nettoyer(P)


def briser(rnd, P, n_coupes):
    """Éclats d'une dalle : coupes droites près du centre, fente de 1,2 cm entre éclats. Renvoie (éclats, fentes)."""
    morceaux = [P]
    fentes = []
    for _ in range(n_coupes):
        morceaux.sort(key=aire, reverse=True)
        Q = morceaux.pop(0)
        c = centre(Q)
        xs = [p.x for p in Q]; ys = [p.y for p in Q]
        long_x = (max(xs) - min(xs)) > (max(ys) - min(ys))
        a = (0 if long_x else math.pi / 2) + rnd.uniform(-0.9, 0.9)  # coupe en travers du grand côté
        n = Vector((math.cos(a), math.sin(a)))
        q = c + Vector((rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12)))
        A = nettoyer(couper(Q, q + n * 0.011, n))
        B = nettoyer(couper(Q, q - n * 0.011, -n))
        if len(A) < 3 or len(B) < 3 or aire(A) < 0.02 or aire(B) < 0.02:
            morceaux.append(Q); continue
        morceaux += [A, B]
        # segment de fente (pour les herbes) : la ligne de coupe dans Q
        t = Vector((-n.y, n.x))
        pts = [q + t * s for s in [x / 20 - 1.5 for x in range(61)] if dedans(Q, q + t * s, 0.01)]
        if len(pts) >= 2: fentes.append((pts[0], pts[-1]))
    return morceaux, fentes


# ---------- un module ----------

def module(nom, graine, relief=False, haute=False, fissures=0, trous=0, gravats=0, n_vise=None, laiton=None):
    rnd = random.Random(graine)
    M = Maille()
    # plaque de terre moussue au fond des joints : fixe l'emprise du modèle à 2 x 2 m exactement
    M.face([(-1, -1, TERRE), (1, -1, TERRE), (1, 1, TERRE), (-1, 1, TERRE)], MOUSSE, 0.88 if ETAGE3 else 0.93)

    rects = decouper(rnd, n_vise or rnd.randint(3, 4))
    teintes = [0.52, 0.62, 0.72] if ETAGE2 else [0.36, 0.46, 0.56] if ETAGE3 else [0.44, 0.56, 0.68]
    pieces, fentes, creux = [], [], []
    ordre = list(range(len(rects))); rnd.shuffle(ordre)
    a_briser = set(ordre[:fissures])
    for i, r in enumerate(rects):
        P = contour(rnd, r)
        f = rnd.choice(teintes) + rnd.uniform(-0.03, 0.03)
        if i in a_briser:
            eclats, fs = briser(rnd, P, rnd.randint(1, 3) if relief else rnd.randint(1, 2))
            fentes += fs
            for E in eclats:
                pieces.append(Piece(E, f + rnd.uniform(-0.04, 0.04), HAUT + rnd.uniform(-0.006, 0.0), eclat=True))
        else:
            pieces.append(Piece(P, f, HAUT + rnd.uniform(-0.005, 0.004)))

    # trous : des éclats manquent, on voit la terre
    eclats = [p for p in pieces if p.eclat]
    rnd.shuffle(eclats)
    for p in eclats[:trous]:
        pieces.remove(p); creux.append(p.P)

    # relief
    for p in pieces:
        if relief:
            if p.eclat and rnd.random() < 0.85: incliner(p, rnd, 0.13, descente=0.03)
            elif not p.eclat and rnd.random() < 0.55: incliner(p, rnd, 0.08, descente=0.025)
        elif p.eclat and rnd.random() < 0.5:
            incliner(p, rnd, 0.0, descente=0.012)   # éclat juste un peu enfoncé
            if p.pente.length and max(p.z(q) for q in p.P) > HAUT + 0.004: p.pente = Vector((0, 0))
    for p in pieces: dalle(M, p, rnd)

    def z_sol(q):
        for p in pieces:
            if dedans(p.P, q): return max(BAS + CHANF, p.z(q))
        return TERRE

    # herbes dans les joints : le long des bords des rectangles, par paquets (bruit)
    hmin, hmax = (0.06, 0.22) if haute else (0.025, 0.055)
    seuil = -0.25 if haute else -0.05
    decal = Vector((graine * 1.7, graine * 2.3, graine * 0.9))
    for r in rects:
        x0, y0, x1, y1 = r
        bords = [(Vector((x0, y0)), Vector((x1, y0))), (Vector((x1, y0)), Vector((x1, y1))),
                 (Vector((x1, y1)), Vector((x0, y1))), (Vector((x0, y1)), Vector((x0, y0)))]
        for a, b in bords:
            L_ = (b - a).length
            s = rnd.uniform(0, 0.08)
            while s < L_:
                q = a + (b - a) * (s / L_)
                q = Vector((max(-0.985, min(0.985, q.x)), max(-0.985, min(0.985, q.y))))
                if noise.noise(Vector((q.x * 2.6, q.y * 2.6, 0)) + decal) > seuil and rnd.random() < 0.35:
                    touffe(M, rnd, q, hmin, hmax, etal=0.02)
                s += rnd.uniform(0.08, 0.16)
    # herbes dans les fentes
    for a, b in fentes:
        L_ = (b - a).length
        s = rnd.uniform(0, 0.1)
        while s < L_:
            if rnd.random() < (0.7 if haute else 0.45):
                touffe(M, rnd, a + (b - a) * (s / L_), hmin, hmax * 0.8, n=rnd.randint(3, 4), etal=0.01)
            s += rnd.uniform(0.07, 0.14)
    # trous : herbe drue et gravats
    for C in creux:
        xs = [p.x for p in C]; ys = [p.y for p in C]
        for _ in range(int(aire(C) * (150 if haute else 90))):
            q = Vector((rnd.uniform(min(xs), max(xs)), rnd.uniform(min(ys), max(ys))))
            if dedans(C, q, 0.01): touffe(M, rnd, q, hmin, hmax * (1.2 if haute else 1.0), n=rnd.randint(4, 7), etal=0.035)
        for _ in range(int(aire(C) * 40) + 2):
            q = Vector((rnd.uniform(min(xs), max(xs)), rnd.uniform(min(ys), max(ys))))
            if dedans(C, q, 0.03):
                caillou(M, rnd, q, rnd.uniform(0.03, 0.08) if haute else rnd.uniform(0.02, 0.035), TERRE, rnd.uniform(0.45, 0.7))

    # mousse en coussinets : elle sort des joints et grimpe sur le bord de presque toutes les dalles ;
    # touffes d'herbe dans la mousse pour les modules « weeds »
    hm = 0.02 if haute else max(0.004, PLAFOND - HAUT - 0.004)
    for p in ([] if ETAGE3 else pieces):
        if rnd.random() < (0.85 if not p.eclat else 0.45):
            for _ in range(rnd.randint(1, 2)):
                i = rnd.randrange(len(p.P))
                a_, b_ = p.P[i], p.P[(i + 1) % len(p.P)]
                q = a_ + (b_ - a_) * rnd.uniform(0.1, 0.9)
                ray = rnd.uniform(0.12, 0.24) if not p.eclat else rnd.uniform(0.07, 0.13)
                pts = mousse_rampante(M, rnd, q, ray, z_sol, hm, rnd.randint(6, 9), (b_ - a_).normalized())
                if pts and haute and rnd.random() < 0.6:
                    c, z = rnd.choice(pts)
                    touffe(M, rnd, c, 0.05, 0.15, n=rnd.randint(4, 6), etal=0.04, z_sol=lambda v: z_sol(v) + 0.006)
    # quelques coussinets isolés dans les joints
    for r in ([] if ETAGE3 else rects):
        if rnd.random() < 0.5:
            x0, y0, x1, y1 = r
            q = Vector((rnd.choice([x0, x1]), rnd.uniform(y0, y1))) if rnd.random() < 0.5 else Vector((rnd.uniform(x0, x1), rnd.choice([y0, y1])))
            if abs(q.x) < 0.95 and abs(q.y) < 0.95:
                coussin(M, rnd, q, rnd.uniform(0.025, 0.045), TERRE, 0.025, MOUSSE)

    # gravats sur le sol
    foyers = [centre(C) for C in creux] + [(a + b) / 2 for a, b in fentes]
    for k in range(gravats):
        if foyers and rnd.random() < 0.7:
            c = rnd.choice(foyers)
            q = c + Vector((rnd.gauss(0, 0.22), rnd.gauss(0, 0.22)))
        else:
            q = Vector((rnd.uniform(-0.9, 0.9), rnd.uniform(-0.9, 0.9)))
        r = rnd.uniform(0.04, 0.09) if rnd.random() < 0.75 else rnd.uniform(0.1, 0.15)
        if not haute:   # module bas : petits éclats seulement dans les joints et les fentes (sous 7 cm)
            r = rnd.uniform(0.02, 0.032)
            if z_sol(q) > TERRE: continue
        if abs(q.x) > 0.99 - r or abs(q.y) > 0.99 - r: continue
        caillou(M, rnd, q, r, z_sol(q) - 0.004, rnd.uniform(0.42, 0.68))

    if laiton: incruster(M, rnd, laiton, rects, pieces)
    # if ETAGE2: salir(M, rnd, pieces)   # taches rondes : trop « pois », la crasse des bords suffit

    ob = L.objet(nom, M.bm)
    ob.data.materials.append(L.materiau())
    L.plat(ob)
    if not haute:
        zmax = max(v.co.z for v in ob.data.vertices)
        if zmax > PLAFOND: print("ATTENTION", nom, "dépasse", round(zmax, 3))
    return ob


def pave_m(M, P, z0, z1, case, f, fc=None):
    """Prisme droit sur le polygone P (dessus + flancs) dans le maillage du module."""
    n = len(P)
    M.face([(q.x, q.y, z1) for q in P], case, f)
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]
        M.face([(a.x, a.y, z0), (b.x, b.y, z0), (b.x, b.y, z1), (a.x, a.y, z1)], case, fc if fc is not None else min(0.95, f + 0.25))


def cercle(c, r, n, a0=0.0):
    return [c + Vector((math.cos(a0 + 2 * math.pi * k / n), math.sin(a0 + 2 * math.pi * k / n))) * r for k in range(n)]


def incruster(M, rnd, genre, rects, pieces):
    """Étage 3 : incrustation discrète de métal gnome dans le pavé (rien ne dépasse le dessus des pierres)."""
    if genre == "filet":
        # filet de laiton couché au fond d'un joint qui traverse le module (le plus long joint intérieur)
        coupes = []
        for x0, y0, x1, y1 in rects:
            for x in (x0, x1):
                if -0.99 < x < 0.99: coupes.append(("x", x, y0, y1))
            for y in (y0, y1):
                if -0.99 < y < 0.99: coupes.append(("y", y, x0, x1))
        if not coupes: return
        sens, v, a, b = max(coupes, key=lambda c: c[3] - c[2])
        l = 0.014
        P = [Vector((v - l, a + 0.02)), Vector((v + l, a + 0.02)), Vector((v + l, b - 0.02)), Vector((v - l, b - 0.02))] if sens == "x" else \
            [Vector((a + 0.02, v - l)), Vector((b - 0.02, v - l)), Vector((b - 0.02, v + l)), Vector((a + 0.02, v + l))]
        pave_m(M, P, TERRE, BAS + 0.012, LAITON3, 0.62)
    elif genre == "rosace":
        # petite rose des vents de bronze et de laiton sertie dans la plus grande pierre
        p = max(pieces, key=lambda q: aire(q.P))
        c = centre(p.P)
        z = p.z(c) + 0.002
        pave_m(M, cercle(c, 0.2, 12), z - 0.02, z, BRONZE3, 0.78)
        pave_m(M, cercle(c, 0.165, 12), z, z + 0.003, LAITON3, 0.66)
        for k in range(4):
            a = k * math.pi / 2
            d = Vector((math.cos(a), math.sin(a))); t = Vector((-d.y, d.x))
            M.face([(c.x + t.x * 0.035, c.y + t.y * 0.035, z + 0.005), (c.x + d.x * 0.15, c.y + d.y * 0.15, z + 0.005),
                    (c.x - t.x * 0.035, c.y - t.y * 0.035, z + 0.005)], BRONZE3 if k else CUIVRE3, 0.35 if k else 0.4)
        pave_m(M, cercle(c, 0.025, 6), z + 0.003, z + 0.008, LAITON3, 0.3)
    elif genre == "plaque":
        # plaque de repère des gnomes : petit carré de cuivre riveté sur une pierre, de travers
        p = rnd.choice(pieces)
        c = centre(p.P) + Vector((rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1)))
        a = rnd.uniform(0, 6.3)
        z = p.z(c) + 0.001
        pave_m(M, cercle(c, 0.12, 4, a + math.pi / 4), z - 0.01, z + 0.004, CUIVRE3, 0.5)
        for k in range(4):
            q = c + Vector((math.cos(a + k * math.pi / 2), math.sin(a + k * math.pi / 2))) * 0.085
            pave_m(M, cercle(q, 0.012, 5), z + 0.004, z + 0.008, LAITON3, 0.35)


def salir(M, rnd, pieces):
    """Étage 2 : taches de boue et de crasse sur les dalles (polygones plats qui suivent le dessus de la dalle)."""
    for p in pieces:
        if rnd.random() < 0.65: continue
        for _ in range(1):
            c = centre(p.P) + Vector((rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25)))
            r = rnd.uniform(0.12, 0.34)
            n = 12
            ray = [rnd.uniform(0.35, 1.15) for _ in range(n)]
            ray = [(ray[k - 1] + 2 * ray[k] + ray[(k + 1) % n]) / 4 for k in range(n)]   # contour de flaque, pas d'étoile
            a0 = rnd.uniform(0, 6.3); ex = rnd.uniform(1.0, 1.8)
            pts = [c + Vector((math.cos(a0 + 2 * math.pi * k / n) * ex, math.sin(a0 + 2 * math.pi * k / n))) * r * ray[k] for k in range(n)]
            haut = retrecir(p.P, 0.03)
            if haut is None or not all(dedans(haut, q) for q in pts): continue
            case = SALETE
            f = rnd.uniform(0.5, 0.65)
            M.face([(q.x, q.y, p.z(q) + 0.008) for q in pts], case, f)


VARIANTES3 = [
    ("sol3_pave_A", dict(graine=31)),
    ("sol3_pave_B", dict(graine=32)),
    ("sol3_pave_C", dict(graine=33, n_vise=4)),
    ("sol3_pave_fissure", dict(graine=34, fissures=1)),
    ("sol3_pave_casse", dict(graine=35, fissures=2, gravats=10)),
    ("sol3_pave_filet", dict(graine=36, laiton="filet")),
    ("sol3_pave_rosace", dict(graine=37, n_vise=3, laiton="rosace")),
    ("sol3_pave_plaque", dict(graine=38, laiton="plaque")),
]

VARIANTES = [
    ("sol_dalle_A", dict(graine=11)),
    ("sol_dalle_B", dict(graine=12)),
    ("sol_dalle_fissuree", dict(graine=13, fissures=2)),
    ("sol_dalle_cassee", dict(graine=14, fissures=2, gravats=14)),
    ("sol_dalle_weeds_A", dict(graine=21, relief=True, haute=True, fissures=1, gravats=4)),
    ("sol_dalle_weeds_B", dict(graine=22, relief=True, haute=True, fissures=1, gravats=5)),
    ("sol_dalle_weeds_C", dict(graine=23, relief=True, haute=True, fissures=2, gravats=3)),
    ("sol_dalle_weeds_cassee", dict(graine=24, relief=True, haute=True, fissures=3, gravats=10)),
    ("sol_dalle_weeds_gravats", dict(graine=25, relief=True, haute=True, fissures=4, gravats=14)),
]


if __name__ == "__main__":
    L.reset()
    os.makedirs(SORTIE + "/fbx", exist_ok=True)
    os.makedirs(SORTIE + "/apercus", exist_ok=True)
    os.makedirs(SORTIE + "/blend", exist_ok=True)
    obs = []
    for nom, kw in (VARIANTES3 if ETAGE3 else VARIANTES):
        ob = module(nom, **kw)
        obs.append(ob)
    for ob in obs:
        tri = sum(p.loop_total - 2 for p in ob.data.polygons)
        print("MODULE", ob.name, tri, "triangles")
        L.exporter(SORTIE + "/fbx/" + ("sol2" + ob.name[3:] if ETAGE2 else ob.name) + ".fbx", [ob])
    # rangée des modules (pour le .blend et la planche)
    for i, ob in enumerate(obs):
        ob.location = ((i % 5) * 2.4, -4 - (i // 5) * 2.4, 0)
    # sol assemblé : 5 x 5 modules tirés au hasard, quarts de tour (comme dans le jeu)
    rnd = random.Random(7)
    poids = [(o, 1.0 if "weeds" not in o.name else 2.2) for o in obs]
    total = sum(w for _, w in poids)
    for i in range(5):
        for k in range(5):
            bord = i in (0, 4) or k in (0, 4)
            choix = [(o, w) for o, w in poids if not (bord and "weeds" in o.name)]
            t = rnd.uniform(0, sum(w for _, w in choix))
            for o, w in choix:
                t -= w
                if t <= 0: break
            c = bpy.data.objects.new("Contexte_%d_%d" % (i, k), o.data)
            bpy.context.scene.collection.objects.link(c)
            c.location = (i * 2.0, k * 2.0 + 2, 0)
            c.rotation_euler = (0, 0, math.pi / 2 * rnd.randint(0, 3))
    L.apercu(SORTIE + "/apercus/sol_assemble.png", taille=1100, cadre=((4.0, 6.0, 0.0), 5.2))
    L.apercu(SORTIE + "/apercus/modules.png", taille=1100, cadre=((4.8, -5.2, 0.0), 5.6))
    L.sauver_blend(SORTIE + "/blend/etage1_sol.blend")
    print("FINI")
