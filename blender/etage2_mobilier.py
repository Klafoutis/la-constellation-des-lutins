# Étage 2 : mobilier et objets du quotidien des gobelins (facettes, bois gobelin récent).
# Paillasse, piège à loup (animation « Fermeture »), linge (intact et déchiré), coin de peinture de guerre,
# trophées (tête de sanglier, peau tendue, pique à crânes), 4 sièges du conseil, trou de souris.
# Repère : caméra du jeu en -x -y ; les pièces adossées ont le mur en +y et regardent vers -y.
# Usage : blender -b --factory-startup -P etage2_mobilier.py -- <nom|tout> apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
from mathutils import Vector
import etage2_reparations as R

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0] if args else "tout"
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
BLEND = next((a for a in args if a.endswith(".blend")), None)

O8 = math.pi / 8
PAILLE = (1, 3)
ROUGE = (3, 2)
BLEU_GRIS = (2, 1)
TERRE_CUITE = (6, 0)
CREME = (0, 3)
BRUN = (4, 0)
VERRE = (6, 2)
VERT = (1, 2)
VIOLET = (3, 1)
CYAN = (5, 1)


def mat(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.85):
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o


def noir(bms, parent, nom="Noir"):
    return mat(nom, bms, parent, L.NOIR, clair=0.85, sombre=0.95)


def boule(r, sub=1):
    b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=sub, radius=r)
    return b


def bosseler(bm, rnd, amp):
    for v in bm.verts:
        if v.co.length > 1e-4: v.co += v.co.normalized() * rnd.uniform(-amp, amp)
    return bm


def secouer(bm, rnd, amp):
    for v in bm.verts: v.co += Vector((rnd.uniform(-amp, amp), rnd.uniform(-amp, amp), rnd.uniform(-amp, amp)))
    return bm


def tissu(w, h, rnd, onde=0.04, dechire=0.0, nx=6, nz=6, ep=0.012):
    """Pan de tissu qui pend (x de -w/2 à w/2, z de 0 à -h), ondulé en y ; dechire : bas en dents irrégulières."""
    bm = L.bmesh.new()
    vs = []
    for j in range(nz + 1):
        ligne = []
        for i in range(nx + 1):
            x = -w / 2 + w * i / nx
            z = -h * j / nz
            if j == nz and dechire: z += rnd.uniform(0, dechire)
            y = onde * math.sin(i * 1.7 + j * 0.4) * (0.3 + j / nz) + rnd.uniform(-0.004, 0.004)
            ligne.append(bm.verts.new((x, y, z)))
        vs.append(ligne)
    for j in range(nz):
        for i in range(nx):
            bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=ep)
    return bm


def bouteille(rnd, h):
    p = [(0.75, 0), (1, 0.08), (1, 0.55), (0.45, 0.7), (0.4, 0.92), (0.5, 0.95), (0.5, 1.0), (0, 1.0)]
    rr = rnd.uniform(0.3, 0.45) * h
    return L.tour([(a * rr, z * h) for a, z in p], 8)


# ---------- modèles ----------

def paillasse(r, rnd):
    """Cadre de planches basses, matelas de paille bosselé, couverture rapiécée froissée, coussin."""
    pl = []
    for s in (-1, 1):
        pl.append(T(B(0.08, 2.0, 0.18, 0.01, (1, 1), True), (s * 0.48, 0, 0), (0, 0, rnd.uniform(-2, 2))))
        pl.append(T(B(1.04, 0.08, 0.16, 0.01, (1, 1), True), (0, s * 0.96, 0), (0, 0, rnd.uniform(-3, 3))))
    for k in range(5): pl.append(T(B(0.9, 0.16, 0.03, 0.005), (0, -0.8 + k * 0.4, 0.06)))
    R.bois("Cadre", pl, r, "recent", 0, 0.2)
    m = T(bosseler(boule(1, 2), rnd, 0.08), (0, 0, 0.14), (0, 0, 0), (0.46, 0.94, 0.13))
    brins = [T(B(0.012, 0.22, 0.012), (rnd.uniform(-0.45, 0.45), s * rnd.uniform(0.9, 0.98), rnd.uniform(0.08, 0.16)),
               (rnd.uniform(-20, 20), 0, rnd.uniform(-40, 40))) for s in (-1, 1) for _ in range(6)]
    mat("Paille", [m] + brins, r, PAILLE, 0.0, 0.28, 0.1, 0.8)
    def dessus(x, y): return 0.14 + 0.13 * math.sqrt(max(0.0, 1 - (x / 0.5) ** 2 - (y / 0.97) ** 2)) + 0.018 * math.sin(y * 11 + x * 4)
    c = tissu(0.97, 1.35, rnd, onde=0.0, nx=7, nz=9, ep=0.015)
    for v in c.verts:                                      # couverture posée sur la paille, bords qui retombent
        x, y = v.co.x, -0.62 - v.co.z
        v.co = Vector((x, y, dessus(x, y) + 0.03 + v.co.y))
    mat("Couverture", [c], r, BLEU_GRIS, 0, 0.3, 0.3, 0.75)
    pieces = []
    for (x, y, a, w, l) in ((0.12, -0.45, 12, 0.22, 0.2), (-0.2, 0.15, -8, 0.16, 0.18)):
        p = T(B(w, l, 0.02), (0, 0, 0), (0, 0, a))
        for v in p.verts:
            v.co.x += x; v.co.y += y
            v.co.z += dessus(v.co.x, v.co.y) + 0.05
        pieces.append(p)
    mat("Pieces", pieces, r, ROUGE, clair=0.4, sombre=0.8)
    mat("Coussin", [T(bosseler(boule(1, 1), rnd, 0.1), (0, 0.72, 0.29), (0, 0, 0), (0.32, 0.17, 0.08))], r, CREME, clair=0.3, sombre=0.7)


def fonte(bms, parent, rnd, nom):
    """Fonte gris-noir, environ une face sur quatre piquée de rouille orangée (plus vers le bas)."""
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, L.NOIR, clair=0.02, sombre=0.4)
    graine = random.Random(rnd.random())
    L.peindre_faces(o, lambda p, ob: graine.random() < 0.1 + 0.1 * (p.normal.z < 0.3), (6, 0), clair=0.8, sombre=1.0)
    return o


def piege(r, rnd, ferme=False):
    """Piège à loup ouvert : barre, ressorts, palette au centre, deux mâchoires dentées à plat (pivots
    « Machoire G » / « Machoire D » sur l'axe x, qui se referment en tournant de 90°), chaîne vers un piquet."""
    fe = [B(0.56, 0.08, 0.03, 0.008, (1, 1), True), prisme(10, [0.09, 0.09], [0.03, 0.05], rot=O8)]
    for s in (-1, 1):
        fe.append(T(B(0.26, 0.07, 0.05, 0.012, (0.85, 0.85), True), (s * 0.42, 0, 0)))          # ressorts
        fe.append(T(L.tore(0.035, 0.012, 8, 4), (s * 0.5, 0, 0.065), (90, 0, 0)))
    fonte(fe, r, rnd, "Plaque")
    for c, s in (("D", 1), ("G", -1)):
        p = L.vide("Machoire " + c, (0, 0, 0.05), r)
        m = []
        n = 10
        for k in range(n):
            a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
            p0 = Vector((0.27 * math.cos(a0), s * 0.24 * math.sin(a0), 0))
            p1 = Vector((0.27 * math.cos(a1), s * 0.24 * math.sin(a1), 0))
            m.append(L.membre(p0, p1, 0.017, 0.017, 6))
            if 0 < k < n - 1:                                                         # dents vers le haut
                mid = (p0 + p1) / 2
                m.append(T(prisme(4, [0.024, 0.0], [0.0, 0.065], rot=O8), (mid.x, mid.y, 0)))
        fonte(m, p, rnd, "Fer")
        if ferme: p.rotation_euler = (math.radians(s * 90), 0, 0)
    ch = []
    for k in range(7):
        ch.append(T(L.tore(0.035, 0.009, 8, 4), (-0.59 - k * 0.056, 0, 0.012), (90, 0, 0) if k % 2 else (0, 0, 0)))
    fonte(ch, r, rnd, "Chaine")
    R.bois("Piquet", [T(prisme(5, [0.035, 0.035, 0.0], [-0.1, 0.12, 0.2], rot=0.3), (-1.0, 0, 0))], r, "recent", 0, 0.2)


def animer_piege(signe=1):
    """Fermeture en 10 images : claque, rebondit, reste fermé (signe -1 une fois la scène tournée pour l'export)."""
    bpy = L.bpy
    sc = bpy.context.scene; sc.render.fps = 30
    for c, s in (("D", 1), ("G", -1)):
        p = bpy.data.objects["Machoire " + c]
        p.animation_data_create(); p.animation_data.action = bpy.data.actions.new("Fermeture_" + c)
        for f, a in ((0, 0), (3, 94), (5, 82), (7, 90), (10, 90)):
            p.rotation_euler = (math.radians(signe * s * a), 0, 0); p.keyframe_insert("rotation_euler", frame=f)
    sc.frame_start, sc.frame_end = 0, 10
    sc.frame_set(0)


def linge(r, rnd, dechire=False):
    """Corde à linge entre deux poteaux : draps, chiffon, chaussettes, pinces ; version déchirée (draps arrachés)."""
    pl, cx = [], []
    for s in (-1, 1):
        pl.append(T(R.poteau(1.9, 0.09, rnd), (s * 1.5, 0, 0), (0, s * -3, 0)))
        pl.append(T(B(0.07, 0.4, 0.07, 0.01), (s * 1.47, 0, 1.8)))
        cx += R.cailloux(3, ((s * 1.5 - 0.15, s * 1.5 + 0.15), (-0.15, 0.15)), rnd, 0, (0.05, 0.09))
    def z(x): return 1.76 - 0.16 * (1 - (x / 1.5) ** 2)
    corde = [L.tube((-1.5, 0, 1.76), (0, 0, 1.44), (1.5, 0, 1.76), 0.012, 0.012, 6, 12)]
    def accroche(bm, x):
        for v in bm.verts:
            v.co.x += x; v.co.z += z(v.co.x) + 0.01
        return bm
    draps, draps2, chiffons, pinces = [], [], [], []
    def pendre(liste, w, h, x, onde=0.05, dech=0.0):
        liste.append(accroche(tissu(w, h, rnd, onde, dech), x))
        for px in (x - w / 2 + 0.05, x + w / 2 - 0.05):
            pinces.append(T(B(0.025, 0.035, 0.09, 0.004), (px, 0, z(px) + 0.01)))
    if not dechire:
        pendre(draps, 0.85, 1.0, -0.8)
        pendre(chiffons, 0.35, 0.4, -0.05, 0.03, 0.08)
        pendre(draps2, 0.7, 0.85, 0.75)
        chaus_x = (0.25, 0.42)
    else:
        pendre(draps, 0.85, 0.5, -0.8, 0.05, 0.28)                       # arraché à mi-hauteur
        pendre(chiffons, 0.35, 0.22, -0.05, 0.03, 0.12)
        pendre(draps2, 0.3, 0.7, 0.55, 0.05, 0.3)
        pendre(draps2, 0.22, 0.45, 0.98, 0.05, 0.25)
        tas = tissu(0.8, 0.6, rnd, 0.0, 0.15, ep=0.01)                     # morceau tombé au sol
        for v in tas.verts:
            v.co = Vector((v.co.x, -v.co.z, 0.012 + v.co.y + 0.03 * (1 + math.sin(v.co.x * 9 - v.co.z * 7))))
        draps.append(T(tas, (-0.75, -0.55, 0), (0, 0, 15)))
        chaus_x = (0.25,)
    for k, x in enumerate(chaus_x):
        c = L.fusionner(T(B(0.1, 0.06, 0.3, 0.01), (0, 0, -0.15)), T(B(0.18, 0.07, 0.08, 0.01), (0.04, 0, -0.32)))
        chiffons.append(T(c, (x, 0, z(x) + 0.02), (0, 6 - 12 * k, 0)))
        pinces.append(T(B(0.025, 0.035, 0.09, 0.004), (x, 0, z(x) + 0.01)))
    R.bois("Bois", pl + pinces, r, "recent", 0, 2)
    R.pierre(cx, r, 0, 0.2)
    R.corde(corde, r)
    mat("Draps", draps, r, CREME, 0.0, 1.8, 0.1, 0.6)
    mat("Draps2", draps2, r, BLEU_GRIS, 0.6, 1.8, 0.2, 0.65)
    mat("Chiffons", chiffons, r, ROUGE, 1.0, 1.8, 0.3, 0.75)


def peinture(r, rnd):
    """Coin de peinture de guerre : 3 pots de terre (rouge, blanc, noir), pinceaux en bâton, planche barbouillée,
    miroir volé dans un cadre doré ébréché, appuyé au mur."""
    R.contexte([T(B(2.2, 0.3, 3.0, 0, (1, 1), True), (0, 0.45, 0))], r)
    pots, peint = [], {ROUGE: [], L.BLANC: [], L.NOIR: []}
    for (x, y, h, rr, coul) in ((-0.55, -0.1, 0.24, 0.13, ROUGE), (-0.22, -0.32, 0.18, 0.11, L.BLANC), (-0.72, -0.45, 0.15, 0.1, L.NOIR)):
        prof = [(rr * 0.75, 0), (rr, h * 0.45), (rr * 0.8, h * 0.9), (rr * 0.88, h), (rr * 0.7, h), (rr * 0.66, h * 0.8), (0, h * 0.8)]
        pots.append(T(L.tour(prof, 10), (x, y, 0)))
        peint[coul].append(T(prisme(10, [rr * 0.67, rr * 0.67], [h * 0.8, h * 0.81]), (x, y, 0)))
        peint[coul].append(T(B(0.04, 0.02, h * 0.45, 0.005), (x + rr * 0.62, y - rr * 0.62, h * 0.55), (0, 0, -45)))   # coulure
    mat("Pots", pots, r, TERRE_CUITE, 0, 0.25, 0.2, 0.7)
    for c, bms in peint.items(): mat("Peinture", bms, r, c, clair=0.3, sombre=0.6)
    manches, bouts = [], []
    for (x, y, rx, ry) in ((-0.55, -0.1, 14, -10), (-0.22, -0.32, -12, 16)):
        manches.append(T(prisme(5, [0.012, 0.012], [0.12, 0.5]), (x, y, 0), (rx, ry, 0)))
        bouts.append(T(prisme(5, [0.018, 0.012], [0.1, 0.16]), (x, y, 0), (rx, ry, 0)))
    R.bois("Pinceaux", manches + [T(B(0.6, 0.3, 0.03, 0.01), (0.15, -0.5, 0.015), (0, 0, 8))], r, "recent", 0, 0.5)
    noir(bouts, r, "Poils")
    taches = [T(prisme(7, [rnd.uniform(0.04, 0.07)] * 2, [0.03, 0.036], rot=rnd.random()),
                (0.15 + rnd.uniform(-0.22, 0.22), -0.5 + rnd.uniform(-0.08, 0.08), 0)) for _ in range(5)]
    mat("Taches", taches[:3], r, ROUGE, clair=0.3, sombre=0.5)
    mat("Taches2", taches[3:], r, L.BLANC, clair=0.2, sombre=0.4)
    # miroir : cadre doré, coin haut droit cassé, appuyé contre le mur (penché de 12°)
    cadre = []
    lx, lz = 0.7, 1.0
    for s in (-1, 1):
        cadre.append(T(B(0.09, 0.05, lz if s < 0 else lz - 0.3, 0.015, (1, 1), True), (s * lx / 2, 0, 0)))
    cadre.append(T(B(lx + 0.09, 0.05, 0.09, 0.015), (0, 0, 0)))
    cadre.append(T(B(lx * 0.62, 0.05, 0.09, 0.015), (-lx * 0.19 - 0.02, 0, lz)))
    for p in ((-lx / 2, -0.02, lz), (-lx / 2, -0.02, 0), (lx / 2, -0.02, 0)):
        cadre.append(T(boule(0.055), p))
    cadre.append(T(boule(0.07), (-0.1, -0.02, lz + 0.07)))
    verre = L.bmesh.new()
    pts = [(-lx / 2 + 0.04, 0.04), (lx / 2 - 0.04, 0.04), (lx / 2 - 0.04, lz - 0.34), (lx / 2 - 0.25, lz - 0.04), (-lx / 2 + 0.04, lz - 0.04)]
    verre.faces.new([verre.verts.new((x, -0.01, z)) for x, z in reversed(pts)])
    L.bmesh.ops.solidify(verre, geom=list(verre.faces), thickness=0.01)
    eclats = [T(prisme(3, [0.05, 0.05], [0, 0.008], rot=rnd.random() * 3), (0.3 + rnd.uniform(-0.12, 0.12), -0.3 + rnd.uniform(-0.1, 0.1), 0))
              for _ in range(3)]
    penche = L.Matrix.Translation((0.55, 0.06, 0.02)) @ L.Matrix.Rotation(math.radians(-12), 4, 'X')
    for bms, nom, case, cl, so in ((cadre, "Cadre", L.OR, 0.2, 0.75), ([verre], "Verre", VERRE, 0.1, 0.5)):
        o = L.objet(nom, L.fusionner(*bms), r); L.plat(o)
        o.data.transform(penche)
        L.peindre(o, case, 0, 1.1, clair=cl, sombre=so)
    mat("Eclats", eclats, r, VERRE, clair=0.1, sombre=0.3)


def tete_bete(r, rnd):
    """Tête de sanglier sur une plaque de planches, accrochée au mur."""
    R.contexte([T(B(1.6, 0.3, 3.0, 0, (1, 1), True), (0, 0.18, 0))], r)
    pl = [T(R.planche(0.2, 0.8, 0.05, rnd, 0.15), (x, 0.0, 1.3 + rnd.uniform(-0.04, 0.04))) for x in (-0.2, 0, 0.2)]
    pl += [T(B(0.72, 0.05, 0.09, 0.01), (0, -0.045, z), (0, rnd.uniform(-4, 4), 0)) for z in (1.42, 1.95)]
    R.bois("Plaque", pl, r, "recent", 1.2, 2.2)
    R.clous_noirs([R.clou((x, -0.075, z)) for x in (-0.28, 0.28) for z in (1.42, 1.95)], r)
    tete = [T(boule(1, 2), (0, -0.25, 1.7), (0, 0, 0), (0.25, 0.3, 0.25)),
            T(boule(1, 1), (0, -0.5, 1.6), (18, 0, 0), (0.14, 0.24, 0.13))]
    for s in (-1, 1):
        tete.append(T(prisme(4, [0.09, 0.0], [0, 0.18], rot=O8, rx=1, ry=0.4), (s * 0.15, -0.18, 1.88), (-15, s * 35, 0)))
    crete = [T(prisme(4, [0.03, 0.0], [0, 0.09], rot=O8), (0, -0.3 + k * 0.08, 1.92 - k * 0.01), (-30, 0, 0)) for k in range(4)]
    mat("Tete", tete + crete, r, BRUN, 1.35, 2.0, 0.55, 0.95)
    mat("Groin", [T(prisme(8, [0.085, 0.085], [0, 0.04], rot=O8, ry=0.75), (0, -0.69, 1.55), (-72, 0, 0))], r, (2, 2), clair=0.3, sombre=0.7)
    defenses = [L.tube((s * 0.08, -0.6, 1.53), (s * 0.15, -0.66, 1.56), (s * 0.14, -0.64, 1.68), 0.022, 0.004, 5, 5) for s in (-1, 1)]
    mat("Defenses", defenses, r, CREME, clair=0.1, sombre=0.4)
    noir([T(boule(0.028), (s * 0.12, -0.44, 1.76)) for s in (-1, 1)] + [T(boule(0.02), (s * 0.04, -0.72, 1.56)) for s in (-1, 1)], r, "Yeux")


def peau(r, rnd):
    """Peau de bête tendue par des lacets sur un cadre de 4 bâtons liés, appuyé contre le mur."""
    R.contexte([T(B(1.8, 0.3, 3.0, 0, (1, 1), True), (0, 0.45, 0))], r)
    def penche(bm): return T(bm, (0, 0.1, 0), (-12, 0, 0))
    bat = [L.membre((s * 0.55, 0, 0), (s * 0.55 + rnd.uniform(-0.03, 0.03), 0, 1.5), 0.035, 0.03, 5) for s in (-1, 1)]
    bat += [L.membre((-0.72, -0.04, z), (0.72, -0.04, z + rnd.uniform(-0.04, 0.04)), 0.032, 0.03, 5) for z in (0.12, 1.32)]
    R.bois("Cadre", [penche(b) for b in bat], r, "recent", 0, 1.5)
    nouds = [penche(T(prisme(6, [0.05, 0.05], [-0.04, 0.04], rot=O8), (s * 0.55, -0.02, z))) for s in (-1, 1) for z in (0.12, 1.32)]
    # contour de la peau : corps, 4 pattes en pointe, tête, queue
    cz = 0.72
    bosses = [(45, 0.2), (135, 0.2), (225, 0.18), (315, 0.18), (90, 0.1), (270, 0.06)]
    bruit = [rnd.uniform(-0.04, 0.04) for _ in range(32)]
    def rayon(t):
        d = 0.36
        for a, amp in bosses:
            e = math.radians(a) - t; e = (e + math.pi) % (2 * math.pi) - math.pi
            d += amp * math.exp(-(e / 0.22) ** 2)
        return d * (1 + bruit[int(round(t / (2 * math.pi) * 32)) % 32])
    bm = L.bmesh.new()
    n = 32
    c = bm.verts.new((0, -0.06, cz))
    bord = [bm.verts.new((math.cos(2 * math.pi * k / n) * rayon(2 * math.pi * k / n) * 0.95, -0.07,
                          cz + math.sin(2 * math.pi * k / n) * rayon(2 * math.pi * k / n))) for k in range(n)]
    for k in range(n): bm.faces.new((c, bord[(k + 1) % n], bord[k]))
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.012)
    mat("Peau", [penche(bm)], r, PAILLE, 0, 1.5, 0.35, 0.75)
    lacets = []
    for t, cible in ((45, (0.55, 1.32)), (135, (-0.55, 1.32)), (225, (-0.55, 0.12)), (315, (0.55, 0.12)),
                     (90, (0, 1.32)), (270, (0, 0.12)), (0, (0.55, cz)), (180, (-0.55, cz))):
        a = math.radians(t); d = rayon(a)
        p = Vector((math.cos(a) * d * 0.95, -0.075, cz + math.sin(a) * d))
        lacets.append(penche(L.membre(p, Vector((cible[0], -0.045, cible[1])), 0.01, 0.01, 4)))
    R.corde(lacets + nouds, r)
    mat("Taches", [penche(T(prisme(7, [rnd.uniform(0.05, 0.09)] * 2, [0.08, 0.09], rot=rnd.random()),
                            (rnd.uniform(-0.2, 0.2), 0, cz + rnd.uniform(-0.2, 0.25)), (90, 0, 0))) for _ in range(3)],
        r, BRUN, clair=0.6, sombre=0.9)


def crane(pos, lacet, cornes=False):
    """Crâne de bête (museau vers -y, tourné de lacet degrés) : (os, creux)."""
    o = [L.sphere(0.11, 8, 6, 1, 1.15, 0.85), T(B(0.11, 0.17, 0.08, 0.02, (0.8, 0.8)), (0, -0.15, -0.035))]
    for s in (-1, 1):
        o.append(T(prisme(4, [0.014, 0.0], [0, -0.05], rot=O8), (s * 0.04, -0.21, -0.07)))
        if cornes: o.append(L.tube((s * 0.07, 0.0, 0.07), (s * 0.25, 0.08, 0.12), (s * 0.2, -0.08, 0.2), 0.03, 0.006, 5, 5))
    c = [T(boule(0.032), (s * 0.05, -0.1, 0.02)) for s in (-1, 1)] + [T(boule(0.018), (s * 0.025, -0.235, -0.02)) for s in (-1, 1)]
    return [T(b, pos, (0, 0, lacet)) for b in o], [T(b, pos, (0, 0, lacet)) for b in c]


def pique_cranes(r, rnd):
    """Pique plantée dans un tas de pierres, 3 crânes enfilés, ruban rouge."""
    bois = [L.membre((0, 0, -0.05), (0.04, 0.03, 2.25), 0.045, 0.032, 6)]
    bois += [T(B(0.32, 0.04, 0.04, 0.006), (z * 0.017, z * 0.013, z), (0, 0, rnd.uniform(-30, 30))) for z in (1.2, 1.66)]
    R.bois("Pique", bois, r, "recent", 0, 2.3)
    os_, creux = [], []
    for z, a, c in ((1.3, -15, False), (1.76, 20, True), (2.2, -5, False)):
        o, k = crane((z * 0.017, z * 0.013, z), a, c); os_ += o; creux += k
    mat("Cranes", os_, r, CREME, 1.1, 2.4, 0.15, 0.6)
    noir(creux, r, "Orbites")
    R.pierre(R.cailloux(7, ((-0.25, 0.25), (-0.25, 0.25)), rnd, 0, (0.08, 0.15)), r, 0, 0.2)
    rub = tissu(0.07, 0.55, rnd, 0.03, 0.06, 2, 5, 0.008)
    mat("Ruban", [T(rub, (0.08, -0.01, 1.98), (0, 0, 30)), T(prisme(6, [0.05, 0.05], [1.95, 2.01], rot=O8), (0.034, 0.026, 0))],
        r, ROUGE, clair=0.3, sombre=0.8)


# ---------- sièges du conseil (un par chef, dos au mur en +y) ----------

def base_siege(rnd):
    pl = [T(B(0.92, 0.13, 0.05, 0.008), (0, -0.25 + k * 0.125, 0.45), (0, rnd.uniform(-2, 2), rnd.uniform(-2, 2))) for k in range(5)]
    pl += [T(R.poteau(0.45, 0.08, rnd), (x, y, 0)) for x in (-0.4, 0.4) for y in (-0.27, 0.27)]
    for s in (-1, 1):
        pl.append(T(B(0.09, 0.65, 0.06, 0.01), (s * 0.46, 0.0, 0.74), (0, 0, s * 2)))
        pl.append(T(R.poteau(0.27, 0.07, rnd), (s * 0.46, -0.27, 0.47)))
        pl.append(T(B(0.06, 0.6, 0.08, 0.008), (s * 0.4, 0, 0.12)))
    return pl


def siege_ferraille(r, rnd):
    """Chef de guerre : dossier de planches blindé de plaques rivetées, hérissé de pointes."""
    pl = base_siege(rnd)
    xs = [-0.36, -0.18, 0, 0.18, 0.36]
    hs = [1.05, 1.2, 1.35, 1.2, 1.05]
    pl += [T(R.planche(0.17, h, 0.05, rnd, 0.0), (x, 0.31, 0.45)) for x, h in zip(xs, hs)]
    pl += [T(B(0.98, 0.06, 0.1, 0.01), (0, 0.27, z), (0, rnd.uniform(-3, 3), 0)) for z in (0.75, 1.3)]
    R.bois("Bois", pl, r, "recent", 0, 1.9)
    fe = [T(B(0.3, 0.02, 0.32, 0.006), (-0.17, 0.235, 1.02), (0, 8, 0)), T(B(0.26, 0.02, 0.28, 0.006), (0.2, 0.235, 0.98), (0, -6, 0)),
          T(B(0.22, 0.02, 0.2, 0.006), (0.02, 0.275, 1.6), (0, 4, 0)), T(B(0.16, 0.7, 0.025, 0.006), (-0.46, 0, 0.785))]
    fe += [T(prisme(4, [0.035, 0.0], [0, 0.22], rot=O8), (x, 0.31, 0.45 + h - 0.02)) for x, h in zip(xs, hs)]
    fe += [T(prisme(4, [0.03, 0.0], [0, 0.14], rot=O8), (s * 0.46, -0.27, 0.77)) for s in (-1, 1)]
    R.fer(fe, r)
    R.clous_noirs([R.clou((x, 0.22, z)) for x, z in ((-0.29, 0.9), (-0.05, 1.14), (0.31, 0.86), (0.09, 1.1))]
                  + [R.clou((x, 0.26, 1.6)) for x in (-0.07, 0.11)], r)


def siege_fioles(r, rnd):
    """Chef alchimiste : étagères de fioles en guise de dossier, coussin violet, bocal posé sur l'accoudoir."""
    pl = base_siege(rnd)
    pl += [T(R.poteau(1.65, 0.08, rnd), (s * 0.44, 0.3, 0)) for s in (-1, 1)]
    pl += [T(R.planche(0.29, 1.15, 0.03, rnd, 0.1), (x, 0.36, 0.5)) for x in (-0.29, 0, 0.29)]
    etag = (0.95, 1.25, 1.55)
    pl += [T(B(0.96, 0.18, 0.03, 0.006), (0, 0.27, z)) for z in etag]
    R.bois("Bois", pl, r, "recent", 0, 1.8)
    verres = {VERT: [], VIOLET: [], CYAN: []}
    bouchons = []
    for z in etag:
        x = -0.38
        while x < 0.38:
            h = rnd.uniform(0.11, 0.2)
            y = 0.27 + rnd.uniform(-0.03, 0.03)
            verres[rnd.choice(list(verres))].append(T(bouteille(rnd, h), (x, y, z + 0.015)))
            bouchons.append(T(prisme(6, [0.016, 0.018], [h * 0.98, h * 1.1]), (x, y, z + 0.015)))
            x += rnd.uniform(0.13, 0.19)
    for c, bms in verres.items():
        if bms: mat("Fioles", bms, r, c, 0.9, 1.8, 0.1, 0.6)
    R.bois("Bouchons", bouchons, r, "recent", 0.9, 1.8)
    mat("Coussin", [T(bosseler(boule(1, 1), rnd, 0.08), (0, -0.02, 0.5), (0, 0, 0), (0.4, 0.3, 0.07))], r, VIOLET, clair=0.3, sombre=0.8)
    bocal = L.tour([(0.07, 0), (0.08, 0.04), (0.08, 0.15), (0.05, 0.18), (0.05, 0.2), (0, 0.2)], 8)
    mat("Bocal", [T(bocal, (0.46, 0.1, 0.77))], r, VERT, 0.75, 1.0, 0.1, 0.5)


def siege_pierre(r, rnd):
    """Chef des carriers : gros blocs de pierre empilés, peau jetée dessus, runes gravées."""
    pi = [T(B(1.0, 0.7, 0.45, 0.03, (0.95, 0.95), True), (0, 0, 0)),
          T(B(1.15, 0.32, 1.5, 0.04, (0.85, 1), True), (0, 0.36, 0), (0, 0, rnd.uniform(-2, 2))),
          T(B(0.62, 0.3, 0.26, 0.03, (0.8, 0.9), True), (0.04, 0.36, 1.5), (0, 6, 0))]
    pi += [T(B(0.26, 0.66, 0.64, 0.03, (0.88, 0.9), True), (s * 0.62, -0.02, 0), (0, 0, s * 3)) for s in (-1, 1)]
    pi = [secouer(b, rnd, 0.015) for b in pi]
    pi += R.cailloux(4, ((-0.8, 0.8), (-0.55, -0.4)), rnd, 0, (0.05, 0.1))
    R.pierre(pi, r, 0, 1.8)
    noir(R.runes((0, 0.195, 1.35), (1, 0, 0), (0, 0, 1), (0, -1, 0), 0.12, 3, rnd), r, "Runes")
    # peau : du haut du dossier jusqu'au bord du siège, puis retombe devant
    c = tissu(0.78, 1.46, rnd, 0.0, 0.0, 6, 12, 0.02)
    for v in c.verts:
        d, e = -v.co.z, v.co.y
        if d < 0.73: p = Vector((v.co.x, 0.17 - e, 1.2 - d))
        elif d < 1.29: p = Vector((v.co.x, 0.17 - (d - 0.73), 0.48 + e))
        else: p = Vector((v.co.x, -0.39 - e, 0.48 - (d - 1.29)))
        p.z += 0.01 * math.sin(v.co.x * 13)
        v.co = p
    mat("Peau", [c], r, BRUN, 0.3, 1.25, 0.45, 0.9)


def siege_piques(r, rnd):
    """Chef des chasseurs : dossier en éventail de lances liées, bouclier rond appuyé sur le côté."""
    pl = base_siege(rnd)
    fe = []
    centre = Vector((0, 0.3, 0.35))
    for k in range(7):
        a = math.radians(-48 + k * 16 + rnd.uniform(-3, 3))
        d = Vector((math.sin(a), rnd.uniform(-0.04, 0.02), math.cos(a))).normalized()
        bout = centre + d * (1.45 - abs(k - 3) * 0.06)
        pl.append(L.membre(centre, bout, 0.022, 0.02, 5))
        fe.append(L.membre(bout - d * 0.02, bout + d * 0.17, 0.045, 0.0, 4))
    pl.append(T(B(1.05, 0.05, 0.09, 0.01), (0, 0.27, 1.1), (0, rnd.uniform(-3, 3), 0)))
    R.bois("Bois", pl, r, "recent", 0, 1.9)
    R.fer(fe, r)
    R.corde([T(L.tore(0.08, 0.025, 8, 4), (0, 0.3, 0.5), (90, 0, 0))] + [T(B(0.06, 0.07, 0.11), (x, 0.27, 1.1)) for x in (-0.3, 0, 0.3)], r)
    R.bois("Bouclier", [T(prisme(10, [0.3, 0.3, 0.27], [0, 0.03, 0.05], rot=O8), (0.58, -0.05, 0.3), (0, 80, 0))], r, "recent", 0, 0.65)
    mat("Umbo", [T(boule(0.07), (0.63, -0.05, 0.31), (0, 0, 0), (0.5, 1, 1))], r, R.ROUILLE, clair=0.5, sombre=0.9)


def trou_souris(r, rnd):
    """Trou des rats au pied d'un mur : arche de pierre cassée (2 claveaux tombés), gravats, fond noir."""
    R.contexte([T(B(2.6, 0.3, 2.2, 0, (1, 1), True), (0, 0.16, 0))], r)
    w, hd = 0.48, 0.32                         # demi-largeur, hauteur des montants
    fond = L.bmesh.new()
    pts = [(-w, 0.0), (w, 0.0)] + [(w * math.cos(math.pi * k / 10), hd + w * math.sin(math.pi * k / 10)) for k in range(11)]
    fond.faces.new([fond.verts.new((x, -0.012, z)) for x, z in pts])
    L.bmesh.ops.recalc_face_normals(fond, faces=fond.faces)
    for f in fond.faces:
        if f.normal.y > 0: f.normal_flip()
    R.trou_noir([fond], r)
    pi = []
    for s in (-1, 1):
        for z in (0.09, 0.25):
            pi.append(T(B(0.2, 0.2, 0.15, 0.02), (s * (w + 0.1), -0.07, z), (0, rnd.uniform(-5, 5), rnd.uniform(-5, 5))))
    for k in range(9):
        if k in (6, 7): continue                                            # claveaux tombés
        a = math.pi * (k + 0.5) / 9
        p = (math.cos(a) * (w + 0.1), -0.07, hd + math.sin(a) * (w + 0.1))
        pi.append(T(B(0.2, 0.2, 0.17, 0.02, (1.15, 1)), p, (0, 90 - math.degrees(a) + rnd.uniform(-6, 6), 0)))
    pi.append(T(B(0.2, 0.2, 0.17, 0.02), (-0.75, -0.35, 0.1), (12, 20, 35)))
    pi.append(T(B(0.15, 0.17, 0.12, 0.02), (-0.5, -0.55, 0.07), (0, -10, 70)))
    pi = [secouer(b, rnd, 0.012) for b in pi]
    pi += R.cailloux(9, ((-0.9, 0.7), (-0.6, -0.15)), rnd, 0, (0.03, 0.08))
    R.pierre(pi, r, 0, 1.0)
    os_ = [T(B(0.05, 0.04, 0.03, 0.01), (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.5, -0.2), 0.012), (0, 0, rnd.uniform(0, 90))) for _ in range(5)]
    mat("Os", os_, r, CREME, clair=0.2, sombre=0.6)


# ---------- cuisine et lumières ----------
BOUILLON = (5, 3)
_lueur = None


def lueur(o, force=1.5):
    """Émission = couleur de palette (matériau « lueur », comme les champignons)."""
    global _lueur
    if _lueur is None:
        _lueur = L.materiau().copy(); _lueur.name = "lueur"
        nt = _lueur.node_tree
        b = nt.nodes["Principled BSDF"]
        img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
        nt.links.new(img.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = force
    o.data.materials.clear(); o.data.materials.append(_lueur)
    return o


def marmite():
    """Chaudron en fonte posé sur z=0 (sans pieds), bouillon à 0,36 m."""
    prof = [(0.0, 0.0), (0.2, 0.0), (0.31, 0.07), (0.36, 0.2), (0.34, 0.36), (0.3, 0.43), (0.34, 0.46), (0.33, 0.49),
            (0.27, 0.47), (0.27, 0.4), (0.0, 0.36)]
    m = [L.tour(prof, 14)]
    for s in (-1, 1): m.append(T(L.tore(0.06, 0.015, 8, 4), (s * 0.36, 0, 0.4), (90, 0, 90)))
    return m


def bouts(rnd, centre, n, rayon, z):
    """Morceaux qui flottent : os, carottes, champignons."""
    out = {CREME: [], TERRE_CUITE: [], BRUN: []}
    for k in range(n):
        a = rnd.random() * 6.28; d = rnd.uniform(0, rayon)
        p = (centre[0] + math.cos(a) * d, centre[1] + math.sin(a) * d, z)
        c = rnd.choice(list(out))
        out[c].append(T(B(0.06, 0.035, 0.035, 0.008) if c != BRUN else prisme(6, [0.035, 0.0], [0, 0.03]), p, (0, 0, rnd.uniform(0, 180))))
    return out


def foyer(r, rnd, eteint=False):
    pl = [T(R.poutre(0.75, 0.09, rnd), (0, 0, 0.05), (0, 0, a + rnd.uniform(-10, 10))) for a in (0, 60, 120)]
    R.bois("Buches", pl, r, "ancien", 0, 0.15)
    R.pierre(R.cailloux(9, ((-0.5, 0.5), (-0.5, 0.5)), rnd, 0, (0.07, 0.12))[:0] +
             [T(boule(rnd.uniform(0.08, 0.12)), (math.cos(k * 0.7) * 0.5, math.sin(k * 0.7) * 0.5, 0.03), (0, 0, 0), (1.2, 1, 0.6)) for k in range(9)], r, 0, 0.15)
    braises = [T(boule(rnd.uniform(0.03, 0.05)), (rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), 0.03)) for _ in range(8)]
    if eteint: mat("Cendres", braises, r, L.PIERRE_SOMBRE, clair=0.4, sombre=0.8)
    else: lueur(mat("Braises", braises, r, L.FEU, clair=0.3, sombre=0.9))


def chaudron(r, rnd):
    """Chaudron de fonte sur trois pieds au-dessus des braises, bouillon verdâtre, louche."""
    foyer(r, rnd)
    z0 = 0.2
    m = [T(b, (0, 0, z0)) for b in marmite()]
    m += [L.membre((math.cos(a) * 0.22, math.sin(a) * 0.22, z0 + 0.05), (math.cos(a) * 0.3, math.sin(a) * 0.3, 0), 0.03, 0.025, 5)
          for a in (0.5, 2.6, 4.7)]
    fonte(m, r, rnd, "Chaudron")
    mat("Bouillon", [T(prisme(14, [0.275, 0.275], [0.38, 0.385]), (0, 0, z0))], r, BOUILLON, clair=0.55, sombre=0.85)
    for c, bms in bouts(rnd, (0, 0), 6, 0.18, z0 + 0.375).items():
        if bms: mat("Morceaux", bms, r, c, clair=0.2, sombre=0.6)
    R.bois("Louche", [L.membre((0.1, 0.05, z0 + 0.3), (0.42, 0.2, z0 + 0.75), 0.02, 0.018, 5)], r, "recent", 0, 1)


def chaudron_renverse(r, rnd):
    """Le même chaudron renversé sur le flanc, ouverture vers la caméra, bûches dispersées, braises éteintes."""
    foyer(r, rnd, True)
    m = [T(b, (0.75, 0.3, 0.36), (95, 0, 25)) for b in marmite()]
    m += [T(L.membre((math.cos(a) * 0.22, math.sin(a) * 0.22, 0.0), (math.cos(a) * 0.3, math.sin(a) * 0.3, -0.2), 0.03, 0.025, 5),
            (0.75, 0.3, 0.36), (95, 0, 25)) for a in (0.5, 2.6, 4.7)]
    fonte(m, r, rnd, "Chaudron")
    R.bois("Louche", [L.membre((-0.7, -0.2, 0.02), (-0.25, -0.45, 0.03), 0.02, 0.018, 5)], r, "recent", 0, 1)


def flaque(r, rnd):
    """Bouillon renversé au sol (cosmétique), avec des morceaux."""
    bm = L.bmesh.new()
    n = 20
    c = bm.verts.new((0, 0, 0.012))
    bord = []
    for k in range(n):
        a = 2 * math.pi * k / n
        d = 0.6 + 0.18 * math.sin(a * 3 + 1) + rnd.uniform(-0.08, 0.08)
        bord.append(bm.verts.new((math.cos(a) * d * 1.3, math.sin(a) * d * 0.9, 0.006)))
    for k in range(n): bm.faces.new((c, bord[k], bord[(k + 1) % n]))
    gouttes = [T(prisme(6, [rnd.uniform(0.04, 0.08)] * 2, [0.0, 0.008], rot=rnd.random()), (math.cos(a) * rnd.uniform(0.9, 1.1), math.sin(a) * rnd.uniform(0.65, 0.8), 0)) for a in [rnd.random() * 6.28 for _ in range(6)]]
    mat("Bouillon", [bm] + gouttes, r, BOUILLON, clair=0.75, sombre=0.95)
    for col, bms in bouts(rnd, (0, 0), 9, 0.6, 0.0).items():
        if bms: mat("Morceaux", bms, r, col, clair=0.2, sombre=0.6)


def lanterne(pos):
    """Lanterne médiévale : socle rond, corps à 8 pans de corne lumineuse tenus par des bandes de fer,
    toit conique ajouré à pointe, grand anneau de portage. pos = bas ; haut de l'anneau à 0,62 m."""
    fe = [prisme(8, [0.13, 0.14, 0.12], [0, 0.03, 0.05], rot=O8),                                  # socle
          prisme(8, [0.125, 0.125], [0.27, 0.3], rot=O8),                                          # cerclage du haut
          prisme(8, [0.13, 0.045, 0.035, 0.0], [0.3, 0.45, 0.47, 0.53], rot=O8),                   # toit conique
          T(L.tore(0.07, 0.013, 10, 4), (0, 0, 0.58), (90, 0, 0))]                                 # anneau
    for k in range(8):
        a = O8 + k * math.pi / 4
        fe.append(T(B(0.03, 0.018, 0.25), (math.cos(a) * 0.112, math.sin(a) * 0.112, 0.165), (0, 0, math.degrees(a) + 90)))
    for k in range(8):                                                                           # trous du toit
        a = k * math.pi / 4
        fe.append(T(B(0.025, 0.01, 0.025), (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.36), (0, -40, math.degrees(a))))
    vitres = [prisme(8, [0.105, 0.105], [0.05, 0.27], rot=O8)]
    return [T(b, pos) for b in fe], [T(b, pos) for b in vitres]


def lanterne_murale(r, rnd):
    """Lanterne pendue au bout d'une potence de bois (planche murale, bras, jambe de force, crochet de fer)."""
    R.contexte([T(B(1.2, 0.3, 3.0, 0, (1, 1), True), (0, 0.6, 0))], r)
    pl = [T(R.planche(0.18, 0.95, 0.05, rnd, 0.1), (0, 0.43, 1.6)),
          T(B(0.08, 0.6, 0.09, 0.012), (0, 0.13, 2.4), (rnd.uniform(-2, 2), 0, 0)),
          L.membre((0, 0.4, 1.75), (0, 0.05, 2.36), 0.03, 0.03, 4)]
    R.bois("Potence", pl, r, "recent", 1.5, 2.6)
    R.clous_noirs([R.clou((x, 0.4, z)) for x, z in ((0.0, 1.72), (0.0, 2.45))], r)
    fe, vi = lanterne((0, -0.08, 1.7))
    fe += [L.tube((0, -0.08, 2.44), (0, -0.08, 2.3), (0.0, -0.06, 2.31), 0.012, 0.012, 6, 6),
           T(L.tore(0.025, 0.008, 8, 4), (0, -0.08, 2.35), (0, 90, 0))]
    fonte(fe, r, rnd, "Fer")
    lueur(mat("Vitres", vi, r, L.FEU, 1.75, 1.97, 0.0, 0.6))


def lanterne_posee(r, rnd):
    """La même lanterne posée (sur un meuble ou au sol), bas en z = 0."""
    fe, vi = lanterne((0, 0, 0))
    fonte(fe, r, rnd, "Fer")
    lueur(mat("Vitres", vi, r, L.FEU, 0.05, 0.27, 0.0, 0.6))


CUISINE = {
    "chaudron": chaudron,
    "chaudron_renverse": chaudron_renverse,
    "flaque_bouillon": flaque,
    "lanterne_murale": lanterne_murale,
    "lanterne_posee": lanterne_posee,
}


MODELES = {
    "paillasse": paillasse,
    "piege": piege,
    "piege_ferme": lambda r, g: piege(r, g, True),       # aperçu seulement : la fermeture est une animation de « piege »
    "linge": linge,
    "linge_dechire": lambda r, g: linge(r, g, True),
    "peinture": peinture,
    "tete_bete": tete_bete,
    "peau": peau,
    "pique_cranes": pique_cranes,
    "siege_ferraille": siege_ferraille,
    "siege_fioles": siege_fioles,
    "siege_pierre": siege_pierre,
    "siege_piques": siege_piques,
    "trou_souris": trou_souris,
    **CUISINE,
}


def exporter_piege(chemin):
    """Scène tournée de 180° autour de z (modèle vers +z dans Unity), puis l'animation de fermeture, exportée
    comme une prise « Fermeture » (rotation des deux pivots)."""
    bpy = L.bpy
    Rz = L.Matrix.Rotation(math.pi, 4, 'Z')
    for o in bpy.context.scene.objects: o.location = (-o.location.x, -o.location.y, o.location.z)
    for me in {o.data for o in bpy.context.scene.objects if o.type == 'MESH'}: me.transform(Rz)
    animer_piege(-1)
    bpy.context.scene.name = "Fermeture"
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type in ('MESH', 'EMPTY'): o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Y', axis_up='Z',
                             mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=True,
                             bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')


def planche(chemin, taille=450, cols=5):
    """Chaque modèle de la grille rendu seul, cadré sur lui (mur de contexte compris), puis collé en planche."""
    bpy = L.bpy
    racines = [o for o in bpy.context.scene.objects if o.type == 'EMPTY' and o.parent is None]
    fich = []
    for i, rac in enumerate(racines):
        a_moi = set(rac.children_recursive)
        for o in bpy.context.scene.objects:
            if o.type == 'MESH': o.hide_render = o not in a_moi
        obs = [o for o in a_moi if o.type == 'MESH' and o not in R.CONTEXTE]
        pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
        mn = Vector([min(p[k] for p in pts) for k in range(3)]); mx = Vector([max(p[k] for p in pts) for k in range(3)])
        for o in [o for o in bpy.context.scene.objects if o.type == 'CAMERA']: bpy.data.objects.remove(o)
        p = chemin.replace(".png", "_%02d.png" % i)
        L.apercu(p, taille=taille, yaw=45, pitch=40, cadre=((mn + mx) / 2, max(0.6, (mx - mn).length / 2 * 1.05)))
        fich.append(p)
    lignes = (len(fich) + cols - 1) // cols
    out = bpy.data.images.new("planche", taille * cols, taille * lignes)
    px = [0.25] * (taille * cols * taille * lignes * 4)
    for i, p in enumerate(fich):
        src = list(bpy.data.images.load(p).pixels)
        cx, cy = i % cols, lignes - 1 - i // cols
        for yy in range(taille):
            a = yy * taille * 4
            b = ((cy * taille + yy) * taille * cols + cx * taille) * 4
            px[b:b + taille * 4] = src[a:a + taille * 4]
    out.pixels = px
    out.filepath_raw = chemin; out.file_format = 'PNG'; out.save()
    for p in fich: os.remove(p)


def principal():
    L.reset()
    if NOM in ("tout", "cuisine"):
        liste = MODELES if NOM == "tout" else CUISINE
        cols = 4
        for i, n in enumerate(liste):
            r = L.vide(R.nom_objet(n), ((i % cols) * 6.0, -(i // cols) * 6.0, 0))
            liste[n](r, random.Random(i + 7))
    else:
        r = L.vide(R.nom_objet(NOM))
        MODELES[NOM](r, random.Random(list(MODELES).index(NOM) + 7))
    L.bpy.context.view_layer.update()
    print("TRIANGLES", L.triangles())
    if SORTIE:
        if NOM in ("tout", "cuisine"): planche(SORTIE)
        else: L.apercu(SORTIE, taille=500, vues=2, yaw=45, pitch=40, marge=1.0)
    if BLEND:
        if NOM == "piege": animer_piege(1)
        L.sauver_blend(BLEND)
    if FBX:
        for o in R.CONTEXTE: L.bpy.data.objects.remove(o)
        if NOM == "piege": exporter_piege(FBX)
        else:
            R.cuire_rotations()
            L.exporter(FBX)


principal()
