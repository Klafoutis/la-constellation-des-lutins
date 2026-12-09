# Réparations de fortune des gobelins (étage 2) : planches, étais, portiques, portes, palissades.
# Deux âges d'un même bois (case BOIS_GOB de la palette, miel clair en haut, brun verni en bas) :
#   récent : planches fines, brutes, claires et mates, clous neufs, cordes ;
#   ancien : pièces épaisses et imposantes, foncées, arêtes polies plus claires, fer rouillé, runes gobelines taillées.
# Usage : blender -b --factory-startup -P etage2_reparations.py -- <nom|tout> apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0] if args else "tout"
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
BLEND = next((a for a in args if a.endswith(".blend")), None)

BOIS_GOB = (7, 3)
ROUILLE = (2, 0)
O8 = math.pi / 8
# plages du dégradé (0 = haut clair, 1 = bas sombre) : deux âges proches qui se touchent
RECENT = (0.18, 0.5)
ANCIEN = (0.52, 0.9)


# ---------- pièces de bois ----------

def planche(larg, haut, ep, rnd, biais=0.1, casse=0.0):
    """Planche debout (largeur x, épaisseur y, hauteur z, pied en z=0), bout supérieur coupé de biais,
    éventuellement cassé en dents (casse = profondeur max)."""
    bm = B(larg, ep, haut, min(0.012, ep * 0.25), (1, 1), True)
    pente = rnd.uniform(-biais, biais)
    for v in bm.verts:
        if v.co.z > haut * 0.5:
            v.co.z += pente * v.co.x / max(larg, 1e-3) * 2
            if casse: v.co.z -= casse * (0.5 + 0.5 * math.sin(v.co.x * 37 + rnd.random() * 6))
    return bm


def poutre(longueur, cote, rnd, gauche=0.015):
    """Poutre couchée le long de x, centrée, section cote x cote, légèrement tordue (bois mal équarri)."""
    bm = B(longueur, cote, cote, min(0.03, cote * 0.12))
    for v in bm.verts:
        t = v.co.x / longueur
        v.co.y += gauche * math.sin(t * 3.1 + rnd.random())
        v.co.z += gauche * 0.6 * math.cos(t * 2.3)
    return bm


def poteau(haut, cote, rnd):
    """Poteau debout (pied en z=0)."""
    bm = B(cote, cote, haut, min(0.03, cote * 0.12), (rnd.uniform(0.92, 1), rnd.uniform(0.92, 1)), True)
    return bm


def clou(pos, neuf=True):
    return T(B(0.05 if neuf else 0.07, 0.03, 0.05 if neuf else 0.07, 0.008), pos)


# runes : segments dans un carré unité (u, v), centrés en 0
RUNES = [
    [((-0.5, -0.5), (0, 0.5)), ((0, 0.5), (0.5, -0.5)), ((-0.25, -0.05), (0.25, -0.05))],           # pointe de lance
    [((0, -0.5), (0, 0.5)), ((0, 0.1), (-0.45, 0.5)), ((0, 0.1), (0.45, 0.5))],                      # fourche
    [((-0.5, 0.3), (-0.2, -0.3)), ((-0.2, -0.3), (0.1, 0.3)), ((0.1, 0.3), (0.45, -0.3))],           # crocs
    [((-0.45, -0.4), (0.45, -0.4)), ((-0.45, -0.4), (0, 0.45)), ((0, 0.45), (0.45, -0.4)),
     ((0, -0.05), (0, -0.1))],                                                                        # œil
    [((-0.4, 0.5), (0.4, -0.5)), ((-0.4, -0.5), (0.4, 0.5)), ((-0.45, 0), (0.45, 0))],              # étoile brisée
    [((0, -0.5), (0, 0.5)), ((0, 0.5), (0.4, 0.2)), ((0, 0.0), (0.4, -0.3)), ((-0.35, 0.3), (0, 0.5))],  # crochet
]


def runes(origine, axe_u, axe_v, normale, taille, nombre, rnd, pas=None):
    """Runes gravées : traits sombres de 3 cm posés sur une face, alignés le long de axe_u."""
    from mathutils import Vector, Matrix
    o, u, v, n = Vector(origine), Vector(axe_u).normalized(), Vector(axe_v).normalized(), Vector(normale).normalized()
    pas = pas or taille * 1.5
    bms = []
    for i in range(nombre):
        glyphe = RUNES[rnd.randrange(len(RUNES))]
        c = o + u * (i - (nombre - 1) / 2) * pas
        for (a, b) in glyphe:
            pa = c + u * a[0] * taille + v * a[1] * taille
            pb = c + u * b[0] * taille + v * b[1] * taille
            d = pb - pa
            lg = max(d.length, 0.03)
            m = B(lg + 0.02, 0.028, 0.012)          # trait : long x, large y, profondeur z (selon la normale)
            ex = d.normalized() if d.length > 1e-4 else u
            ey = n.cross(ex).normalized()
            rot = Matrix((ex, ey, n)).transposed().to_4x4()
            L.bmesh.ops.transform(m, matrix=Matrix.Translation((pa + pb) / 2 + n * 0.004) @ rot, verts=m.verts)
            bms.append(m)
    return bms


def bois(nom, bms, parent, age, h0, h1):
    """Peint un groupe de pièces dans la plage de son âge ; l'ancien a ses arêtes (chanfreins) polies plus claires."""
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    clair, sombre = RECENT if age == "recent" else ANCIEN
    L.peindre(o, BOIS_GOB, h0, h1, clair=clair, sombre=sombre)
    if age == "ancien":
        def arete(p, ob):
            n = p.normal
            return max(abs(n.x), abs(n.y), abs(n.z)) < 0.93
        L.peindre_faces(o, arete, BOIS_GOB, h0, h1, clair=0.3, sombre=0.62)
    return o


def gravures(bms, parent, h0, h1):
    if not bms: return
    o = L.objet("Runes", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, BOIS_GOB, h0, h1, clair=0.97, sombre=1.0)


def fer(bms, parent, nom="Fer"):
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, ROUILLE, clair=0.55, sombre=0.95)


def clous_noirs(bms, parent):
    o = L.objet("Clous", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, L.NOIR, clair=0.2, sombre=0.5)


def corde(bms, parent):
    o = L.objet("Corde", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, (1, 1), clair=0.35, sombre=0.75)


def pierre(bms, parent, h0=0, h1=1):
    o = L.objet("Pierre", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, L.PIERRE, h0, h1, clair=0.2, sombre=0.8)


def trou_noir(bms, parent):
    o = L.objet("Trou", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, L.NOIR, clair=0.9, sombre=0.95)


def cailloux(n, zone, rnd, z=0.0, r=(0.08, 0.16)):
    out = []
    for i in range(n):
        b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=1, radius=rnd.uniform(*r))
        out.append(T(b, (rnd.uniform(*zone[0]), rnd.uniform(*zone[1]), z), (rnd.uniform(0, 40), 0, rnd.uniform(0, 90)), (1.2, 1, 0.55)))
    return out


def lien(centre, rayon, hauteur=0.08, n=8):
    """Cerclage (corde ou fer) autour d'un poteau vertical."""
    return T(prisme(n, [rayon, rayon], [0, hauteur], rot=O8), centre)


CONTEXTE = []
def contexte(bms, parent):
    """Pierre de l'étage 1 autour du modèle, pour l'aperçu seulement (retirée avant l'export)."""
    o = L.objet("Contexte", L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, L.PIERRE_SOMBRE, 0, 3, clair=0.1, sombre=0.7)
    CONTEXTE.append(o)
    return o


# ---------- modèles ----------
# Repère : la caméra du jeu est en -x -y ; les pièces adossées à un mur ont le mur en +y et la face vers -y.

def breche(r, grande, rnd):
    """Brèche d'un mur de pierre colmatée de planches récentes clouées en travers (posée contre la face du mur)."""
    lx, hz = (2.4, 2.5) if grande else (1.3, 1.2)
    z0 = 0.0 if grande else 0.6
    trou_noir([T(B(lx * 0.8, 0.02, hz * 0.8), (0, 0.06, z0 + hz / 2))], r)
    pl, cl = [], []
    x = -lx / 2
    while x < lx / 2 - 0.05:
        w = rnd.uniform(0.18, 0.26)
        h = hz * rnd.uniform(0.85, 1.05)
        p = planche(w - 0.02, h, 0.04, rnd, 0.12, casse=0.04 if rnd.random() < 0.3 else 0)
        pl.append(T(p, (x + w / 2, 0, z0 + rnd.uniform(-0.04, 0.06)), (0, rnd.uniform(-4, 4), 0)))
        x += w + rnd.uniform(0.0, 0.07)
    trav = []
    for z in ([0.25, hz - 0.3] if grande else [0.2, hz - 0.25]):
        trav.append(T(B(lx + 0.25, 0.05, 0.16, 0.01), (0, -0.045, z0 + z), (0, rnd.uniform(-5, 5), 0)))
    trav.append(T(B(math.hypot(lx, hz) * 0.95, 0.05, 0.15, 0.01), (0, -0.09, z0 + hz / 2), (0, -math.degrees(math.atan2(hz, lx)), 0)))
    for z in ([0.25, hz - 0.3] if grande else [0.2, hz - 0.25]):
        for k in range(int(lx / 0.32)):
            cl.append(clou((-lx / 2 + 0.16 + k * 0.32, -0.075, z0 + z)))
    bois("Planches", pl + trav, r, "recent", 0, z0 + hz)
    clous_noirs(cl, r)
    ox, oz0, oz1, W = lx * 0.8, z0 + hz * 0.1, z0 + hz * 0.9, lx + 1.6
    contexte([T(B((W - ox) / 2, 0.3, 3.0, 0, (1, 1), True), (s * (ox + W) / 4, 0.25, 0)) for s in (-1, 1)]
             + [T(B(ox, 0.3, oz0, 0, (1, 1), True), (0, 0.25, 0)), T(B(ox, 0.3, 3.0 - oz1, 0, (1, 1), True), (0, 0.25, oz1))], r)
    # bords de pierre cassée autour de la brèche
    eclats = cailloux(5 if grande else 3, ((-lx / 2, lx / 2), (-0.35, -0.1)), rnd)
    for k in range(10 if grande else 6):                     # moellons cassés qui débordent du bord de la brèche
        t = k / (10 if grande else 6) * 2 * math.pi
        eclats.append(T(B(rnd.uniform(0.25, 0.4), 0.12, rnd.uniform(0.15, 0.25), 0.02), (math.cos(t) * lx * 0.42, 0.02, z0 + hz / 2 + math.sin(t) * hz * 0.42), (rnd.uniform(-8, 8), rnd.uniform(-20, 20), 0)))
    pierre(eclats, r, 0, 3)


def etai(r, age, rnd):
    """Étai oblique contre un mur fissuré : semelle plaquée au mur, poteau incliné, cale et pierre au pied."""
    ancien = age == "ancien"
    c = 0.32 if ancien else 0.18
    h = 2.7
    pied = (0, -1.1)
    pl, gr, fe, co = [], [], [], []
    contexte([T(B(3.0, 0.3, 3.0, 0, (1, 1), True), (0, 0.15, 0))], r)
    # semelle contre le mur (en y = 0)
    pl.append(T(B(c * 1.1, c * 0.6, 1.6, 0.02, (1, 1), True), (0, -c * 0.3, 1.4)))
    # poteau incliné du pied vers le haut de la semelle
    ang = math.degrees(math.atan2(-pied[1], h))
    lg = math.hypot(h, pied[1]) + 0.1
    pl.append(T(poteau(lg, c, rnd), (0, pied[1], 0), (-ang, 0, 0)))
    # cale au pied
    pl.append(T(B(c * 1.3, c * 1.4, c * 0.5, 0.02, (1, 0.5), True), (0, pied[1] - c * 0.6, 0), (0, 0, 0)))
    if ancien:
        fe.append(T(B(c * 1.25, c * 0.5, 0.08, 0.01), (0, -c * 0.6, 2.25)))
        fe.append(T(B(c * 1.25, c * 0.5, 0.08, 0.01), (0, -c * 0.6, 0.8)))
        # runes le long du poteau (face vers -x)
        from mathutils import Vector
        d = Vector((0, -pied[1], h)).normalized()
        base = Vector((-c / 2 - 0.002, pied[1], 0)) + d * 1.4
        gr += runes(base, d, Vector((0, -d.z, d.y)), (-1, 0, 0), 0.16, 3, rnd, pas=0.3)
    else:
        co.append(T(prisme(8, [c * 0.75, c * 0.75], [0, 0.07], rot=O8), (0, -c * 0.4, 2.25), (0, 0, 0)))
    bois("Bois", pl, r, age, 0, 3)
    gravures(gr, r, 0, 3)
    if fe: fer(fe, r)
    if co: corde(co, r)
    pierre(cailloux(3, ((-0.25, 0.25), (pied[1] - 0.45, pied[1] - 0.25)), rnd, r=(0.1, 0.18)), r)


def portique(r, age, rnd):
    """Portique de soutènement : deux poteaux, une poutre sous le plafond, deux contrefiches."""
    ancien = age == "ancien"
    c = 0.36 if ancien else 0.2
    larg, h = 2.6, 2.9
    pl, gr, fe, co, cl = [], [], [], [], []
    for s in (-1, 1):
        pl.append(T(poteau(h - c, c, rnd), (s * larg / 2, 0, 0)))
        pl.append(T(B(c * 1.5, c * 1.5, 0.12, 0.02, (0.85, 0.85), True), (s * larg / 2, 0, 0)))      # semelle
        lgc = 0.95
        pl.append(T(B(lgc, c * 0.7, c * 0.6, 0.02), (s * (larg / 2 - 0.33), 0, h - c - 0.3), (0, s * 45, 0)))  # contrefiche
    pl.append(T(poutre(larg + 0.7, c, rnd), (0, 0, h - c / 2)))
    if ancien:
        for s in (-1, 1):
            fe.append(T(B(c * 1.15, c * 1.15, 0.1, 0.01), (s * larg / 2, 0, h - c - 0.55)))
            fe.append(T(B(0.35, c * 1.1, 0.08, 0.01), (s * larg / 2, 0, h - c - 0.02), (0, s * -45, 0)))
            gr += runes((s * larg / 2, -c / 2 - 0.002, 1.3), (0, 0, 1), (1, 0, 0), (0, -1, 0), 0.16, 3, rnd, pas=0.3)
        gr += runes((0, -c / 2 - 0.002, h - c / 2), (1, 0, 0), (0, 0, 1), (0, -1, 0), c * 0.45, 5, rnd, pas=c * 0.75)
    else:
        for s in (-1, 1):
            co.append(T(prisme(8, [c * 0.78, c * 0.78], [0, 0.08], rot=O8), (s * larg / 2, 0, h - c - 0.35)))
            for k in range(2): cl.append(clou((s * (larg / 2 - 0.3 - 0.12 * k), -c * 0.38, h - c - 0.3 + 0.05 * k)))
    bois("Bois", pl, r, age, 0, h)
    gravures(gr, r, 0, h)
    if fe: fer(fe, r)
    if co: corde(co, r)
    if cl: clous_noirs(cl, r)


def colonne(r, age, rnd):
    """Colonne de pierre fissurée, cerclée de planches tenues par du fer (ancien) ou des cordes (récent)."""
    ancien = age == "ancien"
    h, rc = 3.0, 0.42
    pierre([prisme(8, [rc * 1.25, rc * 1.25, rc, rc, rc * 1.2, rc * 1.2], [0, 0.25, 0.3, 2.7, 2.75, 3.0], rot=O8)], r, 0, 3)
    pl, fe, co, gr = [], [], [], []
    n = 8
    for k in range(n):
        a = 2 * math.pi * k / n + O8
        w = 2 * rc * math.tan(math.pi / n) * (1.0 if ancien else rnd.uniform(0.75, 0.95))
        ep = 0.08 if ancien else 0.04
        hh = rnd.uniform(1.9, 2.2) if ancien else rnd.uniform(1.4, 1.9)
        p = planche(w, hh, ep, rnd, 0.05)
        p = T(p, (0, 0, 0), (0, 0, math.degrees(a) + 90))
        pl.append(T(p, (math.cos(a) * (rc + ep / 2 + 0.01) * math.cos(math.pi / n), math.sin(a) * (rc + ep / 2 + 0.01) * math.cos(math.pi / n), 0.35)))
    for z in ((0.6, 1.4, 2.1) if ancien else (0.7, 1.5)):
        b = lien((0, 0, z), rc + (0.13 if ancien else 0.07), 0.1 if ancien else 0.07)
        (fe if ancien else co).append(b)
    if ancien:
        gr += runes((-(rc + 0.09) * 0.72, -(rc + 0.09) * 0.72, 1.0), (0, 0, 1), (0.707, -0.707, 0), (-0.707, -0.707, 0), 0.13, 2, rnd, pas=0.32)
    bois("Bois", pl, r, age, 0, 2.6)
    gravures(gr, r, 0, 2.6)
    if fe: fer(fe, r)
    if co: corde(co, r)


def rapiecage(r, rnd):
    """Trou dans le sol couvert de planches récentes posées en travers (on marche dessus)."""
    trou_noir([T(prisme(10, [0.85, 0.85], [-0.04, -0.03], rx=1.2), (0, 0, 0))], r)
    pl, cl = [], []
    y = -0.95
    while y < 0.95:
        w = rnd.uniform(0.2, 0.27)
        lg = rnd.uniform(2.1, 2.5)
        p = B(lg, w - 0.02, 0.04, 0.01)
        pl.append(T(p, (rnd.uniform(-0.1, 0.1), y + w / 2, 0.02), (0, rnd.uniform(-1.5, 1.5), rnd.uniform(-5, 5))))
        for s in (-1, 1): cl.append(clou((s * 0.9, y + w / 2, 0.045)))
        y += w + (0.12 if rnd.random() < 0.25 else 0.01)
    bois("Planches", pl, r, "recent", 0, 0.06)
    clous_noirs(cl, r)
    pierre(cailloux(6, ((-1.3, 1.3), (-1.1, 1.1)), rnd, r=(0.06, 0.12)), r)


def plancher_vide(r, rnd):
    """Tronçon répétable du pont de planches : deux longerons, planches en travers, corde de main courante."""
    lg, larg = 2.0, 2.6
    pl, cl, co = [], [], []
    for s in (-1, 1):
        pl.append(T(B(lg, 0.16, 0.2, 0.02), (0, s * (larg / 2 - 0.25), -0.12)))
    x = -lg / 2
    while x < lg / 2 - 0.05:
        w = rnd.uniform(0.2, 0.26)
        p = B(w - 0.02, larg * rnd.uniform(0.92, 1.0), 0.05, 0.01)
        pl.append(T(p, (x + w / 2, rnd.uniform(-0.06, 0.06), 0.0), (rnd.uniform(-1, 1), 0, rnd.uniform(-3, 3))))
        for s in (-1, 1): cl.append(clou((x + w / 2, s * (larg / 2 - 0.25), 0.03)))
        x += w + rnd.uniform(0.0, 0.05)
    for s in (-1, 1):
        for x0 in (-lg / 2 + 0.1, lg / 2 - 0.1): pl.append(T(poteau(1.0, 0.1, rnd), (x0, s * (larg / 2 - 0.05), -0.1)))
        co.append(T(B(lg, 0.04, 0.04, 0.0), (0, s * (larg / 2 - 0.05), 0.82)))
    bois("Planches", pl, r, "recent", -0.3, 1)
    clous_noirs(cl, r)
    corde(co, r)


def battant(nom, r, cote, rnd, ouvert=0.0, arrache=False):
    """Battant de porte gobeline : planches brutes sur deux traverses et une écharpe, gonds de corde.
    Charnière en x = 0 ; le battant s'étend vers +x (cote = 1) ou -x (cote = -1), fermé le long de x."""
    b = L.vide(nom, (cote * -1.22, 0, 0), r)
    lx, hz = 1.2, 2.35
    pl, cl, co = [], [], []
    x = 0.03
    while x < lx - 0.05:
        w = rnd.uniform(0.2, 0.28)
        p = planche(min(w, lx - x) - 0.015, hz * rnd.uniform(0.9, 1.02), 0.05, rnd, 0.14, casse=0.05 if rnd.random() < 0.35 else 0)
        pl.append(T(p, (cote * (x + w / 2), 0, 0.03), (0, rnd.uniform(-2, 2), 0)))
        x += w
    for z in (0.35, hz - 0.45):
        pl.append(T(B(lx + 0.05, 0.05, 0.17, 0.01), (cote * lx / 2, 0.05, z), (0, rnd.uniform(-3, 3), 0)))
        for k in range(4): cl.append(clou((cote * (0.15 + k * 0.3), -0.035, z)))
        co.append(T(prisme(6, [0.06, 0.06], [-0.1, 0.1], rot=0), (cote * 0.02, 0.0, z)))
    d = math.hypot(lx, hz - 0.8)
    pl.append(T(B(d, 0.05, 0.15, 0.01), (cote * lx / 2, 0.05, hz / 2), (0, cote * -math.degrees(math.atan2(hz - 0.8, lx)), 0)))
    obs = [bois("Planches", pl, b, "recent", 0, hz)]
    clous_noirs(cl, b); corde(co, b)
    if arrache:
        b.location.z -= 0.25                                   # gond du haut arraché : le battant pend et touche le sol
        b.rotation_euler = (0, math.radians(cote * -12), math.radians(cote * 105))
    elif ouvert:
        b.rotation_euler = (0, 0, math.radians(cote * ouvert))
    return b


def porte(r, rnd, arrachee=False):
    """Porte double gobeline (remplace la porte de l'étage 2) : « Battant G » et « Battant D », pivots aux charnières
    (x = ±1.22), cadre de poteaux bruts et linteau calés dans l'ouverture de pierre."""
    battant("Battant G", r, 1, rnd, arrache=False)
    battant("Battant D", r, -1, rnd, arrache=arrachee)
    pl, co = [], []
    for s in (-1, 1):
        pl.append(T(poteau(2.55, 0.18, rnd), (s * 1.34, 0.12, 0)))
    pl.append(T(poutre(3.1, 0.2, rnd), (0, 0.12, 2.6)))
    for s in (-1, 1): co.append(lien((s * 1.34, 0.12, 2.3), 0.13, 0.07))
    contexte([T(B(1.0, 0.6, 2.5, 0, (1, 1), True), (s * 1.93, 0.12, 0)) for s in (-1, 1)], r)
    bois("Cadre", pl, r, "recent", 0, 2.7)
    corde(co, r)


def palissade(r, rnd):
    """Palissade récente : pieux taillés en pointe liés par deux traverses et des cordes, étayée à l'arrière."""
    lg = 3.0
    pl, co = [], []
    x = -lg / 2
    while x < lg / 2:
        rr = rnd.uniform(0.08, 0.11)
        h = rnd.uniform(1.6, 1.95)
        p = prisme(6, [rr, rr * 0.95, 0.0], [0, h - 0.3, h], rot=rnd.random())
        pl.append(T(p, (x + rr, rnd.uniform(-0.03, 0.03), 0), (rnd.uniform(-3, 3), rnd.uniform(-3, 3), 0)))
        x += rr * 2 + 0.01
    for z in (0.5, 1.25):
        pl.append(T(poutre(lg + 0.2, 0.1, rnd, 0.01), (0, 0.13, z)))
    for k in range(4):
        co.append(T(B(0.06, 0.32, 0.12, 0.0), (-lg / 2 + 0.4 + k * 0.75, 0.06, 1.25)))
    for s in (-1, 1):
        pl.append(T(poteau(1.6, 0.1, rnd), (s * 1.0, 0.95, 0), (math.degrees(0.6), 0, 0)))
    bois("Bois", pl, r, "recent", 0, 2)
    corde(co, r)


def fagots(r, rnd):
    """Réserve de bois récente : fagot de planches et de perches tenu par deux cordes, sur deux cales."""
    pl, co = [], []
    for i in range(9):
        y = (i % 3 - 1) * 0.2 + rnd.uniform(-0.02, 0.02)
        z = 0.12 + (i // 3) * 0.17
        if i % 2:
            pl.append(T(prisme(6, [0.08, 0.08], [0, rnd.uniform(1.8, 2.1)], rot=rnd.random()), (-1.0, y, z), (0, 90, 0)))
        else:
            pl.append(T(B(rnd.uniform(1.8, 2.1), 0.2, 0.05, 0.01), (0, y, z), (rnd.uniform(-4, 4), 0, rnd.uniform(-2, 2))))
    for s in (-1, 1):
        pl.append(T(B(0.12, 0.8, 0.1, 0.01), (s * 0.7, 0, 0.0)))
        co.append(T(B(0.07, 0.72, 0.6, 0.0), (s * 0.5, 0, 0.2)))
    bois("Bois", pl, r, "recent", 0, 0.7)
    corde(co, r)


def cuire_rotations():
    """L'export ne sait tourner que des positions : on reporte la rotation des pivots (battant arraché) dans les maillages."""
    from mathutils import Matrix
    for v in [o for o in L.bpy.context.scene.objects if o.type == 'EMPTY']:
        if not any(v.rotation_euler): continue
        R = v.rotation_euler.to_matrix().to_4x4()
        for c in v.children:
            if c.type == 'MESH': c.data.transform(R)
            c.location = R @ c.location
        v.rotation_euler = (0, 0, 0)


MODELES = {
    "breche_petite": lambda r, g: breche(r, False, g),
    "breche_grande": lambda r, g: breche(r, True, g),
    "etai_ancien": lambda r, g: etai(r, "ancien", g),
    "etai_recent": lambda r, g: etai(r, "recent", g),
    "portique_ancien": lambda r, g: portique(r, "ancien", g),
    "portique_recent": lambda r, g: portique(r, "recent", g),
    "colonne_ancienne": lambda r, g: colonne(r, "ancien", g),
    "colonne_recente": lambda r, g: colonne(r, "recent", g),
    "rapiecage_sol": lambda r, g: rapiecage(r, g),
    "plancher_vide": lambda r, g: plancher_vide(r, g),
    "porte": lambda r, g: porte(r, g),
    "porte_arrachee": lambda r, g: porte(r, g, True),
    "palissade": lambda r, g: palissade(r, g),
    "fagots": lambda r, g: fagots(r, g),
}


def nom_objet(n):
    return "".join(p.capitalize() for p in n.split("_"))


def principal():
    L.reset()
    if NOM == "tout":
        cols = 4
        for i, n in enumerate(MODELES):
            r = L.vide(nom_objet(n), ((i % cols) * 5.5, -(i // cols) * 5.5, 0))
            MODELES[n](r, random.Random(i + 3))
    else:
        r = L.vide(nom_objet(NOM))
        MODELES[NOM](r, random.Random(list(MODELES).index(NOM) + 3))

    L.bpy.context.view_layer.update()
    print("TRIANGLES", L.triangles())
    if SORTIE:
        if NOM == "tout": L.apercu(SORTIE, taille=1800, yaw=45, pitch=40, cadre=((8.25, -6.5, 1.2), 11.5))
        else: L.apercu(SORTIE, taille=500, vues=2, yaw=45, pitch=40, marge=1.0)
    if BLEND: L.sauver_blend(BLEND)
    if FBX:
        for o in CONTEXTE: L.bpy.data.objects.remove(o)
        cuire_rotations()
        L.exporter(FBX)


if __name__ == "__main__":
    principal()
