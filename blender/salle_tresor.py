# Étage 1, salle du boss : la salle du trésor du dragon (retour de Roman du 14/12).
# - Lit_Or : lit de pièces d'or qui couvre presque tout le sol (24 x 24 m), creusé au centre (le nid où dort le
#   dragon), plus épais vers le fond ; une bande nue devant l'entrée (squelettes, armures, brûlures).
# - Tresor_G / Tresor_D : les deux montagnes de trésor du fond, de part et d'autre de la grande porte.
# - Squelette_Assis / Squelette_Couche : restes des aventuriers, près du mur de l'entrée.
# - Armure_Casque / Armure_Plastron : pièces d'armure brisées et noircies.
# - Lustre : chandelier flottant (anneau de fer, bougies) ; ses flammes (objet « Flammes ») s'allument au combat.
# - Escalier_Tresor : l'immense escalier derrière la grande porte (alcôve de 6 x 10 m, monte de 6 m).
# Repère : on écrit en coordonnées Unity de la salle (x, z ; z = +12 au mur du fond) ; l'exporteur tourne la scène
# de 180° (Blender -y = Unity +z). Usage : blender -b --factory-startup -P salle_tresor.py -- <dossier_fbx> [apercu]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
from mathutils import Vector, Matrix, noise
import etage2_tresor as E

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DOSSIER = args[0] if args else None
APERCU = "apercu" in args

FER = (2, 1)
BOIS_SOMBRE = (4, 0)
ROUGE, CYAN, VIOLET, VERT = (3, 2), (5, 1), (3, 1), (1, 2)
OS = (0, 1)
CIRE = (0, 1)


def U(x, z, h=0.0):
    """Coordonnées Unity de la salle -> Blender (avant la rotation de l'exporteur)."""
    return Vector((-x, -z, h))


def mat(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.85):
    if not bms: return None
    o = L.objet(nom, L.fusionner(*bms), parent)
    if nom in ("Or", "Lit", "Pieces"):          # or brillant : lissé, sinon chaque facette fait un carré de reflet
        for p in o.data.polygons: p.use_smooth = True
    else: L.plat(o)
    L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o


def piece_plate(pos, rnd, r=0.075):
    """Pièce vue de dessus : octogone plat (6 triangles), un peu penché : le lit en compte des centaines."""
    bm = L.bmesh.new()
    vs = [bm.verts.new((math.cos(2 * math.pi * k / 8) * r, math.sin(2 * math.pi * k / 8) * r, 0)) for k in range(8)]
    bm.faces.new(vs)
    return T(bm, pos, (rnd.uniform(-25, 25), rnd.uniform(-25, 25), rnd.uniform(0, 45)))


# ---------------------------------------------------------------- lit d'or

DEMI = 12.0          # demi-côté de la salle
NID = (0.0, -1.0)    # centre du nid (où dort le dragon), coordonnées Unity
ALCOVE = 3.2         # demi-largeur du passage vers la grande porte


def epaisseur_lit(x, z):
    """Épaisseur du lit d'or (m) au point Unity (x, z) ; <= 0 : sol nu."""
    # bande nue devant l'entrée, bord irrégulier
    bord = -7.6 + 1.3 * noise.noise(Vector((x * 0.35, 3.1, 0))) + 0.5 * math.sin(x * 0.9)
    if z < bord: return -0.05
    e = 0.12 + 0.05 * noise.noise(Vector((x * 0.6, z * 0.6, 1.7))) + 0.03 * noise.noise(Vector((x * 2.1, z * 2.1, 0.3)))
    e *= min(1.0, (z - bord) / 1.6)                       # s'amincit vers la bande nue
    e += max(0.0, z - 4.0) * 0.035                        # plus épais vers le fond
    d = math.hypot((x - NID[0]) / 3.6, (z - NID[1]) / 5.0)  # nid : creux au centre, bourrelet autour
    if d < 1.0: e *= 0.25 + 0.75 * d * d
    elif d < 1.5: e += 0.1 * math.sin((d - 1.0) / 0.5 * math.pi)
    return e


def lit_or(r, rnd):
    pas = 0.5
    n = int(2 * DEMI / pas)
    bm = L.bmesh.new()
    vs = {}
    for i in range(n + 1):
        for k in range(n + 1):
            x, z = -DEMI + i * pas, -DEMI + k * pas
            e = epaisseur_lit(x, z)
            vs[i, k] = bm.verts.new(U(x, z, e if e > 0 else -0.05))
    for i in range(n):
        for k in range(n):
            q = [vs[i, k], vs[i + 1, k], vs[i + 1, k + 1], vs[i, k + 1]]
            if all(v.co.z < 0 for v in q): continue        # sol nu : pas de face
            bm.faces.new(q)
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    pieces = []
    essais = 0
    while len(pieces) < 520 and essais < 6000:
        essais += 1
        x, z = rnd.uniform(-DEMI + 0.4, DEMI - 0.4), rnd.uniform(-DEMI + 0.4, DEMI - 0.4)
        e = epaisseur_lit(x, z)
        if e <= 0.02: continue
        pieces.append(piece_plate(U(x, z, e + 0.012), rnd))
    # quelques pièces égarées sur le sol nu
    for _ in range(40):
        x, z = rnd.uniform(-DEMI + 0.5, DEMI - 0.5), rnd.uniform(-DEMI + 0.4, -6.0)
        if epaisseur_lit(x, z) > 0: continue
        pieces.append(piece_plate(U(x, z, 0.075), rnd))
    o = mat("Lit", [bm], r, L.OR, 0, 0.45, clair=0.1, sombre=0.85)
    mat("Pieces", pieces, r, L.OR, 0, 0.45, clair=0.02, sombre=0.4)
    return o


# ---------------------------------------------------------------- montagnes de trésor

def montagne(r, rnd, cote):
    """Montagne de pièces d'or adossée au fond, du passage central (|x| = ALCOVE) au mur latéral, cote = -1 / +1.
    Roman (14/12) : des montagnes de pièces (sommets plus hauts que le mur), avec coffres, coupes, gemmes dedans."""
    x0, x1 = ALCOVE + 0.2, DEMI          # étendue en |x|
    # (centre |x|, z, hauteur, rayon) : pics coniques qui se chevauchent, les plus hauts contre le mur du fond
    TAS = [(5.8, 11.0, 3.6, 3.4), (8.8, 11.2, 4.4, 4.0), (11.4, 9.8, 3.4, 3.2), (7.2, 8.0, 2.2, 3.0),
           (10.4, 6.8, 1.6, 2.6), (4.8, 8.4, 1.8, 2.2)] if cote > 0 else \
          [(5.4, 10.8, 3.9, 3.6), (8.4, 11.4, 4.0, 3.6), (11.2, 9.2, 3.8, 3.5), (6.8, 7.8, 2.0, 2.8),
           (9.8, 7.0, 1.8, 2.6), (4.6, 9.2, 2.0, 2.2)]
    z0 = 5.0                             # pied de la montagne (vers la salle)

    def h(x, z):
        ax = abs(x)
        if ax < x0 or z < z0 - 1.5: return 0.0
        t = (z - z0) / (DEMI - z0)       # 0 au pied, 1 au mur
        haut = 0.3 + 1.4 * max(0.0, t) ** 1.4
        for cx, cz, hh, rr in TAS:
            d = math.hypot(ax - cx, z - cz) / rr
            if d < 1: haut = max(haut, hh * (1 - d * d) ** 0.75)     # dômes arrondis (Roman, 14/12)
        # coulées et bosses de pièces
        haut += 0.18 * noise.noise(Vector((x * 1.1, z * 1.1, 4.0 + cote))) + 0.05 * noise.noise(Vector((x * 3.1, z * 3.1, 9.0 + cote)))
        haut *= min(1.0, (ax - x0) / 1.2) ** 0.6     # pente vers le passage
        haut *= min(1.0, (DEMI - ax + 3.0) / 3.0)
        if z < z0: haut *= max(0.0, (z - (z0 - 1.5)) / 1.5) ** 1.5
        return max(0.0, haut)

    pas = 0.4
    xs = [x0 - 0.4 + i * pas for i in range(int((x1 - x0 + 0.4) / pas) + 1)]
    zs = [z0 - 1.6 + k * pas for k in range(int((DEMI - z0 + 1.6) / pas) + 1)]
    bm = L.bmesh.new()
    vs = {}
    for i, ax in enumerate(xs):
        for k, z in enumerate(zs):
            x = ax * cote
            vs[i, k] = bm.verts.new(U(x, z, h(x, z) - 0.04))
    for i in range(len(xs) - 1):
        for k in range(len(zs) - 1):
            bm.faces.new([vs[i, k], vs[i + 1, k], vs[i + 1, k + 1], vs[i, k + 1]])
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    dores, bois, fers = [bm], [], []
    rouges, cyans, violets, verts = [], [], [], []
    for _ in range(950):
        ax, z = rnd.uniform(x0, x1 - 0.2), rnd.uniform(z0 - 1.2, DEMI - 0.2)
        x = ax * cote
        hh = h(x, z)
        if hh < 0.05: continue
        dores.append(piece_plate(U(x, z, hh + 0.01), rnd, rnd.uniform(0.07, 0.11)))
    for _ in range(28):                  # piles de pièces sur les pentes
        ax, z = rnd.uniform(x0 + 0.4, x1 - 0.5), rnd.uniform(z0 - 0.8, DEMI - 1.0)
        x = ax * cote
        hh = h(x, z)
        if hh < 0.05: continue
        for k in range(rnd.randint(3, 7)):
            dores.append(T(L.prisme(8, (0.1, 0.1), (0, 0.04)), U(x + rnd.uniform(-0.01, 0.01), z, hh - 0.02 + k * 0.045)))
    # coffres ouverts (débordants), coupes, couronnes, gemmes
    for ax, z, lacet in ((5.2, 6.6, 20), (8.0, 8.6, -15), (10.6, 6.8, 40), (6.6, 9.8, 180), (4.4, 8.4, 70), (9.6, 10.6, 10), (7.2, 6.0, -40)):
        x = ax * cote
        E.coffre(U(x, z, max(0.0, h(x, z) - 0.35)), lacet * cote, 8, rnd, dores, bois, fers)
    for ax, z in ((4.8, 6.4), (7.2, 7.0), (9.3, 8.6), (11.0, 9.8), (6.0, 8.6), (8.6, 6.3)):
        x = ax * cote
        dores.append(E.coupe(U(x, z, h(x, z) - 0.03), rnd, 0.32))
    for ax, z in ((7.4, 8.2), (10.2, 10.8)):
        x = ax * cote
        dores.append(E.couronne(U(x, z, h(x, z) - 0.02)))
    for k in range(60):
        ax, z = rnd.uniform(x0 + 0.3, x1 - 0.3), rnd.uniform(z0 - 1.0, DEMI - 0.3)
        x = ax * cote
        if h(x, z) < 0.1: continue
        [rouges, cyans, violets, verts][k % 4].append(E.gemme(U(x, z, h(x, z) + 0.02), rnd.uniform(0.06, 0.1)))
    # Collision (Roman, 14/12 : on ne traverse pas les montagnes) : colonnes de 3 m partout où l'or dépasse 0,35 m.
    # Objet « Collision » : le jeu en fait un MeshCollider et ne le dessine pas.
    pas_c = 0.5
    col = L.bmesh.new()
    for i in range(int((x1 - x0 + 1.0) / pas_c)):
        for k in range(int((DEMI - z0 + 2.0) / pas_c)):
            ax, z = x0 - 0.5 + (i + 0.5) * pas_c, z0 - 1.5 + (k + 0.5) * pas_c
            if z > DEMI or ax > x1 or h(ax * cote, z) < 0.35: continue
            c = U(ax * cote, z, 1.5)
            L.bmesh.ops.create_cube(col, size=1.0, matrix=Matrix.Translation(c) @ Matrix.Diagonal((pas_c, pas_c, 3.0, 1.0)))
    L.bmesh.ops.remove_doubles(col, verts=col.verts, dist=0.001)
    L.objet("Collision", col, r)
    mat("Or", dores, r, L.OR, 0, 3.0, clair=0.05, sombre=0.75)
    mat("Coffres", bois, r, (7, 3), 0, 3.0)
    mat("Ferrures", fers, r, FER, 0, 3.0, clair=0.3, sombre=0.9)
    for nom, l, case in (("Rubis", rouges, ROUGE), ("Saphirs", cyans, CYAN), ("Amethystes", violets, VIOLET), ("Emeraudes", verts, VERT)):
        mat(nom, l, r, case, clair=0.1, sombre=0.5)


# ---------------------------------------------------------------- squelettes et armures

def crane(pos, rot):
    bms = [T(L.sphere(0.11, 8, 6, 1.0, 1.15, 0.95), (0, 0, 0.1)),
           T(B(0.13, 0.1, 0.06, chanfrein=0.015), (0, -0.07, 0.02))]          # mâchoire
    return T(T(L.fusionner(*bms), (0, 0, 0), rot), pos)


def orbites(pos, rot):
    bms = [T(L.sphere(0.03, 6, 4), (x, -0.1, 0.11)) for x in (-0.045, 0.045)]
    return T(T(L.fusionner(*bms), (0, 0, 0), rot), pos)


def cage(pos, rot):
    bms = [L.membre((0, 0, 0), (0, 0, 0.42), 0.03, 0.025)]                    # colonne
    for i in range(5):
        z = 0.12 + i * 0.065
        rr = 0.15 - abs(i - 2) * 0.012
        bms.append(T(L.tore(rr, 0.014, 10, 4), (0, -0.04, z), (0, 0, 0), (1.0, 0.75, 1.0)))
    return T(T(L.fusionner(*bms), (0, 0, 0), rot), pos)


def os_long(a, b, r=0.022):
    bms = [L.membre(a, b, r, r * 0.9),
           T(L.sphere(r * 1.6, 6, 4), a), T(L.sphere(r * 1.6, 6, 4), b)]
    return L.fusionner(*bms)


def squelette_assis(r):
    """Adossé au mur (dos vers +z Unity = vers le mur de l'entrée côté salle), tête penchée."""
    blancs, noirs = [], []
    P = lambda x, z, h: U(x, z, h)
    blancs.append(cage(P(0, 0.12, 0.05), (-20, 0, 0)))
    blancs.append(T(L.sphere(0.12, 8, 4, 1.3, 0.8, 0.5), P(0, 0.05, 0.06)))   # bassin
    blancs.append(crane(P(0.05, -0.02, 0.52), (25, 0, 15)))
    noirs.append(orbites(P(0.05, -0.02, 0.52), (25, 0, 15)))
    for s in (-1, 1):
        blancs.append(os_long(P(0.12 * s, 0.05, 0.08), P(0.16 * s, -0.4, 0.18)))   # cuisses relevées
        blancs.append(os_long(P(0.16 * s, -0.4, 0.18), P(0.2 * s, -0.75, 0.03)))
        blancs.append(os_long(P(0.17 * s, 0.1, 0.4), P(0.28 * s, 0.0, 0.16)))      # bras
        blancs.append(os_long(P(0.28 * s, 0.0, 0.16), P(0.3 * s, -0.3, 0.03)))
    mat("Os", blancs, r, OS, 0, 0.7, clair=0.2, sombre=0.75)
    mat("Orbites", noirs, r, L.NOIR, clair=0.5, sombre=0.9)


def squelette_couche(r):
    blancs, noirs = [], []
    P = lambda x, z, h: U(x, z, h)
    blancs.append(cage(P(0, 0, 0.12), (85, 0, 30)))
    blancs.append(T(L.sphere(0.12, 8, 4, 1.3, 0.8, 0.5), P(-0.2, -0.35, 0.05)))
    blancs.append(crane(P(0.25, 0.45, 0.04), (80, 0, -40)))
    noirs.append(orbites(P(0.25, 0.45, 0.04), (80, 0, -40)))
    blancs.append(os_long(P(-0.32, -0.4, 0.04), P(-0.55, -0.85, 0.03)))
    blancs.append(os_long(P(-0.55, -0.85, 0.03), P(-0.45, -1.25, 0.03)))
    blancs.append(os_long(P(-0.08, -0.45, 0.04), P(0.1, -0.88, 0.03)))
    blancs.append(os_long(P(0.2, 0.18, 0.04), P(0.6, 0.1, 0.03)))
    blancs.append(os_long(P(0.6, 0.1, 0.03), P(0.85, -0.2, 0.03)))
    blancs.append(os_long(P(-0.12, 0.25, 0.04), P(-0.5, 0.4, 0.03)))
    for i in range(5):                                                         # côtes éparpillées
        a = i * 1.3
        blancs.append(os_long(P(-0.8 + math.cos(a) * 0.3, 0.6 + math.sin(a) * 0.2, 0.025),
                              P(-0.6 + math.cos(a + 1) * 0.3, 0.5 + math.sin(a + 1) * 0.25, 0.025), 0.015))
    mat("Os", blancs, r, OS, 0, 0.4, clair=0.2, sombre=0.75)
    mat("Orbites", noirs, r, L.NOIR, clair=0.5, sombre=0.9)


def casque(r):
    """Casque fendu, cabossé, couché sur le flanc."""
    coque = L.sphere(0.17, 10, 6, 1.0, 1.1, 1.05, moitie=True)
    for v in coque.verts:                                                     # bosse
        if v.co.x > 0.08 and v.co.z > 0.05: v.co *= 0.88
    bms = [coque, T(prisme(10, [0.175, 0.185], [0, 0.03]), (0, 0, -0.01)),
           T(B(0.04, 0.03, 0.17), (0, -0.17, -0.04))]                          # nasal
    o = T(L.fusionner(*bms), (0, 0, 0.12), (75, 0, 20))
    fente = T(B(0.012, 0.4, 0.4), (0.02, 0, 0.14), (0, 0, 20))
    mat("Fer", [o], r, FER, 0, 0.35, clair=0.35, sombre=0.95)
    mat("Suie", [fente], r, L.NOIR, clair=0.6, sombre=0.95)


def plastron(r):
    """Plastron brisé en deux morceaux, noirci."""
    def morceau(sens):
        bm = L.sphere(0.3, 10, 6, 0.9, 0.55, 1.15, moitie=True)
        L.bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x * sens < -0.02], context='VERTS')
        return bm
    a = T(morceau(1), (0.15, 0, 0.1), (90, 0, 15))
    b = T(morceau(-1), (-0.35, 0.25, 0.08), (100, 20, -30))
    sangles = [T(B(0.05, 0.3, 0.02), (0.15, 0.05, 0.02), (0, 0, 15)), T(B(0.05, 0.25, 0.02), (-0.3, 0.3, 0.02), (0, 0, -30))]
    mat("Fer", [a, b], r, FER, 0, 0.4, clair=0.35, sombre=0.95)
    mat("Cuir", sangles, r, BOIS_SOMBRE, clair=0.5, sombre=0.9)


# ---------------------------------------------------------------- chandelier flottant

def lustre(r):
    fers, cires, flammes = [], [], []
    R0, NB = 0.75, 8
    fers.append(L.tore(R0, 0.035, 24, 6))
    fers.append(T(L.tore(R0 * 0.45, 0.03, 16, 6), (0, 0, 0.35)))
    fers.append(L.membre((0, 0, -0.45), (0, 0, 0.75), 0.05, 0.03))           # axe
    fers.append(T(prisme(6, [0.09, 0.0], [0, 0.25]), (0, 0, -0.7)))          # pointe basse
    fers.append(T(L.sphere(0.08, 8, 6), (0, 0, 0.8)))
    for k in range(NB):
        a = 2 * math.pi * k / NB
        c = Vector((math.cos(a) * R0, math.sin(a) * R0, 0))
        fers.append(L.membre((0, 0, 0.1), c * 0.98 + Vector((0, 0, 0.02)), 0.02, 0.02))
        fers.append(T(prisme(8, [0.07, 0.07, 0.05], [0, 0.02, 0.05]), c))    # coupelle
        hc = 0.18 + 0.06 * ((k * 7) % 3)
        cires.append(T(prisme(8, [0.035, 0.035], [0, hc]), c + Vector((0, 0, 0.04))))
        flammes.append(T(L.flamme(0.04, 0.14, 6, 1), c + Vector((0, 0, 0.04 + hc))))
    for k in range(4):                                                        # bougies de l'anneau haut
        a = 2 * math.pi * (k + 0.5) / 4
        c = Vector((math.cos(a) * R0 * 0.45, math.sin(a) * R0 * 0.45, 0.35))
        cires.append(T(prisme(8, [0.03, 0.03], [0, 0.15]), c + Vector((0, 0, 0.02))))
        flammes.append(T(L.flamme(0.035, 0.12, 6, 1), c + Vector((0, 0, 0.17))))
    mat("Fer", fers, r, FER, -0.7, 0.9, clair=0.3, sombre=0.95)
    mat("Cire", cires, r, CIRE, 0, 0.6, clair=0.1, sombre=0.4)
    o = mat("Flammes", flammes, r, L.FEU, 0.1, 0.4, clair=0.05, sombre=0.6)


# ---------------------------------------------------------------- l'immense escalier

def escalier(r):
    """Alcôve : du seuil (z = 12) au fond (z = 22), 6 m de large, 20 marches qui montent de 6 m."""
    pierres, sombres, noirs = [], [], []
    NB, Z0, PROF, LARG = 20, 12.4, 0.45, 5.6
    for i in range(NB):
        z = Z0 + i * PROF
        hh = (i + 1) * 0.3
        pierres.append(T(B(LARG, PROF + 0.02, hh, chanfrein=0.03, centre_bas=True), U(0, z + PROF / 2, 0)))
        # usure : quelques marches ébréchées
        if i % 4 == 1:
            sombres.append(T(B(0.6, 0.18, 0.12), U(-1.8 + (i % 3), z + 0.08, hh - 0.05), (0, 0, 12)))
    for s in (-1, 1):                                                          # rampes de pierre
        for i in range(NB):
            z = Z0 + i * PROF
            sombres.append(T(B(0.4, PROF + 0.02, (i + 1) * 0.3 + 0.7, centre_bas=True), U(s * (LARG / 2 + 0.2), z + PROF / 2, 0)))
    # palier du haut et noir de la montée (passage vers l'étage 2)
    pierres.append(T(B(LARG, 1.2, NB * 0.3, centre_bas=True), U(0, Z0 + NB * PROF + 0.6, 0)))
    noirs.append(T(B(LARG + 0.8, 0.2, 5.0, centre_bas=True), U(0, Z0 + NB * PROF + 1.3, NB * 0.3)))
    mat("Marches", pierres, r, L.PIERRE_CHAUDE, 0, 7.0, clair=0.05, sombre=0.9)
    mat("Rampes", sombres, r, L.PIERRE, 0, 7.0, clair=0.1, sombre=0.9)
    mat("Noir", noirs, r, L.NOIR, clair=0.9, sombre=0.95)


# ---------------------------------------------------------------- la grande porte du fond

def grande_porte(r):
    """Encadrement de pierre (6,2 m de passage, 5 m sous le linteau) et deux battants de bois ferré, chacun sur son
    pivot (objets vides BattantG / BattantD, à la charnière) : le jeu les fait tourner vers l'alcôve."""
    pierres = []
    for s in (-1, 1):
        pierres.append(T(B(1.1, 1.3, 5.2, chanfrein=0.06, centre_bas=True), U(s * 3.65, 0, 0)))
        pierres.append(T(B(1.4, 1.6, 0.5, chanfrein=0.05, centre_bas=True), U(s * 3.65, 0, 0)))      # socle
    pierres.append(T(B(8.6, 1.4, 0.9, chanfrein=0.06, centre_bas=True), U(0, 0, 5.2)))
    pierres.append(T(B(1.3, 1.6, 1.2, chanfrein=0.06, centre_bas=True), U(0, 0, 5.0)))                  # clé
    mat("Cadre", pierres, r, L.PIERRE, 0, 6.2, clair=0.06, sombre=0.85)
    for s, nom in ((-1, "BattantG"), (1, "BattantD")):
        piv = L.vide(nom, U(s * 3.1, 0, 0), r)
        c = -s * 1.55                                   # centre du battant, depuis la charnière
        bois = [T(B(3.08, 0.24, 4.9, centre_bas=True), U(c, 0, 0))]
        joints = [T(B(0.03, 0.27, 4.85, centre_bas=True), U(c + k * 0.62, 0, 0.02)) for k in (-2, -1, 0, 1, 2)]
        fers = [T(B(3.1, 0.3, 0.18), U(c, 0, z)) for z in (0.6, 2.4, 4.2)]
        fers += [T(L.sphere(0.05, 6, 4), U(c + dx, -0.15, z)) for z in (0.6, 2.4, 4.2) for dx in (-1.2, -0.4, 0.4, 1.2)]
        fers.append(T(L.tore(0.22, 0.035, 12, 4), U(-s * 2.75, -0.2, 2.0), (90, 0, 0)))               # anneau
        mat("Bois", bois, piv, (7, 3), 0, 5.0, clair=0.1, sombre=0.85)
        mat("Joints", joints, piv, L.NOIR, clair=0.4, sombre=0.8)
        mat("Fer", fers, piv, FER, 0, 5.0, clair=0.3, sombre=0.9)


# ---------------------------------------------------------------- export

ASSETS = [
    ("Lit_Or", lambda r, rnd: lit_or(r, rnd)),
    ("Tresor_G", lambda r, rnd: montagne(r, rnd, -1)),
    ("Tresor_D", lambda r, rnd: montagne(r, rnd, 1)),
    ("Squelette_Assis", lambda r, rnd: squelette_assis(r)),
    ("Squelette_Couche", lambda r, rnd: squelette_couche(r)),
    ("Armure_Casque", lambda r, rnd: casque(r)),
    ("Armure_Plastron", lambda r, rnd: plastron(r)),
    ("Lustre", lambda r, rnd: lustre(r)),
    ("Escalier_Tresor", lambda r, rnd: escalier(r)),
    ("Grande_Porte_Tresor", lambda r, rnd: grande_porte(r)),
]

for i, (nom, f) in enumerate(ASSETS):
    if len(args) > 1 and not APERCU and args[1] != nom: continue
    L.reset(); L._mat = None
    r = L.vide(nom)
    f(r, random.Random(31 + i))
    L.bpy.context.view_layer.update()
    print("TRIANGLES", nom, L.triangles())
    if APERCU and DOSSIER: L.apercu(os.path.join(DOSSIER, nom + ".png"), taille=500, yaw=45, pitch=40, marge=1.05)
    elif DOSSIER: L.exporter(os.path.join(DOSSIER, nom + ".fbx"))
