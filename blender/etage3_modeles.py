# Étage 3 (anciens ateliers des gnomes, steampunk raffiné) : modèles des salles, même style que l'habillage validé le
# 16/12 (blender/etage3_habillage.py) : formes épaisses, chanfreins, facettes, laiton / cuivre / bronze sur fer et
# pierre gris sombre. Aucun décor chevaleresque.
# Dossiers de sortie (sous Assets/Modeles/Etage3/) : Structure, Lumieres, Machines, Decor.
# Repère : objets posés au sol (origine au sol, au centre) ; les objets muraux ont le mur en +y et regardent vers -y.
# Les parties « lueur » (vitres, feu, arcs, métal en fusion) ont le matériau « lueur » (Lueur.mat dans Unity).
# Usage : blender -b --factory-startup -P etage3_modeles.py -- <dossier Etage3> [dossier aperçus] [nom…]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
import bpy, bmesh
from mathutils import Vector, Euler

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = (args[0] if args else L.RACINE + "/unity-project/Assets/Modeles/Etage3").replace("\\", "/")
APERCUS = args[1].replace("\\", "/") if len(args) > 1 and args[1] != "-" else None
SEULS = set(args[2:])

# Teintes (case, clair, sombre) : mêmes que l'habillage
PIERRE = ((1, 0), 0.55, 0.85)
FER = ((0, 0), 0.2, 0.62)
ACIER = ((0, 0), 0.25, 0.65)
NOIR = ((3, 0), 0.3, 0.6)
LAITON = ((5, 2), 0.35, 0.72)            # laiton patiné (or terni)
BRONZE = ((1, 3), 0.5, 0.85)
CUIVRE = ((2, 0), 0.3, 0.75)
BOIS = ((7, 3), 0.25, 0.65)        # bois brun (établis, caisses, lits)
BOIS_CLAIR = ((7, 3), 0.1, 0.4)  # bois clair, toile
TOILE = ((0, 3), 0.45, 0.85)       # toile écrue, papier
VERT = ((5, 3), 0.25, 0.7)         # couverture du village (vert sapin)
ROUGE = ((3, 2), 0.55, 0.85)
BLEU_PLAN = ((2, 1), 0.15, 0.55)    # plans (papier bleu)
VIOLET = ((3, 1), 0.05, 0.45)      # remède de la magicienne
CADRAN = ((0, 3), 0.02, 0.2)
CHARBON = ((3, 0), 0.75, 0.95)
CORDE = ((1, 3), 0.3, 0.6)
CIEL = ((6, 2), 0.0, 0.35)
VERRE = ((5, 1), 0.55, 0.9)
# Lueurs
FEU = ((7, 2), 0.0, 0.3)
BRAISE = ((7, 2), 0.35, 0.8)
FONTE = ((7, 2), 0.1, 0.55)        # métal en fusion
ARC = ((6, 2), 0.0, 0.2)           # arcs électriques bleus
AMPOULE = ((7, 2), 0.0, 0.12)
VIOLET_L = ((3, 1), 0.0, 0.3)


class Modele:
    """Pièces d'un modèle rangées par teinte ; lueur à part. Un seul maillage par modèle (+ un pour la lueur)."""
    def __init__(s, nom):
        s.nom = nom
        s.racine = L.vide(nom)
        s.pieces = {}
        s.lueurs = {}
        s.parties = {}   # sous-objets nommés (pièces mobiles : animées dans Unity)

    def a(s, teinte, *bms, f=None):
        s.pieces.setdefault((teinte, f), []).extend(bms)

    def l(s, teinte, *bms):
        s.lueurs.setdefault(teinte, []).extend(bms)

    def partie(s, nom, pivot=(0, 0, 0)):
        """Sous-modèle mobile (enfant de la racine, origine au pivot) ; ses pièces sont données en coordonnées du modèle."""
        m = Modele.__new__(Modele)
        m.nom = nom; m.pieces = {}; m.lueurs = {}; m.parties = {}
        m.racine = L.vide(nom, pivot, s.racine)
        m.pivot = Vector(pivot)
        s.parties[nom] = m
        return m

    def construire(s):
        obs = []
        zs = []
        for (t, f), l in list(s.pieces.items()) + [((t, None), l) for t, l in s.lueurs.items()]:
            for b in l: zs += [v.co.z for v in b.verts]
        h0, h1 = (min(zs), max(zs)) if zs else (0, 1)
        decal = getattr(s, "pivot", Vector())
        teintes = {}
        for (t, f), l in s.pieces.items():
            ob = _objet(s.nom + "_p", l, t, f, h0, h1, decal)
            obs.append(ob); teintes[ob] = (t, f)
        lu = []
        for t, l in s.lueurs.items():
            lu.append(_lueur(_objet(s.nom + "_Lueur", l, t, None, h0, h1, decal)))
        for ob in obs + lu:
            ob.parent = s.racine
        corps = _joindre(obs, s.nom if s.racine.parent is None else s.nom + " (maillage)")
        if len(lu) > 1: _joindre(lu, s.nom + "_Lueur")
        elif lu: lu[0].name = s.nom + "_Lueur"
        for p in s.parties.values(): p.construire()
        return corps


def _objet(nom, bms, teinte, f, h0, h1, decal):
    bm = L.fusionner(*bms) if len(bms) > 1 else bms[0]
    if decal.length > 0: bmesh.ops.translate(bm, vec=-decal, verts=bm.verts)
    ob = L.objet(nom, bm)
    case, clair, sombre = teinte
    if f is not None: clair = sombre = f
    L.peindre(ob, case, h0 - decal.z, h1 - decal.z, clair, sombre)
    L.plat(ob)
    return ob


def _ombrer(obs, teintes, h0, h1, force=0.45):
    """Creux assombris (occlusion ambiante par sommet, sur tout le modèle) par-dessus le dégradé de hauteur :
    le relief se lit comme sur les modèles des étages 1 et 2."""
    if not obs: return
    ao = L.occlusion(obs, rayons=12, distance=0.3)
    for o in obs:
        (col, lig), clair, sombre = teintes[o][0]
        f0 = teintes[o][1]
        if f0 is not None: clair = sombre = f0
        me = o.data; uv = me.uv_layers.active.data; mw = o.matrix_world
        zs = [(mw @ v.co).z for v in me.vertices]
        for p in me.polygons:
            for li in p.loop_indices:
                vi = me.loops[li].vertex_index
                t = 0.5 if h1 - h0 < 1e-6 else min(1, max(0, (zs[vi] - h0) / (h1 - h0)))
                f = sombre + (clair - sombre) * t
                f = min(0.98, f + ao[o][vi] * force * (1 - f))
                uv[li].uv = (uv[li].uv.x, 1 - (lig * 256 + 10 + f * 236) / 1024)


def _joindre(obs, nom):
    if not obs: return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = nom
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(ob.data); bm.free()
    return ob


_mat_lueur = None
def _lueur(o, force=1.6):
    global _mat_lueur
    if _mat_lueur is None or _mat_lueur.name not in bpy.data.materials:
        _mat_lueur = L.materiau().copy(); _mat_lueur.name = "lueur"
        nt = _mat_lueur.node_tree
        b = nt.nodes["Principled BSDF"]
        img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
        nt.links.new(img.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = force
    o.data.materials.clear(); o.data.materials.append(_mat_lueur)
    return o


# ---------- Formes ----------

def cyl(r, h, n=None, z0=0.0, r2=None):
    """Cylindre (bords des disques légèrement arrondis)."""
    n = n or (16 if r > 0.12 else 12)
    r2 = r if r2 is None else r2
    e = min(0.02, 0.2 * min(r, r2), 0.3 * h)
    if e < 0.004: return prisme(n, [r, r2], [z0, z0 + h])
    return prisme(n, [r - e, r, r2, r2 - e], [z0, z0 + e, z0 + h - e, z0 + h])


def cyl_x(r, l, pos, n=10):
    """Cylindre couché le long de x, centré en pos."""
    return T(prisme(n, [r, r], [-l / 2, l / 2]), pos, (0, 90, 0))


def cyl_y(r, l, pos, n=10):
    return T(prisme(n, [r, r], [-l / 2, l / 2]), pos, (90, 0, 0))


_alea = random.Random(3)


def _chanfrein(sx, sy, sz, ch):
    """Chanfrein à une facette (facettes des étages 1-2) : proportionné à la plus petite dimension."""
    if ch is not None: return max(0.0, ch)
    return min(0.02, 0.12 * min(sx, sy, sz))


def _travers(rot, amp=0.8):
    """Pièces jamais tout à fait droites (fait main) : un léger biais aléatoire."""
    return (rot[0] + _alea.uniform(-amp, amp), rot[1] + _alea.uniform(-amp, amp), rot[2] + _alea.uniform(-amp, amp))


def bt(sx, sy, sz, pos, rot=(0, 0, 0), ch=None, droit=False):
    """Boîte posée (centre_bas) en pos, chanfreinée, légèrement de biais (droit=True : exacte)."""
    return T(B(sx, sy, sz, _chanfrein(sx, sy, sz, ch), centre_bas=True), pos, rot if droit else _travers(rot))


def bc(sx, sy, sz, pos, rot=(0, 0, 0), ch=None, droit=False):
    """Boîte centrée en pos, chanfreinée, légèrement de biais (droit=True : exacte)."""
    return T(B(sx, sy, sz, _chanfrein(sx, sy, sz, ch)), pos, rot if droit else _travers(rot))


def dents(r, n, ep, creux=0.82, z0=0.0):
    pts = []
    for k in range(n):
        a = 2 * math.pi * k / n; d = 2 * math.pi / n
        for t, rr in ((0.0, r * creux), (0.18, r * creux), (0.3, r), (0.7, r), (0.82, r * creux)):
            pts.append((math.cos(a + t * d) * rr, math.sin(a + t * d) * rr))
    bm = bmesh.new()
    bas = [bm.verts.new((x, y, z0)) for x, y in pts]
    hau = [bm.verts.new((x, y, z0 + ep)) for x, y in pts]
    cb = bm.verts.new((0, 0, z0)); ch = bm.verts.new((0, 0, z0 + ep))
    m = len(pts)
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((bas[i], bas[j], hau[j], hau[i]))
        bm.faces.new((hau[i], hau[j], ch))
        bm.faces.new((bas[j], bas[i], cb))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def engrenage_mur(m, r, n, pos, ep=0.08, teinte=BRONZE, sy=-1):
    """Engrenage dressé contre un mur (axe y), face vers sy."""
    m.a(teinte, T(dents(r, n, ep), pos, (-90 * sy, 0, 0)))
    m.a(FER, T(prisme(8, [r * 0.26, r * 0.2], [0, ep + 0.04], rot=math.pi / 8), pos, (-90 * sy, 0, 0)))


def rivets_ligne(m, a, b, n, r=0.02, axe='y', signe=-1, teinte=LAITON):
    a, b = Vector(a), Vector(b)
    for k in range(n):
        p = a + (b - a) * (k / max(1, n - 1))
        rot = (0, 0, 0) if axe == 'z' else ((90 if signe < 0 else -90), 0, 0)
        m.a(teinte, T(prisme(4, [r, 0.0], [0, r * 0.8], rot=math.pi / 4), p, rot))


def tuyau(m, a, b, r=0.05, teinte=CUIVRE, colliers=0):
    m.a(teinte, L.membre(a, b, r, r, 10))
    a, b = Vector(a), Vector(b)
    for k in range(colliers):
        p = a + (b - a) * ((k + 1) / (colliers + 1))
        d = (b - a).normalized()
        col = prisme(10, [r * 1.3, r * 1.3], [-0.025, 0.025])
        q = d.to_track_quat('Z', 'Y')
        bmesh.ops.transform(col, matrix=q.to_matrix().to_4x4(), verts=col.verts)
        m.a(LAITON, T(col, p))


def coude(m, a, c, b, r=0.05, teinte=CUIVRE):
    m.a(teinte, L.tube(a, c, b, r, r, 10, 5))


def manometre(m, pos, r=0.12, sy=-1):
    m.a(LAITON, T(prisme(14, [r, r, r * 0.88], [0, 0.04, 0.055]), pos, (-90 * sy, 0, 0)))
    m.a(CADRAN, T(prisme(14, [r * 0.76, r * 0.76], [0, 0.058]), pos, (-90 * sy, 0, 0)))
    m.a(ROUGE, T(B(r * 0.12, 0.01, r * 0.7), Vector(pos) + Vector((r * 0.15, sy * 0.062, r * 0.12)), (0, 35, 0)))


def volant(m, pos, r=0.12, axe='y', sy=-1):
    rot = (90, 0, 0) if axe == 'y' else ((0, 90, 0) if axe == 'x' else (0, 0, 0))
    m.a(LAITON, T(L.tore(r, r * 0.16, 12, 4), pos, rot))
    for k in range(3):
        m.a(LAITON, T(B(r * 2, r * 0.14, r * 0.14), pos, (rot[0], rot[1], rot[2]) if axe != 'y' else (0, k * 60, 0)))


def levier(m, pos, h=0.35, angle=20, teinte=LAITON):
    p = Vector(pos)
    a = math.radians(angle)
    bout = p + Vector((0, -math.sin(a) * h, math.cos(a) * h))
    m.a(FER, bc(0.08, 0.08, 0.05, p))
    m.a(teinte, L.membre(p, bout, 0.015, 0.015, 6))
    m.a(ROUGE, T(L.sphere(0.035, 8, 5), bout))


def lit_camp(m, x, y, yaw=0, couverture=VERT):
    """Lit de camp (pliant, toile tendue sur cadre de bois), 0,8 x 1,9."""
    def R(p):
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        return (x + p[0] * c - p[1] * s, y + p[0] * s + p[1] * c, p[2])
    for sx in (-1, 1):
        m.a(BOIS, bc(0.06, 1.9, 0.06, R((sx * 0.37, 0, 0.42)), (0, 0, yaw)))
        for sy in (-1, 1):
            m.a(BOIS, L.membre(R((sx * 0.37, sy * 0.85, 0.0)), R((-sx * 0.3, sy * 0.85, 0.42)), 0.025, 0.025, 4))
    m.a(TOILE, bc(0.72, 1.8, 0.04, R((0, 0, 0.44)), (0, 0, yaw)))
    m.a(couverture, bc(0.76, 1.1, 0.08, R((0, -0.25, 0.5)), (0, 0, yaw), 0.03))
    m.a(TOILE, bc(0.5, 0.3, 0.1, R((0, 0.7, 0.5)), (0, 0, yaw), 0.04))


# ---------- Structure ----------

def tuyaux_mur(m):
    """Faisceau de tuyaux contre le mur (3,6 m), vannes, manomètre, supports : décor mural."""
    for i, (z, r, t) in enumerate(((0.55, 0.07, CUIVRE), (0.8, 0.05, LAITON), (2.35, 0.08, CUIVRE))):
        tuyau(m, (-1.8, -0.14 - 0.02 * i, z), (1.8, -0.14 - 0.02 * i, z), r, t, colliers=3)
    for x in (-1.2, 0.0, 1.2):
        m.a(FER, bt(0.06, 0.2, 2.2, (x, -0.1, 0.4)))
    coude(m, (0.6, -0.14, 0.55), (0.6, -0.14, 1.4), (0.6, -0.16, 2.35), 0.05)
    manometre(m, (0.6, -0.2, 1.55), 0.13)
    volant(m, (-0.6, -0.3, 0.8), 0.13)
    m.a(FER, cyl_y(0.03, 0.12, (-0.6, -0.24, 0.8), 6))


def rayonnage_pivotant(m):
    """Rayonnage gnome (passage secret) : cadre de laiton, étagères de bois, livres-pièces, engrenages du pivot.
    3 x 0,6 x 2,8 ; pivot au bord gauche (x = -1,5) : l'enfant « Battant » tourne dans Unity."""
    b = m.partie("Battant", (-1.5, 0, 0))
    b.a(FER, bt(3.0, 0.08, 2.8, (0, 0.21, 0)))
    b.a(BOIS, bt(2.84, 0.04, 2.6, (0, 0.16, 0.12)))
    for z in (0.12, 0.75, 1.4, 2.05, 2.62):
        b.a(LAITON, bt(2.96, 0.54, 0.06, (0, 0, z)))
    rnd = random.Random(5)
    for z in (0.18, 0.81, 1.46, 2.11):
        x = -1.38
        while x < 1.3:
            w = rnd.uniform(0.06, 0.14); h = rnd.uniform(0.3, 0.5)
            t = rnd.choice([ROUGE, BLEU_PLAN, VERT, BOIS_CLAIR, CUIVRE, LAITON])
            if rnd.random() < 0.2:   # boîte de pièces
                b.a(FER, bt(0.3, 0.35, 0.2, (x + 0.15, -0.05, z))); x += 0.34; continue
            b.a(t, bt(w, 0.32, h, (x + w / 2, -0.06, z), ch=0.005)); x += w + 0.01
    for x in (-1.45, 1.45):
        b.a(LAITON, bt(0.1, 0.56, 2.8, (x, 0, 0)))
    engrenage_mur(m, 0.35, 10, (-1.62, -0.05, 2.4))
    engrenage_mur(m, 0.22, 8, (-1.62, -0.05, 1.95), teinte=LAITON)
    m.a(FER, bt(0.16, 0.6, 2.9, (-1.58, 0, 0)))


def escalier_effondre(m):
    """Cage de l'ancien escalier, effondrée : garde-corps tordu, marches brisées qui plongent vers le trou (2,4 x 2,4)."""
    rnd = random.Random(11)
    m.a(NOIR, bt(2.4, 2.4, 0.02, (0, 0, -0.01)), f=0.97)              # le trou (noir)
    for i in range(5):                                                     # marches qui descendent dans le trou
        m.a(PIERRE, bc(1.0, 0.32, 0.18, (-0.5 + i * 0.05, 0.9 - i * 0.34, -0.1 - i * 0.2), (rnd.uniform(-8, 8), rnd.uniform(-10, 10), rnd.uniform(-6, 6)), 0.02))
    for sx, sy, l, a in ((-1.25, 0, 2.6, 90), (1.25, 0, 2.6, 90), (0, 1.25, 2.6, 0), (0, -1.25, 2.6, 0)):
        m.a(PIERRE, bt(l if a == 0 else 0.3, 0.3 if a == 0 else l, 0.12, (sx, sy, 0)))
    for k in range(6):                                                    # gravats sur les bords
        x = rnd.choice([-1, 1]) * rnd.uniform(1.0, 1.4); y = rnd.uniform(-1.3, 1.3)
        if rnd.random() < 0.5: x, y = y, x
        m.a(PIERRE, bc(rnd.uniform(0.2, 0.45), rnd.uniform(0.2, 0.4), rnd.uniform(0.12, 0.25), (x, y, 0.1), (rnd.uniform(-20, 20), rnd.uniform(-20, 20), rnd.uniform(0, 90)), 0.03))
    for x in (-1.25, -0.4, 0.45):                                         # rampe de laiton tordue
        m.a(LAITON, L.membre((x, -1.25, 0.1), (x + 0.05, -1.25, 0.95 - abs(x) * 0.3), 0.025, 0.025, 6))
    m.a(LAITON, L.tube((-1.25, -1.25, 0.95), (-0.3, -1.3, 0.6), (0.9, -1.1, 0.2), 0.03, 0.03, 6, 6))


def gravats(m):
    rnd = random.Random(3)
    for k in range(9):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0, 0.6)
        s = rnd.uniform(0.18, 0.4)
        m.a(PAVE, bc(s, s * rnd.uniform(0.7, 1.2), s * 0.6, (math.cos(a) * d, math.sin(a) * d, s * 0.25), (rnd.uniform(-25, 25), rnd.uniform(-25, 25), rnd.uniform(0, 90)), 0.03))
    m.a(LAITON, L.membre((-0.5, 0.2, 0.05), (0.4, -0.3, 0.2), 0.025, 0.025, 6))


def mur_crible(m):
    """Plaque de blindage criblée d'impacts contre le mur (cible du banc d'essai), 3 x 2,5."""
    m.a(ACIER, bt(3.0, 0.12, 2.5, (0, -0.06, 0)))
    rivets_ligne(m, (-1.4, -0.12, 0.08), (1.4, -0.12, 0.08), 10)
    rivets_ligne(m, (-1.4, -0.12, 2.42), (1.4, -0.12, 2.42), 10)
    rnd = random.Random(8)
    for k in range(9):
        x, z = rnd.uniform(-1.2, 1.2), rnd.uniform(0.4, 2.1)
        r = rnd.uniform(0.12, 0.24)
        m.a(FER, T(prisme(8, [r, r * 0.8], [0, 0.04]), (x, -0.12, z), (90, 0, 0)))
        m.a(NOIR, T(prisme(8, [r * 0.6, r * 0.6], [0, 0.045]), (x, -0.12, z), (90, 0, 0)), f=0.95)


def engrenage_geant(m):
    """Engrenage géant à demi encastré dans le sol, contre un mur (diamètre 3 m) + un moyen."""
    m.a(BRONZE, T(dents(1.5, 22, 0.25, 0.9), (0, -0.25, 0.6), (90, 0, 0)))
    m.a(LAITON, T(prisme(12, [0.35, 0.28], [0, 0.4]), (0, -0.25, 0.6), (90, 0, 0)))
    for k in range(6):
        a = k * math.pi / 3
        m.a(FER, T(prisme(8, [0.25, 0.25], [0, 0.27]), (math.cos(a) * 0.85, -0.25, 0.6 + math.sin(a) * 0.85), (90, 0, 0)))
    m.a(LAITON, T(dents(0.7, 12, 0.2, 0.86), (1.75, -0.45, 1.9), (90, 0, 0)))
    m.a(FER, T(prisme(8, [0.18, 0.14], [0, 0.32]), (1.75, -0.45, 1.9), (90, 0, 0)))
    m.a(PIERRE, bt(3.4, 0.6, 0.06, (0, -0.3, 0)))   # bord de la fente du sol


def plans_mur(m):
    """Plans du dirigeable punaisés au mur (planche 2,4 x 1,3)."""
    m.a(BOIS, bt(2.4, 0.06, 1.3, (0, -0.03, 1.0)))
    for x, z, w, h in ((-0.6, 1.15, 1.0, 0.9), (0.55, 1.25, 1.0, 0.7), (0.6, 1.05, 0.6, 0.35)):
        m.a(BLEU_PLAN, bt(w, 0.012, h, (x, -0.065, z)), f=0.2)
    m.a(TOILE, bc(0.7, 0.014, 0.25, (-0.6, -0.075, 1.6)), f=0.1)          # dirigeable dessiné
    for x in (-0.95, -0.25, 0.2, 0.9):
        m.a(ROUGE, T(L.sphere(0.02, 6, 4), (x, -0.08, 2.0)))


# ---------- Lumières ----------

def lampadaire(m):
    """Lampadaire à gaz sur pied (2,4 m) : socle de fonte, fût de laiton, lanterne vitrée lumineuse."""
    m.a(FER, cyl(0.22, 0.08, 8), cyl(0.15, 0.12, 8, 0.08, 0.1))
    m.a(LAITON, cyl(0.04, 1.9, 8, 0.2))
    for z in (0.5, 1.2, 1.9):
        m.a(LAITON, cyl(0.065, 0.05, 8, z))
    m.a(LAITON, cyl(0.12, 0.04, 8, 2.05))
    m.l(AMPOULE, prisme(8, [0.09, 0.13, 0.13, 0.1], [2.09, 2.17, 2.35, 2.42]))
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 8
        m.a(FER, bt(0.025, 0.025, 0.34, (math.cos(a) * 0.13, math.sin(a) * 0.13, 2.09)))
    m.a(FER, prisme(8, [0.16, 0.06, 0.0], [2.42, 2.55, 2.62]))


def ampoule_murale(m):
    """Ampoule gnome dans une cage de laiton, sur une console murale (décor mural, origine au bas de la platine)."""
    m.a(LAITON, T(prisme(6, [0.08, 0.08], [0, 0.03]), (0, 0, 0.12), (90, 0, 0)))
    m.a(LAITON, L.tube((0, -0.03, 0.12), (0, -0.25, 0.12), (0, -0.25, 0.32), 0.02, 0.02, 6, 5))
    m.a(FER, T(cyl(0.05, 0.06, 8), (0, -0.25, 0.3)))
    m.l(AMPOULE, T(prisme(8, [0.04, 0.08, 0.09, 0.07, 0.0], [0, 0.05, 0.11, 0.17, 0.21]), (0, -0.25, 0.36)))
    for k in range(4):
        a = k * math.pi / 2
        m.a(LAITON, L.tube((math.cos(a) * 0.05, -0.25 + math.sin(a) * 0.05, 0.36), (math.cos(a) * 0.12, -0.25 + math.sin(a) * 0.12, 0.47), (0, -0.25, 0.6), 0.008, 0.008, 4, 4))


def bobine(m, cassee=False):
    """Bobine gnome (Tesla) : socle de laiton, colonne enroulée de cuivre, tore au sommet ; arcs bleus (lueur).
    Cassée : colonne brisée, tore au sol, plus d'arcs."""
    m.a(FER, cyl(0.6, 0.15, 10), cyl(0.45, 0.15, 10, 0.15, 0.4))
    m.a(LAITON, cyl(0.42, 0.05, 10, 0.3))
    h = 1.0 if cassee else 2.0
    m.a(BOIS_CLAIR, cyl(0.2, h, 8, 0.35, 0.16))
    for k in range(int(h / 0.1)):
        m.a(CUIVRE, cyl(0.23 - k * 0.002, 0.055, 8, 0.4 + k * 0.1))
    if cassee:
        m.a(LAITON, T(L.tore(0.4, 0.12, 12, 6), (0.8, 0.3, 0.12), (12, -8, 0)))
        m.a(NOIR, cyl(0.21, 0.04, 8, 1.35), f=0.95)
        for k in range(3):
            m.a(CUIVRE, L.membre((0.1 * k - 0.1, 0, 1.33), (0.3 * k - 0.4, -0.4, 0.9 - 0.2 * k), 0.015, 0.015, 4))
        return
    m.a(LAITON, cyl(0.08, 0.3, 8, 2.35))
    m.a(LAITON, T(L.tore(0.42, 0.14, 14, 6), (0, 0, 2.6)))
    m.l(ARC, T(L.sphere(0.12, 8, 6), (0, 0, 2.7)))
    rnd = random.Random(4)
    for k in range(4):                                                    # petits arcs autour du tore
        a = k * math.pi / 2 + 0.4
        p = Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, 2.62))
        q = p + Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, rnd.uniform(-0.15, 0.2)))
        m.l(ARC, L.tube(p, (p + q) / 2 + Vector((0, 0, 0.1)), q, 0.018, 0.008, 4, 4))


def bobine_cassee(m): bobine(m, True)


# ---------- Machines (mécaniques) ----------

def cible_rail(m):
    """Cible sur chariot de laiton (roule sur le rail le long de x) : grand panneau de bois cerclé, blindé derrière
    (arrête les balles). 1,4 x 0,4 x 1,9."""
    m.a(LAITON, bt(1.1, 0.36, 0.12, (0, 0, 0.06)))
    for x in (-0.4, 0.4):
        m.a(FER, cyl_y(0.08, 0.3, (x, 0, 0.08), 8))
    m.a(FER, bt(0.12, 0.12, 0.5, (0, 0.1, 0.18)))
    m.a(ACIER, T(prisme(14, [0.7, 0.7], [0, 0.06]), (0, 0.18, 1.1), (90, 0, 0)))
    m.a(BOIS_CLAIR, T(prisme(14, [0.62, 0.62], [0, 0.04]), (0, 0.12, 1.1), (90, 0, 0)))
    for r, t in ((0.5, ROUGE), (0.36, TOILE), (0.22, ROUGE), (0.08, TOILE)):
        m.a(t, T(prisme(14, [r, r], [0, 0.045]), (0, 0.115, 1.1), (90, 0, 0)), f=0.3)
    rnd = random.Random(2)
    for k in range(6):                                                    # impacts groupés au centre
        m.a(NOIR, T(prisme(6, [0.025, 0.025], [0, 0.05]), (rnd.uniform(-0.12, 0.12), 0.11, 1.1 + rnd.uniform(-0.12, 0.12)), (90, 0, 0)), f=0.95)
    m.a(LAITON, T(L.tore(0.7, 0.04, 16, 4), (0, 0.15, 1.1), (90, 0, 0)))


def rail_cible(m):
    """Rail de la cible : 4 m le long de x, deux fers sur traverses (au ras du sol)."""
    for y in (-0.14, 0.14):
        m.a(FER, bt(4.0, 0.05, 0.05, (0, y, 0)))
    for k in range(9):
        m.a(BOIS, bt(0.12, 0.5, 0.025, (-1.9 + k * 0.475, 0, 0)))
    for x in (-2.0, 2.0):
        m.a(LAITON, bt(0.1, 0.5, 0.12, (x, 0, 0)))


def couverture(m, cassee=False):
    """Bouclier de blindage sur pieds (1,8 x 0,5 x 1,2), pour se mettre à couvert ; cassée : plaques tordues au sol."""
    if cassee:
        rnd = random.Random(6)
        for k in range(4):
            m.a(ACIER, bc(rnd.uniform(0.4, 0.7), 0.06, rnd.uniform(0.3, 0.55), (rnd.uniform(-0.7, 0.7), rnd.uniform(-0.3, 0.3), 0.1), (rnd.uniform(60, 90), rnd.uniform(-20, 20), rnd.uniform(0, 180))))
        for x in (-0.7, 0.7):
            m.a(FER, L.membre((x, 0.1, 0.0), (x + 0.2, 0.3, 0.2), 0.03, 0.03, 4))
        rivets_ligne(m, (-0.4, 0.0, 0.18), (0.4, 0.0, 0.18), 5, axe='z')
        return
    m.a(ACIER, bt(1.8, 0.1, 1.15, (0, 0, 0.05)))
    m.a(LAITON, bt(1.84, 0.14, 0.08, (0, 0, 1.15)))
    for x in (-0.6, 0.0, 0.6):
        m.a(FER, bt(0.06, 0.13, 1.1, (x, 0, 0.05)))
    for x in (-0.7, 0.7):
        m.a(FER, L.membre((x, 0.05, 0.9), (x, 0.55, 0.0), 0.03, 0.03, 4))
    rivets_ligne(m, (-0.85, -0.06, 1.05), (0.85, -0.06, 1.05), 8)
    rivets_ligne(m, (-0.85, -0.06, 0.15), (0.85, -0.06, 0.15), 8)
    m.a(NOIR, bt(0.3, 0.12, 0.06, (0.3, 0, 0.85)), f=0.9)                 # fente de visée


def couverture_cassee(m): couverture(m, True)


def sacs_sable(m):
    rnd = random.Random(9)
    for rang, (z, n) in enumerate(((0.0, 4), (0.25, 3), (0.5, 2))):
        for k in range(n):
            x = (k - (n - 1) / 2) * 0.48
            m.a(BOIS_CLAIR, T(L.sphere(0.26, 8, 5, 1.0, 0.6, 0.5), (x, 0, z + 0.13), (0, 0, rnd.uniform(-8, 8))), f=0.45 + 0.15 * rnd.random())


def reveil(m):
    """Réveil gnome géant posé sur un tabouret de laiton : cadran, deux cloches, marteau (enfant « Marteau »)."""
    m.a(LAITON, cyl(0.25, 0.05, 8), cyl(0.06, 0.5, 6, 0.05))
    m.a(LAITON, cyl(0.3, 0.05, 10, 0.55))
    m.a(CUIVRE, T(prisme(16, [0.32, 0.32], [-0.1, 0.1]), (0, 0, 0.95), (90, 0, 0)))
    m.a(LAITON, T(L.tore(0.32, 0.035, 16, 4), (0, -0.1, 0.95), (90, 0, 0)))
    m.a(CADRAN, T(prisme(16, [0.27, 0.27], [0, 0.105]), (0, 0, 0.95), (90, 0, 0)))
    m.a(NOIR, bc(0.03, 0.02, 0.2, (0, -0.11, 1.03)))
    m.a(NOIR, bc(0.14, 0.02, 0.03, (0.06, -0.11, 0.95)))
    for k in range(12):
        a = k * math.pi / 6
        m.a(NOIR, bc(0.02, 0.02, 0.04, (math.sin(a) * 0.22, -0.11, 0.95 + math.cos(a) * 0.22), (0, -math.degrees(a), 0)))
    for s in (-1, 1):
        m.a(LAITON, T(L.sphere(0.13, 10, 6, moitie=True), (s * 0.2, 0, 1.25), (0, s * 30, 0)))
        m.a(FER, T(cyl(0.03, 0.05, 6), (s * 0.2, 0, 1.36)))
    for s in (-1, 1):
        m.a(FER, L.membre((s * 0.2, 0, 0.68), (s * 0.32, 0, 0.6), 0.025, 0.025, 4))
    mart = m.partie("Marteau", (0, 0, 1.22))
    mart.a(FER, L.membre((0, 0, 1.22), (0, 0, 1.38), 0.015, 0.015, 4))
    mart.a(LAITON, T(L.sphere(0.04, 6, 4), (0, 0, 1.4)))


def tapis_roulant(m):
    """Module de tapis roulant : 2 m le long de x, 1,6 de large, dessus à 0,12 (on marche dessus).
    Bande sombre en lattes, rouleaux aux bouts, bords de laiton avec flèches."""
    m.a(FER, bt(2.0, 1.6, 0.06, (0, 0, 0)))
    for k in range(10):
        m.a(NOIR, bt(0.17, 1.4, 0.05, (-0.9 + k * 0.2, 0, 0.06)), f=0.7 + 0.1 * (k % 2))
    for y in (-0.76, 0.76):
        m.a(LAITON, bt(2.0, 0.08, 0.14, (0, y, 0)))
        for k in range(3):
            m.a(BRONZE, T(prisme(3, [0.07, 0.07], [0, 0.01], rot=0), (-0.6 + k * 0.6, y, 0.14)), f=0.4)


def bouche_vapeur(m):
    """Bouche de vapeur ronde au sol (1 m), grille de laiton et sifflet (dessus à 0,1)."""
    m.a(FER, cyl(0.5, 0.06, 14), cyl(0.42, 0.04, 14, 0.06))
    m.a(NOIR, cyl(0.36, 0.005, 14, 0.098), f=0.95)
    for k in range(5):
        m.a(LAITON, bt(0.7 - abs(k - 2) * 0.12, 0.04, 0.03, (0, -0.24 + k * 0.12, 0.07)))
    m.a(LAITON, T(L.tore(0.44, 0.03, 14, 4), (0, 0, 0.09)))
    m.a(LAITON, T(cyl(0.04, 0.18, 6), (0.55, 0.0, 0.0)))
    m.a(LAITON, T(prisme(6, [0.06, 0.05, 0.0], [0, 0.08, 0.12]), (0.55, 0, 0.18)))


def rigole(m):
    """Module de rigole de métal en fusion : 2 m le long de x, 1,4 de large, creusée (fond lumineux à -0,25)."""
    for y in (-0.6, 0.6):
        m.a(PIERRE, bt(2.0, 0.2, 0.1, (0, y, -0.06)))
        m.a(FER, bt(2.0, 0.06, 0.1, (0, y * 0.88, -0.02)))
    m.a(FER, bt(2.0, 1.0, 0.04, (0, 0, -0.3)))
    m.l(FONTE, bt(2.0, 1.0, 0.04, (0, 0, -0.26)))
    rnd = random.Random(1)
    for k in range(5):
        m.l(FEU, T(L.sphere(rnd.uniform(0.05, 0.1), 6, 4, 1, 1, 0.4), (rnd.uniform(-0.9, 0.9), rnd.uniform(-0.35, 0.35), -0.21)))


def passerelle(m):
    """Passerelle de laiton qui franchit une rigole (3 m le long de y, 1,4 de large, tablier à 0,15)."""
    m.a(FER, bt(1.4, 3.0, 0.06, (0, 0, 0.08)))
    for k in range(12):
        m.a(LAITON, bt(1.3, 0.04, 0.02, (0, -1.4 + k * 0.255, 0.14)))
    for x in (-0.68, 0.68):
        m.a(LAITON, bt(0.06, 3.0, 0.16, (x, 0, 0)))
        for y in (-1.4, -0.47, 0.47, 1.4):
            m.a(LAITON, L.membre((x, y, 0.14), (x, y, 0.95), 0.025, 0.025, 6))
        m.a(LAITON, L.membre((x, -1.45, 0.95), (x, 1.45, 0.95), 0.03, 0.03, 6))


def wagonnet(m):
    """Wagonnet gnome chargé de minerai (1,4 x 0,9 x 1,0), avance le long de x ; roues de fonte, bandes de laiton."""
    m.a(FER, bt(1.3, 0.8, 0.12, (0, 0, 0.18)))
    m.a(ACIER, T(B(1.4, 0.9, 0.6, 0.02, (1.12, 1.15), True), (0, 0, 0.3)))
    for x in (-0.66, 0.66):
        m.a(LAITON, T(B(0.06, 1.0, 0.65, 0.01, (1, 1.15), True), (x, 0, 0.3)))
    for z in (0.4, 0.82):
        m.a(LAITON, bt(1.5, 1.0, 0.05, (0, 0, z)))
    for x in (-0.42, 0.42):
        for y in (-0.42, 0.42):
            m.a(FER, cyl_y(0.17, 0.08, (x, y, 0.17), 10))
            m.a(LAITON, cyl_y(0.06, 0.1, (x, y, 0.17), 6))
    rnd = random.Random(12)
    for k in range(10):
        s = rnd.uniform(0.15, 0.28)
        m.a(CHARBON, bc(s, s, s * 0.8, (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.3, 0.3), 0.88 + rnd.uniform(0, 0.1)), (rnd.uniform(0, 45), rnd.uniform(0, 45), rnd.uniform(0, 90)), 0.03))
    m.a(FER, bt(0.15, 0.15, 0.1, (0.78, 0, 0.25)))
    m.a(LAITON, T(L.sphere(0.07, 6, 4), (-0.8, 0.3, 0.95)))                   # petite cloche


def rails_wagonnet(m):
    """Rails du wagonnet : 2 m le long de x, traverses de bois (au ras du sol)."""
    for y in (-0.42, 0.42):
        m.a(LAITON, bt(2.0, 0.06, 0.06, (0, y, 0.02)))
    for k in range(5):
        m.a(BOIS, bt(0.18, 1.2, 0.03, (-0.8 + k * 0.4, 0, 0)))


def presse(m):
    """Presse à vapeur (1,6 x 1,4 x 2,8) : bâti de fonte, piston de laiton, tôles écrasées sur l'enclume."""
    m.a(FER, bt(1.6, 1.4, 0.5, (0, 0, 0)))
    m.a(ACIER, bt(1.1, 1.0, 0.25, (0, 0, 0.5)))
    for x in (-0.7, 0.7):
        m.a(FER, bt(0.25, 0.6, 2.3, (x, 0, 0.5)))
    m.a(FER, bt(1.7, 0.8, 0.45, (0, 0, 2.35)))
    m.a(CUIVRE, cyl(0.35, 0.6, 12, 2.8))
    m.a(LAITON, cyl(0.15, 0.9, 10, 1.45))
    m.a(ACIER, bt(1.0, 0.9, 0.2, (0, 0, 1.25)))
    for k in range(3):
        m.a(ACIER, bt(0.8, 0.7, 0.03, (0.05 * k, 0.03 * k, 0.75 + k * 0.035), (0, 0, 8 * k)), f=0.3)
    manometre(m, (0.0, -0.42, 2.55), 0.13)
    tuyau(m, (0.45, 0.0, 3.1), (0.45, 0.0, 3.4), 0.06)
    coude(m, (0.45, 0, 3.4), (0.45, 0, 3.6), (0.0, 0.0, 3.6), 0.06)
    levier(m, (0.82, -0.25, 1.0))


def alambic(m):
    """Alambic de cuivre (1,2 x 0,8 x 1,7) : panse, col de cygne, serpentin, ballon de verre violet (lueur)."""
    m.a(FER, cyl(0.38, 0.35, 8))
    m.l(BRAISE, cyl(0.25, 0.05, 8, 0.2))
    m.a(CUIVRE, prisme(12, [0.2, 0.38, 0.42, 0.36, 0.15, 0.1], [0.35, 0.45, 0.65, 0.9, 1.1, 1.3]))
    m.a(LAITON, cyl(0.43, 0.04, 12, 0.62))
    m.a(CUIVRE, L.tube((0, 0, 1.3), (0.15, 0, 1.75), (0.6, 0, 1.3), 0.05, 0.03, 8, 8))
    m.a(CUIVRE, T(cyl(0.17, 0.55, 10), (0.65, 0, 0.5)))
    for k in range(4):
        m.a(LAITON, T(L.tore(0.19, 0.025, 10, 4), (0.65, 0, 0.6 + k * 0.13)))
    m.a(LAITON, L.tube((0.65, 0, 0.55), (0.9, 0, 0.5), (0.9, 0, 0.35), 0.02, 0.02, 6, 4))
    m.l(VIOLET_L, T(L.sphere(0.12, 8, 6), (0.9, 0, 0.22)))
    m.a(BOIS, bt(0.4, 0.4, 0.1, (0.9, 0, 0.0)))


# ---------- Décor ----------

def caisse_gnome(m): caisse(m)
def caisse_grenades(m): caisse(m, True)


def baril(m):
    m.a(ACIER, prisme(12, [0.3, 0.33, 0.33, 0.3], [0, 0.15, 0.75, 0.9]))
    for z in (0.12, 0.45, 0.78):
        m.a(LAITON, cyl(0.34, 0.05, 12, z))
    m.a(LAITON, T(cyl(0.05, 0.03, 6), (0.15, 0, 0.9)))


def bonbonne(m):
    """Bonbonnes de gaz (2, cuivre) avec robinet."""
    for x, h in ((-0.2, 1.1), (0.22, 0.95)):
        m.a(CUIVRE, T(prisme(10, [0.18, 0.2, 0.2, 0.14, 0.05], [0, 0.05, h - 0.2, h - 0.08, h]), (x, 0, 0)))
        m.a(LAITON, T(cyl(0.21, 0.04, 10), (x, 0, 0.3)))
        m.a(LAITON, T(cyl(0.035, 0.1, 6), (x, 0, h)))
        volant(m, (x, 0, h + 0.12), 0.05, 'z')


def marmite_vapeur(m):
    """Marmite gnome à vapeur (1,4 x 1,4 x 1,6) : cuve de cuivre sur foyer, couvercle à soupape, louche, manomètre."""
    m.a(FER, cyl(0.6, 0.45, 10))
    m.l(BRAISE, T(bt(0.5, 0.1, 0.2, (0, 0, 0)), (0, -0.56, 0.12)))
    m.a(CUIVRE, prisme(14, [0.5, 0.65, 0.67, 0.62], [0.45, 0.6, 1.0, 1.15]))
    m.a(LAITON, cyl(0.68, 0.05, 14, 0.95))
    m.a(CUIVRE, prisme(14, [0.6, 0.45, 0.1], [1.15, 1.3, 1.4]))
    m.a(LAITON, cyl(0.06, 0.25, 6, 1.4))
    m.a(LAITON, T(prisme(6, [0.1, 0.0], [0, 0.1]), (0, 0, 1.65)))
    manometre(m, (0.45, -0.52, 1.05), 0.1)
    m.a(BOIS, L.membre((-0.3, 0.2, 1.2), (-0.7, 0.4, 1.7), 0.025, 0.025, 4))


def tableau_noir(m):
    """Tableau noir sur chevalet (2 x 0,7 x 2) : schéma d'un gant électrique à la craie."""
    for x in (-0.9, 0.9):
        m.a(BOIS, L.membre((x, -0.3, 0), (x, 0, 2.0), 0.04, 0.04, 4))
        m.a(BOIS, L.membre((x, 0.35, 0), (x, 0.02, 1.8), 0.03, 0.03, 4))
    m.a(BOIS, bc(1.9, 0.06, 1.2, (0, -0.12, 1.3), (-8, 0, 0)))
    m.a(NOIR, bc(1.75, 0.02, 1.05, (0, -0.16, 1.3), (-8, 0, 0)), f=0.75)
    for a, b in (((-0.5, 1.5), (-0.1, 1.6)), ((-0.1, 1.6), (0.1, 1.3)), ((0.1, 1.3), (-0.4, 1.1)), ((0.3, 1.5), (0.7, 1.1)), ((0.7, 1.1), (0.5, 0.95))):
        m.a(TOILE, L.membre((a[0], -0.18 - (a[1] - 1.3) * 0.14, a[1]), (b[0], -0.18 - (b[1] - 1.3) * 0.14, b[1]), 0.012, 0.012, 4), f=0.05)
    m.a(BOIS, bt(1.8, 0.12, 0.04, (0, -0.2, 0.72), (-8, 0, 0)))


def mannequin(m):
    """Mannequin d'entraînement : poteau, corps de toile rembourrée cerclé de laiton, tête ronde, cible peinte."""
    m.a(FER, cyl(0.3, 0.06, 8))
    m.a(BOIS, cyl(0.05, 1.0, 6, 0.06))
    m.a(CORDE, prisme(8, [0.22, 0.26, 0.24, 0.16], [0.7, 0.9, 1.25, 1.4]))
    for z in (0.85, 1.25):
        m.a(LAITON, cyl(0.265, 0.04, 8, z))
    m.a(CORDE, T(L.sphere(0.16, 8, 6), (0, 0, 1.55)))
    m.a(ROUGE, T(prisme(10, [0.12, 0.12], [0, 0.01]), (0, -0.25, 1.08), (90, 0, 0)), f=0.35)
    m.a(BOIS, cyl_x(0.03, 0.8, (0, 0, 1.3), 6))


def creuset(m):
    """Creuset de fonderie suspendu à un portique (1,6 x 1 x 2,4), métal en fusion (lueur), moules au sol."""
    for x in (-0.75, 0.75):
        m.a(FER, bt(0.15, 0.6, 2.3, (x, 0, 0)))
    m.a(FER, bt(1.65, 0.2, 0.15, (0, 0, 2.3)))
    m.a(FER, L.membre((0, 0, 2.3), (0, 0, 1.55), 0.02, 0.02, 4))
    m.a(ACIER, prisme(10, [0.2, 0.35, 0.38], [0.85, 1.0, 1.45]))
    m.a(LAITON, cyl(0.4, 0.05, 10, 1.4))
    m.l(FONTE, cyl(0.33, 0.02, 10, 1.43))
    m.a(FER, cyl_x(0.04, 0.9, (0, 0, 1.3), 6))
    for x in (-0.45, 0.45):
        m.a(FER, bt(0.4, 0.3, 0.12, (x, -0.55, 0)))
        m.l(FONTE, bt(0.3, 0.2, 0.02, (x, -0.55, 0.11)))


def pupitre_controle(m):
    """Pupitre de contrôle (2 x 0,9 x 1,4) : cadrans, leviers, voyants (lueurs), tuyaux qui partent au mur."""
    m.a(FER, bt(2.0, 0.8, 0.8, (0, 0, 0)))
    m.a(ACIER, bc(2.0, 0.6, 0.1, (0, -0.05, 0.95), (25, 0, 0)))
    m.a(LAITON, bc(2.04, 0.64, 0.04, (0, -0.05, 0.9), (25, 0, 0)))
    m.a(FER, bt(2.0, 0.3, 0.7, (0, 0.3, 0.8)))
    for k, x in enumerate((-0.7, -0.2, 0.3, 0.75)):
        manometre(m, (x, 0.13, 1.3), 0.11 if k % 2 else 0.14)
    for x in (-0.75, -0.55, -0.35, 0.4, 0.6):
        levier(m, (x, -0.15, 0.95), 0.22, 30 if x < 0 else -10)
    for k, x in enumerate((-0.1, 0.05, 0.2)):
        m.l(ARC if k == 1 else FEU, T(L.sphere(0.035, 6, 4), (x, -0.2, 0.97)))
    for x in (-0.8, 0.8):
        tuyau(m, (x, 0.35, 1.5), (x, 0.35, 2.4), 0.05, CUIVRE, 1)


def automate(m):
    """Automate gnome à moitié réparé, assis contre le mur (1 x 0,9 x 1,5) : corps de laiton ouvert, engrenages
    visibles, un bras posé à côté, une tête ronde à hublots."""
    m.a(FER, bt(0.9, 0.7, 0.12, (0, 0.1, 0)))
    m.a(LAITON, prisme(8, [0.32, 0.38, 0.34, 0.25], [0.12, 0.45, 0.9, 1.05]))
    m.a(NOIR, bt(0.3, 0.05, 0.4, (0, -0.33, 0.45)), f=0.9)               # ventre ouvert
    m.a(BRONZE, T(dents(0.12, 8, 0.04, 0.84), (-0.05, -0.32, 0.6), (90, 0, 0)))
    m.a(CUIVRE, T(dents(0.08, 7, 0.04, 0.84), (0.09, -0.33, 0.5), (90, 0, 0)))
    m.a(LAITON, T(L.sphere(0.24, 10, 7), (0, 0, 1.25)))
    for x in (-0.09, 0.09):
        m.a(VERRE, T(prisme(10, [0.06, 0.06], [0, 0.05]), (x, -0.2, 1.28), (90, 0, 0)))
    m.a(LAITON, L.membre((-0.38, 0, 0.9), (-0.48, -0.25, 0.4), 0.07, 0.06, 8))
    m.a(LAITON, L.membre((0.55, -0.4, 0.06), (0.95, -0.2, 0.08), 0.07, 0.06, 8))   # bras démonté au sol
    m.a(FER, T(L.sphere(0.08, 6, 4), (0.97, -0.2, 0.08)))
    for x in (-0.18, 0.18):
        m.a(LAITON, L.membre((x, -0.1, 0.15), (x, -0.65, 0.12), 0.08, 0.07, 8))
    m.a(FER, bt(0.45, 0.2, 0.15, (0.6, 0.2, 0)))                          # boîte à outils


def maquette_dirigeable(m):
    """Maquette du dirigeable sur une table (1,6 x 0,8 x 1,6)."""
    m.a(BOIS, bt(1.6, 0.8, 0.07, (0, 0, 0.75)))
    for x in (-0.7, 0.7):
        for y in (-0.32, 0.32):
            m.a(BOIS, bt(0.07, 0.07, 0.75, (x, y, 0)))
    m.a(LAITON, cyl(0.02, 0.35, 6, 0.82))
    m.a(TOILE, T(L.sphere(0.2, 12, 7, 3.2, 1, 1), (0, 0, 1.35)), f=0.15)
    for k in range(3):
        m.a(LAITON, T(L.tore(0.205, 0.012, 10, 4), (-0.35 + k * 0.35, 0, 1.35), (0, 90, 0)))
    m.a(BOIS_CLAIR, bt(0.45, 0.14, 0.1, (0, 0, 1.08)))
    m.a(ROUGE, T(prisme(3, [0.15, 0.15], [0, 0.02]), (-0.65, 0, 1.35), (90, 0, 0)), f=0.3)
    for s in (-1, 1):
        m.a(TOILE, bt(0.4, 0.3, 0.004, (0.2 * s, -0.15 * s, 0.82), (0, 0, 10 * s)), f=0.1)


def autel_etoiles(m):
    """Petit autel aux étoiles des villageois (1,4 x 0,6 x 1,3) : caisse drapée, étoiles de papier, bougies (lueur),
    souvenirs du village (panier, poupée de chiffon)."""
    m.a(BOIS, bt(1.2, 0.5, 0.7, (0, 0, 0)))
    m.a(VERT, bt(1.3, 0.55, 0.04, (0, 0, 0.7)))
    m.a(VERT, bt(1.3, 0.04, 0.4, (0, -0.28, 0.33)))
    for x, z, r in ((-0.3, 1.15, 0.12), (0.0, 1.25, 0.16), (0.3, 1.1, 0.1)):
        m.a(LAITON, T(L.etoile(r, r * 0.45, 0.02), (x, 0.15, z), (90, 0, 0)))
        m.a(CORDE, L.membre((x, 0.17, z + r), (x, 0.2, 1.6), 0.005, 0.005, 3))
    for x in (-0.45, -0.25, 0.2, 0.42):
        h = 0.12 + 0.05 * (x > 0)
        m.a(TOILE, T(cyl(0.03, h, 6), (x, -0.1, 0.74)), f=0.05)
        m.l(FEU, T(prisme(6, [0.018, 0.0], [0, 0.05]), (x, -0.1, 0.74 + h)))
    m.a(BOIS_CLAIR, T(prisme(8, [0.1, 0.13], [0, 0.12]), (0.05, 0.05, 0.74)))
    m.a(ROUGE, T(L.sphere(0.05, 6, 4), (0.5, 0.1, 0.8)), T(bt(0.06, 0.04, 0.1, (0, 0, 0)), (0.5, 0.1, 0.72)))


def panier_village(m):
    """Souvenirs du village : panier, couverture pliée, baluchon."""
    m.a(BOIS_CLAIR, prisme(10, [0.18, 0.24, 0.25], [0, 0.2, 0.25]))
    m.a(BOIS_CLAIR, T(L.tore(0.2, 0.02, 10, 4), (0, 0, 0.35), (90, 0, 0)))
    m.a(VERT, bt(0.6, 0.45, 0.16, (0.45, 0.1, 0), ch=0.04))
    m.a(TOILE, T(L.sphere(0.18, 8, 5, 1, 1, 0.8), (-0.35, 0.2, 0.14)))


def fioles_remede(m):
    """Table de soin : rangée de fioles du remède violet (lueur), bassine, linges."""
    m.a(BOIS, bt(1.2, 0.6, 0.06, (0, 0, 0.75)))
    for x in (-0.52, 0.52):
        for y in (-0.24, 0.24):
            m.a(BOIS, bt(0.06, 0.06, 0.75, (x, y, 0)))
    m.a(LAITON, bt(0.7, 0.2, 0.04, (-0.15, 0.1, 0.81)))
    for k in range(6):
        x = -0.45 + k * 0.12
        m.l(VIOLET_L, T(prisme(6, [0.035, 0.04, 0.02, 0.02], [0, 0.08, 0.12, 0.15]), (x, 0.1, 0.85)))
        m.a(BOIS_CLAIR, T(cyl(0.022, 0.03, 6), (x, 0.1, 1.0)))
    m.a(ACIER, T(prisme(10, [0.13, 0.17], [0, 0.08]), (0.35, -0.1, 0.81)))
    m.a(TOILE, bt(0.25, 0.2, 0.03, (0.35, 0.18, 0.81)))


def tas_charbon(m):
    m.a(CHARBON, prisme(9, [0.9, 0.7, 0.35, 0.0], [0, 0.25, 0.5, 0.6]))
    rnd = random.Random(21)
    for k in range(8):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0.6, 1.0); s = rnd.uniform(0.1, 0.18)
        m.a(CHARBON, bc(s, s, s, (math.cos(a) * d, math.sin(a) * d, s * 0.4), (rnd.uniform(0, 45), rnd.uniform(0, 45), 0), 0.02))
    m.a(FER, L.membre((0.3, -0.4, 0.05), (0.7, -0.9, 0.9), 0.02, 0.02, 4))
    m.a(FER, bc(0.22, 0.28, 0.04, (0.27, -0.35, 0.05), (0, 0, -40)))


def ardoise(m):
    """Ardoise d'inventaire au mur (1 x 0,8) avec craie."""
    m.a(BOIS, bt(1.0, 0.05, 0.8, (0, -0.025, 1.2)))
    m.a(NOIR, bt(0.9, 0.01, 0.7, (0, -0.055, 1.25)), f=0.75)
    for k in range(5):
        m.a(TOILE, bt(0.5 - 0.06 * (k % 3), 0.006, 0.025, (-0.1, -0.062, 1.8 - k * 0.12)), f=0.05)


def cordages(m):
    """Cordages et poulie qui pendent d'une potence de hangar (poteau 4 m)."""
    m.a(FER, bt(0.3, 0.3, 4.0, (0, 0, 0)))
    m.a(FER, bt(1.6, 0.2, 0.2, (0.65, 0, 3.8)))
    m.a(LAITON, cyl_y(0.15, 0.1, (1.3, 0, 3.55), 10))
    m.a(CORDE, L.membre((1.3, 0, 3.5), (1.3, 0, 0.6), 0.025, 0.025, 4))
    m.a(CORDE, L.membre((1.45, 0, 3.5), (1.5, 0, 1.6), 0.025, 0.025, 4))
    m.a(FER, T(L.tore(0.12, 0.03, 8, 4), (1.3, 0, 0.5), (90, 0, 0)))
    for k in range(4):
        m.a(CORDE, T(L.tore(0.35 - k * 0.02, 0.05, 12, 4), (0.4, -0.5, 0.05 + k * 0.09)))


def ancre(m):
    """Ancre de dirigeable posée au sol (1,8 m), chaîne."""
    m.a(FER, L.membre((0, 0, 0.12), (1.6, 0, 0.12), 0.08, 0.08, 6))
    m.a(FER, T(L.tore(0.12, 0.04, 8, 4), (1.75, 0, 0.12), (90, 0, 0)))
    m.a(FER, L.tube((0, -0.7, 0.1), (-0.25, 0, 0.1), (0, 0.7, 0.1), 0.07, 0.07, 6, 8))
    for s in (-1, 1):
        m.a(FER, T(prisme(3, [0.18, 0.0], [0, 0.25]), (0.05, s * 0.75, 0.1), (0, 90, -s * 30)))
    for k in range(6):
        m.a(ACIER, T(L.tore(0.08, 0.025, 6, 4), (1.95 + k * 0.13, 0.05 * (k % 2), 0.05), (90 * (k % 2), 0, 0)))


def porte_hangar(m):
    """Grandes portes du hangar, grandes ouvertes sur le ciel (cadre 10 x 7 contre le mur, ciel lumineux derrière)."""
    m.l(CIEL, bt(9.0, 0.1, 6.5, (0, 0.2, 0)))
    for x in (-4.8, 4.8):
        m.a(FER, bt(0.6, 0.6, 7.0, (x, 0, 0)))
    m.a(FER, bt(10.2, 0.6, 0.6, (0, 0, 6.6)))
    m.a(LAITON, bt(10.3, 0.7, 0.12, (0, 0, 6.5)))
    for s in (-1, 1):                                                      # battants repliés contre le mur intérieur
        for k in range(2):
            x = s * (5.5 + 0.25 * k)
            m.a(ACIER, bt(0.2, 2.3, 6.3, (x, -1.2 - 0.2 * k, 0.1)))
            m.a(LAITON, bt(0.24, 2.3, 0.12, (x, -1.2 - 0.2 * k, 3.0)))
    for x in (-3, -1, 1, 3):                                               # nuages lointains
        m.l(TOILE, T(L.sphere(0.6, 8, 5, 2, 0.3, 0.6), (x, 0.12, 4.5 + (x % 2) * 0.6)))


def lingots(m):
    """Moules à lingots et lingots refroidis."""
    for k in range(3):
        m.a(FER, bt(0.5, 0.25, 0.12, (0, -0.3 + k * 0.3, 0)))
        m.a(BRONZE, bt(0.4, 0.15, 0.05, (0, -0.3 + k * 0.3, 0.1)))
    for k in range(4):
        m.a(LAITON, bc(0.35, 0.12, 0.08, (0.55, -0.2 + k * 0.13, 0.04 + 0.08 * (k % 2))))



# ---------- Vie des ateliers (review du 17/12) : petits objets, modèles plus riches ----------
# Histoire : les gnomes ont fui dans la panique (travail laissé en plan, repas abandonnés, objets tombés) et les lutins
# de la magicienne campent dans les ateliers (paquetages, bougies, chopes, affiches). Pièces de bois en planches
# disjointes clouées, comme à l'étage 2 ; rien n'est tout à fait droit.

class Paquet:
    """Petit objet construit autour de l'origine (posé sur z = 0), à poser dans un modèle (position, lacet)."""
    def __init__(s): s.p = []

    def a(s, t, *bms, f=None):
        s.p += [(t, b, False, f) for b in bms]
        return s

    def l(s, t, *bms):
        s.p += [(t, b, True, None) for b in bms]
        return s

    def poser(s, m, pos=(0, 0, 0), yaw=0.0, rot=None):
        for t, b, lu, f in s.p:
            b2 = b.copy()
            T(b2, pos, rot if rot else (0, 0, yaw))
            if lu: m.l(t, b2)
            else: m.a(t, b2, f=f)


def boule(r, sub=1):
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=sub, radius=r)
    return b


def bosseler(bm, rnd, amp):
    for v in bm.verts:
        if v.co.length > 1e-4: v.co += v.co.normalized() * rnd.uniform(-amp, amp)
    return bm


def clou(pos):
    return T(B(0.03, 0.03, 0.02, 0.006), pos)


def planches(lg, prof, ep, rnd, n=None, axe='x', jeu=0.012):
    """Plateau de planches disjointes (le long de axe), posé sur z = 0, centré ; légèrement de travers."""
    n = n or max(2, int(round(prof / 0.2)))
    w = prof / n
    out = []
    for k in range(n):
        c = -prof / 2 + (k + 0.5) * w
        l = lg + rnd.uniform(-0.04, 0.03)
        b = B(l, w - jeu, ep * rnd.uniform(0.9, 1.05), min(0.008, ep * 0.25), centre_bas=True)
        T(b, (rnd.uniform(-0.02, 0.02), c, rnd.uniform(-0.004, 0.004)), (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.5, 0.5), rnd.uniform(-0.8, 0.8)))
        if axe == 'y': T(b, rot=(0, 0, 90))
        out.append(b)
    return out


def drap(w, l, ep, rnd, retombe=0.0, h_retombe=0.25, bosse=0.03, nx=7, ny=9):
    """Couverture froissée (w selon x, l selon y), dessus bosselé ; retombe : largeur qui pend de chaque côté (x)."""
    bm = bmesh.new()
    W = w + 2 * retombe
    haut, bas = [], []
    for j in range(ny + 1):
        rh, rb = [], []
        for i in range(nx + 1):
            x = -W / 2 + W * i / nx; y = -l / 2 + l * j / ny
            z = rnd.uniform(-bosse, bosse) * (0.4 if abs(x) > w / 2 else 1.0)
            if abs(x) > w / 2 + 1e-4:
                z -= h_retombe * (abs(x) - w / 2) / max(retombe, 1e-4)
                x = math.copysign(w / 2 + (abs(x) - w / 2) * 0.25, x)
            rh.append(bm.verts.new((x, y, z))); rb.append(bm.verts.new((x, y, z - ep)))
        haut.append(rh); bas.append(rb)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((haut[j][i], haut[j][i + 1], haut[j + 1][i + 1], haut[j + 1][i]))
            bm.faces.new((bas[j][i], bas[j + 1][i], bas[j + 1][i + 1], bas[j][i + 1]))
    bord = [(0, i) for i in range(nx)] + [(j, nx) for j in range(ny)] + [(ny, i) for i in range(nx, 0, -1)] + [(j, 0) for j in range(ny, 0, -1)]
    pts = [(0, i) for i in range(nx + 1)] + [(j, nx) for j in range(1, ny + 1)] + [(ny, i) for i in range(nx - 1, -1, -1)] + [(j, 0) for j in range(ny - 1, 0, -1)]
    for k in range(len(pts)):
        a, b = pts[k], pts[(k + 1) % len(pts)]
        try: bm.faces.new((haut[a[0]][a[1]], bas[a[0]][a[1]], bas[b[0]][b[1]], haut[b[0]][b[1]]))
        except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


# --- petits objets ---

def p_marteau():
    return Paquet().a(BOIS_CLAIR, bc(0.028, 0.26, 0.028, (0, 0, 0.016))).a(FER, bc(0.1, 0.042, 0.042, (0, 0.13, 0.022)))


def p_cle():
    k = Paquet().a(ACIER, bc(0.026, 0.22, 0.012, (0, 0, 0.007)))
    k.a(ACIER, T(L.tore(0.03, 0.01, 8, 4), (0, 0.12, 0.008)), T(L.tore(0.024, 0.009, 8, 4), (0, -0.12, 0.008)))
    return k


def p_tournevis():
    return Paquet().a(ROUGE, T(prisme(6, [0.016, 0.018, 0.014], [0, 0.07, 0.09]), (0, 0, 0.016), (90, 0, 0))).a(ACIER, cyl_y(0.005, 0.12, (0, 0.15, 0.016), 4))


def p_pince():
    k = Paquet()
    for s in (-1, 1):
        k.a(ROUGE, bc(0.018, 0.12, 0.014, (s * 0.02, -0.04, 0.008), (0, 0, s * 8)))
        k.a(ACIER, bc(0.012, 0.07, 0.012, (s * 0.006, 0.06, 0.008), (0, 0, -s * 6)))
    return k


def p_burette():
    """Burette d'huile (cuivre), long bec."""
    k = Paquet().a(CUIVRE, prisme(10, [0.06, 0.065, 0.06, 0.02], [0, 0.03, 0.08, 0.11]))
    k.a(LAITON, L.membre((0, 0, 0.1), (0.13, 0, 0.2), 0.008, 0.004, 5))
    k.a(LAITON, T(L.tore(0.03, 0.006, 8, 4), (-0.06, 0, 0.07), (90, 0, 0)))
    return k


def p_chope():
    k = Paquet().a(BOIS_CLAIR, prisme(8, [0.042, 0.045, 0.045, 0.04], [0, 0.01, 0.1, 0.11]))
    k.a(LAITON, cyl(0.047, 0.012, 8, 0.02), cyl(0.047, 0.012, 8, 0.085))
    k.a(BOIS_CLAIR, T(L.tore(0.03, 0.008, 8, 4), (0.05, 0, 0.06), (90, 0, 0)))
    return k


def p_bol(plein=True):
    k = Paquet().a(BOIS_CLAIR, prisme(8, [0.04, 0.07, 0.08, 0.075], [0, 0.015, 0.05, 0.055]))
    if plein: k.a(TOILE, cyl(0.07, 0.004, 8, 0.045), f=0.75)
    return k


def p_pain(rnd):
    return Paquet().a(BOIS_CLAIR, T(bosseler(boule(1, 1), rnd, 0.06), (0, 0, 0.04), (0, 0, rnd.uniform(0, 90)), (0.11, 0.065, 0.05)), f=0.15)


def p_bougie(h=0.12, r=0.025, flamme=True):
    k = Paquet().a(TOILE, cyl(r, h, 6), f=0.5)
    k.a(TOILE, T(prisme(6, [r * 1.8, r * 1.5, r * 0.9], [0, 0.006, 0.012]), (0, 0, 0)), f=0.6)   # cire coulée
    k.a(NOIR, cyl(0.003, 0.015, 4, h))
    if flamme: k.l(FEU, prisme(5, [0.0, 0.011, 0.0], [h + 0.012, h + 0.025, h + 0.055]))
    return k


def p_bougeoir(n=3, rnd=None):
    rnd = rnd or random.Random(2)
    k = Paquet().a(LAITON, prisme(8, [0.07, 0.07, 0.02, 0.02], [0, 0.012, 0.02, 0.05]))
    for i in range(n):
        a = i * 2 * math.pi / n
        p = (math.cos(a) * 0.045 if n > 1 else 0, math.sin(a) * 0.045 if n > 1 else 0, 0.05)
        for t, b, lu, f in p_bougie(rnd.uniform(0.05, 0.13), 0.016).p:
            T(b, p); k.p.append((t, b, lu, f))
    return k


def p_livre(teinte, ouvert=False, ep=0.035):
    k = Paquet()
    if ouvert:
        for s in (-1, 1):
            k.a(teinte, bc(0.11, 0.15, 0.008, (s * 0.056, 0, 0.004), (0, -s * 5, 0)))
            k.a(TOILE, bc(0.1, 0.14, 0.012, (s * 0.052, 0, 0.012), (0, -s * 5, 0)), f=0.08)
    else:
        k.a(teinte, bt(0.15, 0.2, ep, (0, 0, 0)))
        k.a(TOILE, bt(0.135, 0.19, ep * 0.75, (0.01, 0, ep * 0.12), droit=True), f=0.1)
    return k


def p_livre_debout(teinte, h=0.2, ep=0.04):
    return Paquet().a(teinte, bt(ep, 0.15, h, (0, 0, 0))).a(TOILE, bt(ep * 0.8, 0.14, h * 0.94, (0, -0.008, 0.005), droit=True), f=0.5)


def p_rouleau(l=0.4, r=0.03, teinte=BLEU_PLAN):
    return Paquet().a(teinte, cyl_x(r, l, (0, 0, r), 8)).a(ROUGE, cyl_x(r * 1.15, 0.015, (0.05, 0, r), 8))


def p_feuille(rnd, teinte=TOILE, w=0.21, l=0.28):
    return Paquet().a(teinte, T(B(w, l, 0.004), (0, 0, 0.003), (rnd.uniform(-3, 3), rnd.uniform(-3, 3), rnd.uniform(0, 360))), f=rnd.uniform(0.35, 0.65))


def p_engrenage(r=0.1, teinte=BRONZE, n=9):
    return Paquet().a(teinte, dents(r, n, 0.035, 0.82)).a(FER, cyl(r * 0.25, 0.045, 6))


def p_ressort(r=0.04, h=0.14):
    k = Paquet()
    for i in range(6):
        k.a(ACIER, T(L.tore(r, 0.006, 8, 3), (0, 0, 0.01 + i * h / 6), (6 if i % 2 else -6, 0, 0)))
    return k


def p_boulons(rnd, n=7, rayon=0.12):
    k = Paquet()
    for i in range(n):
        p = (rnd.uniform(-rayon, rayon), rnd.uniform(-rayon, rayon), 0.008)
        k.a(rnd.choice([ACIER, LAITON]), T(prisme(6, [0.014, 0.014], [0, 0.016]), p, (90 if i % 3 == 0 else 0, 0, rnd.uniform(0, 60))))
    return k


def p_bocal(rnd, contenu=LAITON):
    k = Paquet().a(VERRE, prisme(8, [0.05, 0.055, 0.055, 0.045], [0, 0.01, 0.12, 0.13]), f=0.6)
    k.a(contenu, cyl(0.046, 0.06, 8, 0.008), f=0.5)
    k.a(LAITON, cyl(0.048, 0.025, 8, 0.13))
    return k


def p_sac(rnd, h=0.5):
    k = Paquet().a(CORDE, T(bosseler(boule(1, 2), rnd, 0.07), (0, 0, h * 0.42), (0, 0, rnd.uniform(0, 90)), (h * 0.5, h * 0.42, h * 0.48)))
    k.a(CORDE, T(prisme(6, [h * 0.12, h * 0.09, h * 0.16], [0, h * 0.12, h * 0.2]), (0, 0, h * 0.82)), f=0.5)
    k.a(CORDE, cyl(h * 0.13, h * 0.04, 6, h * 0.86))
    return k


def p_tabouret(renverse=False):
    k = Paquet()
    k.a(BOIS, cyl(0.17, 0.045, 8, 0.42))
    for i in range(3):
        a = i * 2 * math.pi / 3
        k.a(BOIS, L.membre((math.cos(a) * 0.11, math.sin(a) * 0.11, 0.42), (math.cos(a) * 0.17, math.sin(a) * 0.17, 0), 0.022, 0.02, 5))
    k.a(BOIS, T(L.tore(0.135, 0.01, 8, 3), (0, 0, 0.16)))
    if renverse:
        for t, b, lu, f in k.p: T(b, (0, 0, -0.23)); T(b, (0, 0, 0.17), (90, 0, 20))
    return k


def p_lanterne(allumee=True):
    k = Paquet().a(FER, prisme(6, [0.08, 0.08], [0, 0.03]), prisme(6, [0.085, 0.05, 0.0], [0.2, 0.25, 0.27]))
    for i in range(6):
        a = i * math.pi / 3
        k.a(FER, bt(0.012, 0.012, 0.18, (math.cos(a) * 0.075, math.sin(a) * 0.075, 0.025), droit=True))
    if allumee: k.l(AMPOULE, prisme(6, [0.065, 0.065], [0.03, 0.2]))
    else: k.a(VERRE, prisme(6, [0.065, 0.065], [0.03, 0.2]), f=0.7)
    k.a(FER, T(L.tore(0.035, 0.008, 8, 3), (0, 0, 0.3), (90, 0, 0)))
    return k


def p_doudou(rnd):
    """Peluche de gnome oubliée dans la fuite (bonnet rouge, barbe)."""
    k = Paquet().a(TOILE, T(bosseler(boule(1, 1), rnd, 0.04), (0, 0, 0.07), (0, 0, 0), (0.07, 0.06, 0.08)), f=0.35)
    k.a(TOILE, T(boule(0.05, 1), (0, -0.01, 0.17)), f=0.2)
    k.a(TOILE, T(prisme(6, [0.04, 0.02, 0.0], [0, 0.04, 0.06]), (0, -0.04, 0.15), (60, 0, 0)), f=0.02)
    k.a(ROUGE, prisme(7, [0.052, 0.03, 0.0], [0.19, 0.25, 0.31], decal=[(0, 0), (0, 0.01), (0, 0.04)]))
    for s in (-1, 1): k.a(TOILE, T(boule(0.025, 1), (s * 0.07, -0.01, 0.1)), f=0.35)
    return k


# --- modèles « vie » (dossier Vie) ---

def vie_outils_sol(m):
    """Outils et pièces tombés au sol dans la fuite : marteau, clé, boulons, engrenage, ressort, feuille de plan."""
    rnd = random.Random(31)
    p_feuille(rnd, BLEU_PLAN, 0.3, 0.4).poser(m, (0.05, 0.05, 0))
    p_marteau().poser(m, (-0.25, 0.1, 0.004), 35)
    p_cle().poser(m, (0.2, -0.15, 0.004), -60)
    p_boulons(rnd, 9, 0.18).poser(m, (0.05, -0.05, 0))
    p_engrenage(0.11).poser(m, (0.3, 0.22, 0))
    p_ressort().poser(m, (-0.3, -0.22, 0.045), rot=(90, 0, 30))
    p_tournevis().poser(m, (-0.05, 0.3, 0), 100)


def vie_bougies(m):
    """Bougies posées au sol par les lutins (camp) : trois bougies et un bougeoir renversé."""
    rnd = random.Random(5)
    for (x, y, h) in ((0, 0, 0.16), (0.09, 0.05, 0.1), (-0.06, 0.08, 0.07), (0.05, -0.09, 0.12)):
        p_bougie(h, rnd.uniform(0.022, 0.03)).poser(m, (x, y, 0))
    k = p_bougeoir(1); k.p = [e for e in k.p if not e[2]]
    k.poser(m, (-0.22, -0.1, 0.07), rot=(90, 0, 40))


def vie_repas(m):
    """Repas abandonné sur une caisse : chopes (une renversée), bols, pain entamé, bougie."""
    rnd = random.Random(8)
    for b in planches(0.62, 0.5, 0.03, rnd, 3): m.a(BOIS, T(b, (0, 0, 0.42)))
    for x in (-0.27, 0.27):
        for y in (-0.2, 0.2): m.a(BOIS, bt(0.05, 0.05, 0.42, (x, y, 0)))
    m.a(BOIS, bt(0.5, 0.04, 0.05, (0, -0.2, 0.14)), bt(0.5, 0.04, 0.05, (0, 0.2, 0.14)))
    z = 0.45
    p_chope().poser(m, (-0.18, -0.1, z))
    p_chope().poser(m, (0.2, 0.12, z), rot=(0, 90, 30))
    p_bol().poser(m, (0.05, -0.08, z))
    p_bol(False).poser(m, (-0.12, 0.13, z))
    p_pain(rnd).poser(m, (0.13, -0.14, z))
    p_bougie(0.08).poser(m, (-0.02, 0.15, z))
    p_chope().poser(m, (0.38, -0.25, 0), rot=(0, 90, -50))


def vie_papiers(m):
    """Plans et feuilles éparpillés, un rouleau défait, un livre ouvert."""
    rnd = random.Random(12)
    for i in range(7):
        p_feuille(rnd, BLEU_PLAN if i % 2 else TOILE).poser(m, (rnd.uniform(-0.45, 0.45), rnd.uniform(-0.35, 0.35), 0.001 * i))
    p_rouleau(0.5).poser(m, (0.2, 0.3, 0), 20)
    p_livre(ROUGE, True).poser(m, (-0.3, -0.25, 0.01), 15)


def vie_paquetage(m):
    """Couchage d'un lutin : paillasse roulée, sac à dos, gamelle et bougie, couverture."""
    rnd = random.Random(21)
    m.a(VERT, T(drap(0.7, 1.5, 0.03, rnd, 0, bosse=0.02), (0, 0, 0.04)))
    m.a(TOILE, T(cyl_x(0.11, 0.7, (0, 0, 0), 8), (0, 0.78, 0.11)), f=0.6)
    m.a(CORDE, cyl_x(0.115, 0.03, (-0.2, 0.78, 0.11), 8), cyl_x(0.115, 0.03, (0.2, 0.78, 0.11), 8))
    p_sac(rnd, 0.45).poser(m, (0.55, 0.6, 0))
    p_bol(False).poser(m, (0.5, -0.1, 0))
    p_chope().poser(m, (0.5, 0.12, 0))
    p_bougie(0.07).poser(m, (-0.5, 0.55, 0))


def vie_tabouret(m): p_tabouret().poser(m)
def vie_tabouret_renverse(m): p_tabouret(True).poser(m)


def vie_seau_balai(m):
    m.a(BOIS_CLAIR, prisme(10, [0.15, 0.17], [0, 0.32]))
    m.a(FER, cyl(0.155, 0.025, 10, 0.05), cyl(0.172, 0.025, 10, 0.27))
    m.a(TOILE, cyl(0.15, 0.01, 10, 0.24), f=0.6)
    m.a(FER, L.tube((-0.16, 0, 0.3), (0, 0, 0.5), (0.16, 0, 0.3), 0.008, 0.008, 5, 8))
    m.a(BOIS_CLAIR, L.membre((0.25, 0.1, 0.05), (0.32, 0.25, 1.35), 0.018, 0.018, 6))
    m.a(CORDE, T(prisme(8, [0.06, 0.12, 0.02], [0, 0.22, 0.3], rx=1.0, ry=0.55), (0.24, 0.08, 0.0), (-6, 4, 20)))


def vie_feu_camp(m):
    """Feu de camp des lutins : cercle de pierres, bûches, braises, marmite sur trépied."""
    rnd = random.Random(9)
    for i in range(9):
        a = i * 2 * math.pi / 9
        m.a(PIERRE, T(bosseler(boule(1, 1), rnd, 0.15), (math.cos(a) * 0.45, math.sin(a) * 0.45, 0.06), (0, 0, rnd.uniform(0, 90)), (0.11, 0.09, 0.08)))
    for i in range(4):
        a = i * math.pi / 2 + 0.3
        m.a(BOIS, L.membre((math.cos(a) * 0.3, math.sin(a) * 0.3, 0.04), (math.cos(a) * 0.03, math.sin(a) * 0.03, 0.2), 0.045, 0.035, 6))
    m.l(BRAISE, T(bosseler(boule(1, 1), rnd, 0.1), (0, 0, 0.03), (0, 0, 0), (0.25, 0.25, 0.04)))
    m.l(FEU, prisme(6, [0.13, 0.08, 0.0], [0.05, 0.2, 0.42]))
    for i in range(3):
        a = i * 2 * math.pi / 3
        m.a(FER, L.membre((math.cos(a) * 0.5, math.sin(a) * 0.5, 0), (0, 0, 0.95), 0.015, 0.015, 4))
    m.a(FER, L.membre((0, 0, 0.95), (0, 0, 0.62), 0.006, 0.006, 4))
    m.a(FER, prisme(10, [0.08, 0.16, 0.17, 0.15], [0.32, 0.38, 0.52, 0.6]))
    m.a(FER, T(L.tore(0.15, 0.008, 10, 3), (0, 0, 0.62), (0, 0, 0)))


def vie_corde_linge(m):
    """Corde à linge des lutins tendue entre deux perches (2,4 m) : chemises, chaussettes, bonnet."""
    rnd = random.Random(17)
    for x in (-1.2, 1.2):
        m.a(BOIS, L.membre((x, 0, 0), (x * 0.98, 0, 1.75), 0.035, 0.03, 6))
        m.a(BOIS, bt(0.3, 0.3, 0.06, (x, 0, 0)))
    m.a(CORDE, L.tube((-1.2, 0, 1.7), (0, 0, 1.55), (1.2, 0, 1.7), 0.008, 0.008, 4, 10))
    x = -0.95
    for i, (w, h, t) in enumerate(((0.36, 0.45, TOILE), (0.12, 0.25, ROUGE), (0.4, 0.5, VERT), (0.12, 0.25, TOILE), (0.32, 0.3, BLEU_PLAN), (0.15, 0.2, ROUGE))):
        z = 1.55 + 0.15 * ((x + w / 2) / 1.2) ** 2
        pan = drap(w, h, 0.01, rnd, 0, bosse=0.015, nx=3, ny=4)
        m.a(t, T(pan, (x + w / 2, 0, z - h / 2), (90, 0, rnd.uniform(-4, 4))), f=rnd.uniform(0.2, 0.45) if t in (TOILE,) else None)
        m.a(BOIS_CLAIR, bc(0.02, 0.02, 0.06, (x + 0.04, 0, z)), bc(0.02, 0.02, 0.06, (x + w - 0.04, 0, z)))
        x += w + 0.08


def vie_horloge_murale(m):
    """Horloge murale gnome (mur en +y) : cadran, engrenages apparents, balancier (partie « Balancier »)."""
    m.a(BOIS, bt(0.6, 0.12, 1.1, (0, 0.06, 0.9)))
    m.a(BOIS, T(prisme(4, [0.45, 0.0], [0, 0.25], rot=math.pi / 4, ry=0.25), (0, 0.06, 2.0)))
    m.a(LAITON, T(prisme(16, [0.25, 0.25, 0.22], [0, 0.03, 0.04]), (0, -0.0, 1.65), (90, 0, 0)))
    m.a(CADRAN, T(prisme(16, [0.21, 0.21], [0, 0.045]), (0, 0.0, 1.65), (90, 0, 0)))
    for i in range(12):
        a = i * math.pi / 6
        m.a(NOIR, bc(0.012, 0.01, 0.04, (math.cos(a) * 0.17, -0.05, 1.65 + math.sin(a) * 0.17), (0, -math.degrees(a) + 90, 0), droit=True))
    m.a(NOIR, bc(0.015, 0.01, 0.15, (0.03, -0.06, 1.7), (0, -25, 0)), bc(0.012, 0.01, 0.1, (-0.03, -0.06, 1.62), (0, 60, 0)))
    engrenage_mur(m, 0.12, 9, (-0.2, -0.01, 1.2), 0.03, BRONZE)
    engrenage_mur(m, 0.08, 7, (0.14, -0.01, 1.12), 0.03, LAITON)
    m.a(NOIR, bt(0.46, 0.04, 0.7, (0, 0.0, 0.95)), f=0.85)
    b = m.partie("Balancier", (0, -0.03, 1.45))
    b.a(LAITON, L.membre((0, -0.03, 1.45), (0, -0.03, 1.05), 0.01, 0.01, 4))
    b.a(LAITON, T(prisme(12, [0.08, 0.08], [0, 0.025]), (0, -0.02, 1.0), (90, 0, 0)))


def vie_outils_mur(m):
    """Panneau à outils au mur (1,4 m) : planches, outils accrochés, silhouettes peintes des outils manquants."""
    rnd = random.Random(23)
    for b in planches(1.4, 0.9, 0.04, rnd, 4): m.a(BOIS, T(b, (0, 0.02, 1.3), (90, 0, 0)))
    m.a(BOIS, bt(1.5, 0.08, 0.06, (0, 0.0, 0.85)), bt(1.5, 0.08, 0.06, (0, 0.0, 1.72)))
    x = -0.55
    for i, f in enumerate((p_marteau, p_cle, p_pince, p_tournevis, p_marteau, None, p_cle)):
        if f is None:
            m.a(NOIR, bc(0.06, 0.01, 0.26, (x, -0.025, 1.3)), f=0.7)   # outil manquant (emporté)
        else:
            f().poser(m, (x, -0.04, 1.32), rot=(90, 0, rnd.uniform(-8, 8)))
        m.a(FER, cyl_y(0.008, 0.06, (x, -0.02, 1.46), 4))
        x += 0.18
    m.a(BOIS, bt(1.3, 0.2, 0.03, (0, -0.1, 1.0)))
    p_bocal(rnd).poser(m, (-0.4, -0.1, 1.03))
    p_bocal(rnd, CUIVRE).poser(m, (-0.25, -0.1, 1.03))
    p_burette().poser(m, (0.3, -0.1, 1.03), 160)


def vie_etagere_murale(m):
    """Petite étagère murale (1 m) : bocaux de vis, livres, lanterne, plante en pot desséchée."""
    rnd = random.Random(27)
    for z in (1.1, 1.55):
        m.a(BOIS, bt(1.0, 0.25, 0.04, (0, -0.1, z)))
        for x in (-0.4, 0.4):
            m.a(FER, bt(0.03, 0.22, 0.03, (x, -0.09, z - 0.06)))
            m.a(FER, L.membre((x, -0.18, z - 0.03), (x, -0.005, z - 0.2), 0.01, 0.01, 4))
    for i, x in enumerate((-0.38, -0.25, -0.12)):
        p_bocal(rnd, [LAITON, CUIVRE, ACIER][i]).poser(m, (x, -0.1, 1.14))
    p_lanterne(False).poser(m, (0.3, -0.1, 1.14))
    for i in range(5):
        p_livre_debout([ROUGE, BLEU_PLAN, VERT, BOIS, ROUGE][i], 0.2 - 0.015 * (i % 3)).poser(m, (-0.4 + i * 0.05, -0.1, 1.59), rot=(0, -12 if i == 4 else 0, 0))
    m.a(BOIS_CLAIR, prisme(8, [0.045, 0.06, 0.06], [1.59, 1.6, 1.7]))
    for i in range(4):
        a = i * math.pi / 2
        m.a(BOIS_CLAIR, L.membre((0.2, -0.1, 1.72), (0.2 + math.cos(a) * 0.1, -0.1 + math.sin(a) * 0.08, 1.85 - i * 0.02), 0.006, 0.003, 3))


def vie_affiche(m):
    """Affiche des lutins collée au mur : portrait de la magicienne et étoile (violet), coins déchirés."""
    rnd = random.Random(33)
    m.a(TOILE, T(B(0.6, 0.012, 0.85), (0, -0.006, 1.5), (0, rnd.uniform(-3, 3), 0)), f=0.4)
    m.a(VIOLET, bc(0.5, 0.01, 0.12, (0, -0.014, 1.82)))
    m.a(VIOLET, T(prisme(3, [0.18, 0.0], [0, 0.01], rot=math.pi / 2), (0, -0.014, 1.5), (90, 0, 0)))
    m.a(TOILE, T(boule(0.06, 1), (0, -0.015, 1.55), (0, 0, 0), (1, 0.15, 1)), f=0.4)
    m.a(LAITON, T(L.etoile(0.07, 0.03, 0.01), (0, -0.016, 1.68), (90, 0, 0)))
    m.a(NOIR, bc(0.45, 0.01, 0.03, (0, -0.014, 1.25)), bc(0.35, 0.01, 0.025, (0, -0.014, 1.19)))
    m.a(TOILE, T(prisme(3, [0.08, 0.0], [0, 0.008]), (0.28, -0.03, 1.1), (80, 0, 10)), f=0.25)   # coin décollé


# --- modèles refaits plus riches ---

def etabli(m):
    """Établi gnome (1,8 x 0,8 x 0,9) : plateau de planches, pieds renforcés d'équerres, étau, panneau à outils,
    horloge démontée en cours de réparation (travail laissé en plan), lampe à pince, tiroirs, tabouret."""
    rnd = random.Random(41)
    for b in planches(1.85, 0.8, 0.07, rnd, 4): m.a(BOIS, T(b, (0, 0, 0.83)))
    for x in (-0.82, 0.82):
        for y in (-0.32, 0.32):
            m.a(BOIS, bt(0.1, 0.1, 0.83, (x, y, 0)))
            m.a(LAITON, bt(0.115, 0.115, 0.06, (x, y, 0.72), droit=True))
            m.a(FER, bt(0.115, 0.115, 0.04, (x, y, 0), droit=True))
    for b in planches(1.6, 0.65, 0.035, rnd, 3): m.a(BOIS, T(b, (0, 0, 0.22)))
    for y in (-0.34, 0.34): m.a(BOIS, bt(1.6, 0.05, 0.07, (0, y, 0.6)))
    # tiroirs (un ouvert)
    m.a(BOIS, bt(0.55, 0.6, 0.18, (0.5, 0.02, 0.62)))
    m.a(BOIS_CLAIR, bt(0.24, 0.5, 0.12, (0.36, -0.2, 0.64)))
    m.a(LAITON, cyl_y(0.018, 0.03, (0.36, -0.46, 0.7), 6), cyl_y(0.018, 0.03, (0.64, -0.33, 0.7), 6))
    p_boulons(rnd, 5, 0.06).poser(m, (0.36, -0.2, 0.66))
    # étau
    m.a(FER, bt(0.24, 0.16, 0.1, (-0.68, -0.3, 0.9)), bt(0.08, 0.18, 0.16, (-0.6, -0.3, 0.9)), bt(0.08, 0.18, 0.16, (-0.76, -0.3, 0.9)))
    m.a(LAITON, cyl_y(0.018, 0.34, (-0.68, -0.48, 0.97), 6), cyl_x(0.012, 0.18, (-0.68, -0.64, 0.97), 6))
    # horloge démontée : boîtier ouvert, engrenages étalés, ressort, loupe, plan
    p_feuille(rnd, BLEU_PLAN, 0.42, 0.32).poser(m, (0.05, -0.05, 0.9))
    m.a(LAITON, T(prisme(14, [0.16, 0.16, 0.14], [0, 0.06, 0.07]), (-0.1, 0.05, 0.9)))
    m.a(CADRAN, T(prisme(14, [0.13, 0.13], [0, 0.065]), (-0.1, 0.05, 0.905)))
    for i, (r, t) in enumerate(((0.07, BRONZE), (0.05, LAITON), (0.09, BRONZE), (0.04, LAITON))):
        p_engrenage(r, t, 7 + i).poser(m, (0.12 + 0.13 * i, -0.15 + 0.08 * (i % 2), 0.905))
    p_ressort(0.03, 0.08).poser(m, (0.3, 0.12, 0.905), rot=(90, 0, 60))
    p_marteau().poser(m, (-0.35, -0.12, 0.905), 75)
    p_pince().poser(m, (0.55, -0.2, 0.905), -30)
    p_burette().poser(m, (0.72, 0.05, 0.905), 200)
    p_chope().poser(m, (-0.4, 0.17, 0.905))
    p_bougie(0.06).poser(m, (0.65, 0.22, 0.905))
    # lampe à pince (bras articulé, abat-jour, ampoule)
    m.a(FER, bt(0.08, 0.1, 0.06, (-0.86, 0.2, 0.9)))
    m.a(LAITON, L.membre((-0.86, 0.2, 0.95), (-0.8, 0.12, 1.45), 0.014, 0.014, 6), L.membre((-0.8, 0.12, 1.45), (-0.55, 0.0, 1.38), 0.012, 0.012, 6))
    m.a(LAITON, T(prisme(8, [0.03, 0.11, 0.12], [0, 0.1, 0.11]), (-0.52, -0.01, 1.4), (180, 0, 0)))
    m.l(AMPOULE, T(L.sphere(0.04, 8, 5), (-0.52, -0.01, 1.3)))
    # panneau à outils en planches, outils accrochés
    for b in planches(1.85, 0.7, 0.035, rnd, 3): m.a(BOIS, T(b, (0, 0.38, 1.25), (90, 0, 0)))
    for x in (-0.88, 0.88): m.a(BOIS, bt(0.08, 0.08, 0.75, (x, 0.36, 0.88)))
    for i, (x, f) in enumerate(((-0.35, p_cle), (-0.15, p_marteau), (0.1, p_tournevis), (0.28, p_pince), (0.5, p_cle))):
        f().poser(m, (x, 0.33, 1.28), rot=(90, 0, rnd.uniform(-10, 10)))
        m.a(FER, cyl_y(0.007, 0.05, (x, 0.34, 1.42), 4))
    p_feuille(rnd, TOILE, 0.2, 0.26).poser(m, (0.72, 0.335, 1.3), rot=(90, 0, 4))
    p_feuille(rnd, BLEU_PLAN, 0.26, 0.2).poser(m, (-0.7, 0.335, 1.35), rot=(90, 0, -6))
    # sous le plateau : caisse à outils, engrenage, chiffon ; tabouret devant
    m.a(ROUGE, bt(0.4, 0.22, 0.18, (-0.45, 0.05, 0.255)))
    m.a(FER, L.tube((-0.6, 0.05, 0.43), (-0.45, 0.05, 0.52), (-0.3, 0.05, 0.43), 0.01, 0.01, 4, 6))
    p_engrenage(0.14).poser(m, (0.25, 0.1, 0.255), rot=(70, 0, 20))
    p_tabouret().poser(m, (0.15, -0.68, 0))


def etagere_pieces(m):
    """Étagère de pièces détachées (2 x 0,5 x 2,2) : montants de bois et équerres de laiton, tiroirs étiquetés,
    bocaux de vis, engrenages, ressorts, plans roulés, lanterne ; des pièces tombées au pied (fuite)."""
    rnd = random.Random(14)
    for x in (-0.95, 0.95):
        for y in (-0.21, 0.21):
            m.a(BOIS, bt(0.07, 0.07, 2.2, (x, y, 0)))
    for z in (0.1, 0.62, 1.12, 1.62, 2.12):
        for b in planches(1.95, 0.48, 0.04, rnd, 2): m.a(BOIS, T(b, (0, 0, z)))
        for x in (-0.95, 0.95): m.a(LAITON, bt(0.09, 0.09, 0.05, (x, -0.21, z - 0.01), droit=True))
    m.a(BOIS, L.membre((-0.92, 0.23, 0.15), (0.92, 0.23, 2.05), 0.022, 0.022, 4), L.membre((0.92, 0.23, 0.15), (-0.92, 0.23, 2.05), 0.022, 0.022, 4))
    m.a(NOIR, bt(1.9, 0.02, 2.1, (0, 0.24, 0.1)), f=0.7)
    for z in (0.14, 0.66, 1.16, 1.66):
        x = -0.85
        while x < 0.72:
            c = rnd.random()
            if c < 0.28:      # rangée de tiroirs étiquetés
                for j in range(2):
                    m.a(BOIS_CLAIR, bt(0.3, 0.36, 0.17, (x + 0.15, 0, z + j * 0.18)))
                    m.a(TOILE, bt(0.1, 0.01, 0.045, (x + 0.15, -0.18, z + j * 0.18 + 0.1)), f=0.1)
                    m.a(LAITON, cyl_y(0.014, 0.025, (x + 0.15, -0.19, z + j * 0.18 + 0.05), 6))
                x += 0.33
            elif c < 0.48:    # bocaux de vis
                for j in range(2):
                    p_bocal(rnd, rnd.choice([LAITON, CUIVRE, ACIER])).poser(m, (x + 0.06 + j * 0.12, rnd.uniform(-0.08, 0.08), z))
                x += 0.26
            elif c < 0.66:    # engrenages debout
                r = rnd.uniform(0.11, 0.17)
                p_engrenage(r, rnd.choice([BRONZE, LAITON])).poser(m, (x + r, 0.05, z + r), rot=(80, 0, rnd.uniform(-10, 10)))
                x += 2 * r + 0.04
            elif c < 0.8:     # plans roulés
                for j in range(3):
                    p_rouleau(0.42, 0.03, BLEU_PLAN if j != 1 else TOILE).poser(m, (x + 0.08, -0.06 + 0.06 * j, z + (0.055 if j == 1 else 0)), 90)
                x += 0.2
            elif c < 0.9:     # ressorts et boulons
                p_ressort().poser(m, (x + 0.06, 0, z)); p_boulons(rnd, 5, 0.06).poser(m, (x + 0.2, 0, z)); x += 0.3
            else:             # livres
                for j in range(4):
                    p_livre_debout(rnd.choice([ROUGE, BLEU_PLAN, VERT]), rnd.uniform(0.2, 0.26)).poser(m, (x + 0.03 + j * 0.05, 0, z), rot=(0, -15 if j == 3 else 0, 0))
                x += 0.24
    p_lanterne(False).poser(m, (0.6, 0, 2.16))
    p_sac(rnd, 0.35).poser(m, (-0.6, 0, 2.16))
    # pièces tombées au pied
    p_engrenage(0.12).poser(m, (0.35, -0.45, 0), rot=(4, 6, 30))
    p_boulons(rnd, 6, 0.15).poser(m, (-0.2, -0.42, 0))
    p_bocal(rnd).poser(m, (-0.5, -0.45, 0.05), rot=(90, 0, 70))


def caisse(m, grenades=False):
    """Caisse gnome (0,9 x 0,7 x 0,6) en planches clouées, coins de laiton, poignées de corde, engrenage peint au
    pochoir ; grenades : couvercle ouvert, paille et grenades à mèche."""
    rnd = random.Random(55 if grenades else 51)
    for z in (0.0, 0.2, 0.4):
        for s in (-1, 1):
            m.a(BOIS, T(B(0.86, 0.035, 0.185, 0.008, centre_bas=True), (rnd.uniform(-0.01, 0.01), s * 0.33, z + 0.005), (0, rnd.uniform(-0.8, 0.8), 0)))
            m.a(BOIS, T(B(0.035, 0.63, 0.185, 0.008, centre_bas=True), (s * 0.43, rnd.uniform(-0.01, 0.01), z + 0.005), (rnd.uniform(-0.8, 0.8), 0, 0)))
    m.a(BOIS, bt(0.84, 0.64, 0.03, (0, 0, 0.0), droit=True))
    for x in (-0.43, 0.43):
        for y in (-0.33, 0.33):
            m.a(BOIS, bt(0.07, 0.07, 0.6, (x, y, 0)))
            m.a(LAITON, bt(0.085, 0.085, 0.08, (x, y, 0.53), droit=True), bt(0.085, 0.085, 0.06, (x, y, 0.0), droit=True))
            for z in (0.1, 0.3, 0.5): m.a(NOIR, clou((x * 0.93, y * 1.07, z)))
    for s in (-1, 1):
        m.a(CORDE, T(L.tore(0.07, 0.012, 8, 3), (s * 0.455, 0, 0.42), (0, 90, 0)))
    m.a(TOILE, T(dents(0.1, 8, 0.004, 0.8), (0.05, -0.352, 0.3), (90, 0, 0)), f=0.3)      # pochoir
    m.a(TOILE, bt(0.26, 0.004, 0.05, (-0.22, -0.352, 0.14), droit=True), f=0.3)
    if grenades:
        m.a(CORDE, T(bosseler(boule(1, 1), rnd, 0.1), (0, 0, 0.52), (0, 0, 0), (0.38, 0.28, 0.07)))
        for x in (-0.24, 0.0, 0.24):
            for y in (-0.13, 0.13):
                m.a(FER, T(L.sphere(0.09, 8, 5), (x + rnd.uniform(-0.02, 0.02), y, 0.6)))
                m.a(LAITON, cyl(0.03, 0.03, 6, 0.68), )
                m.l(ARC, T(cyl(0.012, 0.05, 4), (x, y, 0.7)))
        for b in planches(0.9, 0.7, 0.03, rnd, 4): m.a(BOIS, T(b, (0, 0.36, 0.6), (-75, 0, 0)))
    else:
        for b in planches(0.9, 0.7, 0.03, rnd, 4): m.a(BOIS, T(b, (0, 0, 0.6)))
        for x in (-0.3, 0.3): m.a(BOIS, bt(0.08, 0.66, 0.02, (x, 0, 0.63)))


def lit(m):
    """Lit de camp d'un lutin : paillasse bosselée, couverture froissée qui retombe, oreiller, malle à sangles,
    sac à dos, bottes, petite caisse de chevet avec bougie et chope, peluche de gnome trouvée sur place."""
    rnd = random.Random(61)
    for sx in (-1, 1):
        m.a(BOIS, bc(0.06, 1.95, 0.06, (sx * 0.37, 0, 0.42)))
        for sy in (-1, 1):
            m.a(BOIS, L.membre((sx * 0.37, sy * 0.85, 0.0), (-sx * 0.3, sy * 0.85, 0.42), 0.025, 0.025, 5))
    m.a(TOILE, T(bosseler(adoucir_boite(0.72, 1.82, 0.1), rnd, 0.012), (0, 0, 0.47)), f=0.45)
    m.a(VERT, T(drap(0.74, 1.15, 0.025, rnd, 0.12, 0.22, 0.03), (0, -0.28, 0.55)))
    m.a(TOILE, T(bosseler(boule(1, 1), rnd, 0.08), (0, 0.66, 0.56), (0, 0, 8), (0.25, 0.14, 0.07)), f=0.15)
    p_doudou(rnd).poser(m, (0.12, 0.42, 0.55), -20)
    # malle au pied
    m.a(BOIS, bt(0.62, 0.36, 0.3, (0, -1.22, 0)))
    m.a(BOIS, T(prisme(10, [0.18, 0.18], [-0.31, 0.31], ry=0.55), (0, -1.22, 0.3), (0, 90, 0)))
    for x in (-0.18, 0.18): m.a(CORDE, bt(0.05, 0.38, 0.42, (x, -1.22, 0.0), droit=True), f=0.55)
    m.a(LAITON, bt(0.08, 0.02, 0.08, (0, -1.41, 0.24)))
    # chevet : caisse, bougie, chope ; sac et bottes
    m.a(BOIS, bt(0.34, 0.34, 0.38, (0.62, 0.68, 0)))
    p_bougie(0.09).poser(m, (0.58, 0.62, 0.38))
    p_chope().poser(m, (0.7, 0.75, 0.38))
    p_sac(rnd, 0.5).poser(m, (-0.65, 0.55, 0), 30)
    for k in range(2):
        m.a(NOIR, T(prisme(8, [0.05, 0.05, 0.045], [0, 0.18, 0.2]), (-0.6 + k * 0.14, -0.55, 0)), bt(0.1, 0.18, 0.06, (-0.6 + k * 0.14, -0.62, 0)))


def adoucir_boite(sx, sy, sz):
    return L.adoucie(B(sx, sy, sz), 1)


def table_longue(m):
    """Table de réfectoire (3 x 0,9 x 0,8) en planches sur tréteaux : repas abandonné dans la fuite (bols, chopes
    renversées, pains entamés, chandeliers, marmite et louche, cartes à jouer des lutins)."""
    rnd = random.Random(71)
    for b in planches(3.0, 0.9, 0.06, rnd, 4): m.a(BOIS, T(b, (0, 0, 0.76)))
    for x in (-1.25, 1.25):
        for s in (-1, 1): m.a(BOIS, T(bc(0.07, 0.07, 0.86, (0, 0, 0)), (x, s * 0.2, 0.38), (s * 25, 0, 0)))
        m.a(BOIS, bt(0.09, 0.85, 0.07, (x, 0, 0.68)))
    m.a(BOIS, bt(2.5, 0.06, 0.06, (0, 0, 0.3)))
    z = 0.82
    for k in range(5):
        x = -1.15 + k * 0.55
        for y in (-0.27, 0.27):
            if rnd.random() < 0.8: p_bol(rnd.random() < 0.6).poser(m, (x + rnd.uniform(-0.06, 0.06), y, z))
            if rnd.random() < 0.6: p_chope().poser(m, (x + 0.15, y * 0.6, z), rot=(0, 90, rnd.uniform(0, 360)) if rnd.random() < 0.35 else None)
    for x in (-0.6, 0.85): p_bougeoir(3, rnd).poser(m, (x, 0.0, z))
    for x in (-1.0, 0.2, 1.1): p_pain(rnd).poser(m, (x, rnd.uniform(-0.1, 0.1), z))
    m.a(FER, prisme(10, [0.1, 0.16, 0.16, 0.14], [z, z + 0.03, z + 0.18, z + 0.2]))
    m.a(TOILE, cyl(0.14, 0.01, 10, z + 0.15), f=0.55)
    m.a(BOIS_CLAIR, L.membre((0.05, 0.02, z + 0.15), (0.22, 0.1, z + 0.38), 0.012, 0.012, 4))
    for k in range(6):
        m.a(TOILE if k % 2 else ROUGE, T(B(0.06, 0.09, 0.003), (0.45 + rnd.uniform(-0.1, 0.1), -0.2 + rnd.uniform(-0.06, 0.06), z + 0.002 + k * 0.002), (0, 0, rnd.uniform(0, 90))), f=0.1 if k % 2 else None)
    p_chope().poser(m, (-0.3, -0.55, 0), rot=(0, 90, 120))


def banc(m):
    rnd = random.Random(81)
    for b in planches(3.0, 0.35, 0.05, rnd, 2): m.a(BOIS, T(b, (0, 0, 0.42)))
    for x in (-1.25, 1.25):
        for s in (-1, 1): m.a(BOIS, T(bc(0.06, 0.06, 0.46, (0, 0, 0)), (x, s * 0.1, 0.21), (s * 14, 0, 0)))
    m.a(BOIS, bt(2.6, 0.05, 0.05, (0, 0, 0.18)))
    for x in (-1.25, 0, 1.25):
        for y in (-0.09, 0.09): m.a(NOIR, clou((x, y, 0.47)))


def chaudiere(m):
    """Grande chaudière gnome (2,2 x 1,8 x 2,6) : cuve de cuivre rivetée, foyer ouvert (feu), cheminée, manomètres,
    niveau d'eau en verre, sifflet, tuyaux ; tas de charbon, pelle et seau devant, marchepied."""
    rnd = random.Random(91)
    m.a(FER, bt(2.2, 1.8, 0.3, (0, 0, 0)))
    for x in (-0.8, 0.8):
        m.a(FER, T(prisme(4, [0.55, 0.45], [0, 0.6], rot=math.pi / 4, ry=0.3), (x, 0.1, 0.3)))
    m.a(CUIVRE, T(prisme(16, [0.85, 0.85], [-0.95, 0.95]), (0, 0.1, 1.25), (0, 90, 0)))
    for x in (-0.95, -0.32, 0.32, 0.95):
        m.a(LAITON, T(prisme(16, [0.9, 0.9], [-0.04, 0.04]), (x, 0.1, 1.25), (0, 90, 0)))
        for i in range(10):
            a = i * 2 * math.pi / 10 + 0.3
            m.a(LAITON, T(boule(0.025, 0), (x + (0.05 if x < 0.9 else -0.05), 0.1 + math.cos(a) * 0.86, 1.25 + math.sin(a) * 0.86)))
    for s in (1, -1):
        m.a(FER, T(prisme(16, [0.86, 0.86, 0.6], [0, 0.08, 0.16]), (s * 0.95, 0.1, 1.25), (0, s * 90, 0)))
    m.a(FER, bt(1.0, 0.4, 0.8, (0, -0.75, 0.3)))
    m.a(LAITON, bt(1.06, 0.06, 0.06, (0, -0.96, 1.08)))
    m.l(FEU, bt(0.6, 0.05, 0.42, (0, -0.97, 0.42), droit=True))
    m.l(BRAISE, bt(0.6, 0.3, 0.08, (0, -0.85, 0.32), droit=True))
    m.a(FER, bt(0.34, 0.05, 0.5, (0.55, -1.08, 0.38), (0, 0, -55)))
    m.a(LAITON, T(L.sphere(0.04, 6, 4), (0.75, -1.25, 0.65)))
    m.a(FER, cyl(0.25, 1.0, 12, 2.0), cyl(0.3, 0.1, 12, 3.0))
    m.a(CUIVRE, cyl(0.27, 0.06, 12, 2.4), cyl(0.27, 0.06, 12, 2.75))
    manometre(m, (-0.55, -0.8, 1.9), 0.15)
    manometre(m, (0.2, -0.82, 2.0), 0.11)
    # niveau d'eau (tube de verre entre deux robinets) et sifflet
    m.a(LAITON, bt(0.08, 0.08, 0.08, (-0.98, -0.5, 0.75)), bt(0.08, 0.08, 0.08, (-0.98, -0.5, 1.55)))
    m.a(VERRE, cyl(0.025, 0.7, 6, 0.83), f=0.55)
    m.l(CIEL, cyl(0.02, 0.35, 6, 0.85))
    for p in m.pieces.get((VERRE, 0.55), [])[-1:]: T(p, (-0.98, -0.5, 0))
    for p in m.lueurs.get(CIEL, [])[-1:]: T(p, (-0.98, -0.5, 0))
    m.a(LAITON, T(prisme(8, [0.04, 0.05, 0.05, 0.03], [0, 0.05, 0.22, 0.25]), (0.5, 0.1, 2.08)))
    tuyau(m, (-1.0, 0.6, 2.0), (-1.0, 0.6, 0.3), 0.07, CUIVRE, 2)
    coude(m, (-1.0, 0.6, 2.0), (-1.0, 0.6, 2.25), (-0.6, 0.6, 2.25), 0.07)
    tuyau(m, (1.0, 0.75, 1.6), (1.0, 0.75, 0.3), 0.05, CUIVRE, 2)
    volant(m, (-1.05, 0.35, 1.1), 0.12, 'x')
    volant(m, (1.05, 0.75, 1.0), 0.09, 'x')
    m.a(LAITON, bt(0.4, 0.02, 0.22, (0, -0.72, 1.0)))                      # plaque du fabricant
    m.a(NOIR, bt(0.3, 0.025, 0.03, (0, -0.73, 1.08)), bt(0.22, 0.025, 0.02, (0, -0.73, 1.03)))
    # charbon, pelle, seau
    for i in range(16):
        m.a(CHARBON, T(bosseler(boule(1, 0), rnd, 0.2), (0.75 + rnd.uniform(-0.25, 0.25), -1.25 + rnd.uniform(-0.2, 0.2), 0.04 + rnd.uniform(0, 0.12)), (0, 0, rnd.uniform(0, 90)), (0.08, 0.07, 0.06)))
    m.a(BOIS_CLAIR, L.membre((0.4, -1.3, 0.02), (-0.2, -1.4, 0.75), 0.02, 0.02, 5))
    m.a(FER, T(B(0.2, 0.25, 0.03, 0.01), (0.47, -1.28, 0.04), (0, -20, 10)))
    m.a(FER, prisme(10, [0.13, 0.15], [0, 0.25]))
    for p in m.pieces.get((FER, None), [])[-1:]: T(p, (-0.6, -1.25, 0))
    m.a(CHARBON, cyl(0.13, 0.02, 10, 0.22))
    for p in m.pieces.get((CHARBON, None), [])[-1:]: T(p, (-0.6, -1.25, 0))



# ---------- Lot B (17/12) : les autres modèles enrichis (détails, usure, objets qui racontent) ----------
# Chaque modèle garde ses dimensions et ses pièces mobiles ; on lui ajoute des détails par-dessus.

def _plus(base, extra):
    def f(m):
        base(m); extra(m)
    return f


def _rivets(m, a, b, n, r=0.022, teinte=LAITON):
    a, b = Vector(a), Vector(b)
    for k in range(n):
        m.a(teinte, T(boule(r, 0), a + (b - a) * (k / max(1, n - 1))))


def _flaque(m, pos, r=0.3, rnd=None, teinte=ACIER):
    rnd = rnd or random.Random(1)
    m.a(teinte, T(prisme(9, [r, r], [0, 0.004], rx=rnd.uniform(1.0, 1.5), rot=rnd.uniform(0, 3)), pos), f=0.7)


def _chaine(m, a, b, n, r=0.035):
    a, b = Vector(a), Vector(b)
    for k in range(n):
        p = a + (b - a) * ((k + 0.5) / n)
        m.a(ACIER, T(L.tore(r, r * 0.3, 6, 3), p, (90 * (k % 2), 0, 0)))


def _seau(m, pos, plein=None):
    x, y, z = pos
    m.a(BOIS_CLAIR, T(prisme(10, [0.13, 0.15], [0, 0.28]), pos))
    m.a(FER, T(cyl(0.135, 0.02, 10, 0.04), pos), T(cyl(0.152, 0.02, 10, 0.24), pos))
    m.a(FER, L.tube((x - 0.14, y, z + 0.26), (x, y, z + 0.45), (x + 0.14, y, z + 0.26), 0.007, 0.007, 4, 6))
    if plein: m.a(plein, T(cyl(0.13, 0.01, 10, 0.22), pos), f=0.7)


def _bois_sol(m, rnd, pos, l=1.0, yaw=0):
    m.a(BOIS, T(R_planche(l, 0.18, 0.03, rnd), pos, (0, 0, yaw)))


def R_planche(l, w, ep, rnd):
    """Planche cassée (bout en dents)."""
    bm = B(l, w, ep, 0.006)
    for v in bm.verts:
        if v.co.x > 0: v.co.x -= rnd.uniform(0, 0.12) * (0.5 + 0.5 * math.sin(v.co.y * 40))
    return bm


def _tuyaux_mur_plus(m):
    rnd = random.Random(101)
    tuyau(m, (-1.5, -0.32, 0.55), (-1.5, -0.32, 2.35), 0.035, LAITON, 2)
    manometre(m, (-1.5, -0.4, 1.7), 0.09)
    m.a(TOILE, bt(0.36, 0.012, 0.24, (1.25, -0.11, 1.45), (0, 4, 0)), f=0.55)        # consigne punaisée
    for k in range(3): m.a(NOIR, bt(0.26 - 0.05 * k, 0.012, 0.02, (1.25, -0.12, 1.6 - 0.05 * k), droit=True), f=0.8)
    _seau(m, (1.0, -0.45, 0), VERRE)                                                     # fuite qui goutte
    for k in range(3): m.a(VERRE, T(boule(0.012, 0), (1.0, -0.38, 0.32 + k * 0.08)), f=0.6)
    m.a(TOILE, T(drap(0.18, 0.3, 0.008, rnd, 0, bosse=0.01, nx=2, ny=3), (-0.6, -0.45, 0.62), (90, 0, 8)), f=0.6)   # chiffon
    p_chope().poser(m, (0.25, -0.33, 0.85), 0)


def _escalier_plus(m):
    rnd = random.Random(102)
    for x, y, a in ((0.3, -0.2, 25), (-0.4, 0.35, -10)):
        m.a(BOIS, T(R_planche(2.0, 0.22, 0.04, rnd), (x, y, 0.08), (rnd.uniform(-4, 4), rnd.uniform(-3, 3), a)))
    for x in (-1.25, 1.25):                                                             # barrière de corde des lutins
        m.a(BOIS, bt(0.1, 0.1, 0.9, (x, -1.45, 0)), bt(0.3, 0.3, 0.05, (x, -1.45, 0)))
    m.a(CORDE, L.tube((-1.25, -1.45, 0.82), (0, -1.5, 0.6), (1.25, -1.45, 0.82), 0.012, 0.012, 4, 8))
    m.a(TOILE, bc(0.4, 0.02, 0.22, (0.1, -1.5, 0.5), (0, 6, 0)), f=0.4)
    m.a(ROUGE, T(L.membre((-0.05, -1.52, 0.42), (0.25, -1.52, 0.58), 0.012, 0.012, 3)), T(L.membre((-0.05, -1.52, 0.58), (0.25, -1.52, 0.42), 0.012, 0.012, 3)))
    p_lanterne(False).poser(m, (1.0, 0.9, 0.12), rot=(90, 0, 40))


def _gravats_plus(m):
    rnd = random.Random(103)
    m.a(BOIS, T(R_planche(1.1, 0.2, 0.035, rnd), (0.1, 0.3, 0.2), (8, -12, 30)))
    m.a(CUIVRE, L.tube((0.5, -0.4, 0.05), (0.6, -0.1, 0.12), (0.4, 0.2, 0.08), 0.045, 0.045, 8, 4))
    p_engrenage(0.13).poser(m, (-0.55, -0.35, 0.02), rot=(15, 5, 20))
    for k in range(10):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0.5, 0.9)
        m.a(PAVE, T(bosseler(boule(1, 0), rnd, 0.2), (math.cos(a) * d, math.sin(a) * d, 0.03), (0, 0, 0), (0.06, 0.05, 0.04)))


def _mur_crible_plus(m):
    rnd = random.Random(104)
    for k in range(9):
        x, z = rnd.uniform(-1.3, 1.3), rnd.uniform(0.4, 2.2)
        m.a(NOIR, T(prisme(7, [0.3, 0.3], [0, 0.005], rot=rnd.uniform(0, 3)), (x, -0.121, z), (90, 0, 0)), f=0.55)   # brûlures
    for k in range(18):                                                                  # douilles au sol
        m.a(LAITON, T(cyl(0.015, 0.05, 6), (rnd.uniform(-1.3, 1.3), rnd.uniform(-0.9, -0.25), 0.015), (90, 0, rnd.uniform(0, 180))))
    m.a(BOIS, bt(0.7, 0.05, 0.5, (1.05, -0.15, 2.5)))                                    # tableau des scores
    for k in range(4): m.a(TOILE, bt(0.08, 0.01, 0.18, (0.8 + k * 0.12, -0.18, 2.62), droit=True), f=0.1)
    m.a(TOILE, T(L.membre((0.75, -0.19, 2.65), (1.25, -0.19, 2.75), 0.008, 0.008, 3)), f=0.1)


def _engrenage_geant_plus(m):
    for k in range(6):
        a = k * math.pi / 3 + math.pi / 6
        m.a(LAITON, T(boule(0.04, 0), (math.cos(a) * 0.5, -0.48, 0.6 + math.sin(a) * 0.5)))
    _chaine(m, (1.75, -0.6, 1.2), (1.55, -0.6, 0.05), 9)
    p_burette().poser(m, (-1.2, -0.75, 0.06), 30)
    _flaque(m, (-1.0, -0.8, 0.06), 0.25, None, NOIR)
    p_chiffon = drap(0.25, 0.2, 0.008, random.Random(3), 0, bosse=0.01, nx=2, ny=2)
    m.a(TOILE, T(p_chiffon, (-0.7, -0.75, 0.08)), f=0.55)


def _plans_mur_plus(m):
    rnd = random.Random(105)
    for x, z, w, h in ((-1.0, 0.65, 0.35, 0.28), (0.95, 0.62, 0.3, 0.38), (-0.05, 0.6, 0.4, 0.25)):
        m.a(TOILE, bt(w, 0.012, h, (x, -0.07, z), (0, rnd.uniform(-5, 5), 0)), f=rnd.uniform(0.4, 0.65))
        m.a(ROUGE, T(boule(0.015, 0), (x, -0.08, z + h - 0.03)))
    m.a(ROUGE, L.membre((-0.95, -0.08, 2.0), (-0.05, -0.08, 0.84), 0.004, 0.004, 3), L.membre((0.2, -0.08, 2.0), (0.95, -0.08, 0.98), 0.004, 0.004, 3))
    m.a(BOIS, bt(2.2, 0.22, 0.04, (0, -0.12, 0.3)))                                       # tablette de rouleaux
    for x in (-0.9, 0.9): m.a(FER, L.membre((x, -0.2, 0.3), (x, -0.01, 0.12), 0.01, 0.01, 4))
    for k in range(5):
        p_rouleau(0.5, 0.032, BLEU_PLAN if k % 2 else TOILE).poser(m, (-0.7 + k * 0.08, -0.12, 0.34 + 0.05 * (k % 2)), 85)
    p_bougie(0.09).poser(m, (0.5, -0.15, 0.34))
    m.a(LAITON, L.membre((0.75, -0.15, 0.35), (0.85, -0.12, 0.6), 0.008, 0.004, 3), L.membre((0.75, -0.15, 0.35), (0.65, -0.12, 0.6), 0.008, 0.004, 3))   # compas


def _lampadaire_plus(m):
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        m.a(LAITON, T(prisme(6, [0.022, 0.022], [0, 0.025]), (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.08)))
    m.a(BRONZE, T(dents(0.1, 8, 0.03, 0.84), (0, 0, 1.15)))
    m.a(FER, L.membre((0, 0, 1.7), (0.22, 0, 1.75), 0.012, 0.012, 4))
    m.a(TOILE, bt(0.03, 0.2, 0.14, (0.26, 0, 1.6)), f=0.5)                              # petite plaque de rue
    m.a(NOIR, bt(0.035, 0.14, 0.02, (0.26, 0, 1.66), droit=True), f=0.8)


def _ampoule_plus(m):
    m.a(CUIVRE, L.membre((0.05, -0.01, 0.16), (0.05, -0.01, 1.1), 0.008, 0.008, 4))
    for z in (0.4, 0.75): m.a(LAITON, bt(0.04, 0.03, 0.02, (0.05, -0.015, z), droit=True))


def _bobine_plus(m, cassee=False):
    rnd = random.Random(106)
    for k in range(4):                                                                   # isolateurs de porcelaine
        a = k * math.pi / 2 + math.pi / 4
        p = Vector((math.cos(a) * 0.5, math.sin(a) * 0.5, 0.15))
        m.a(TOILE, T(prisme(8, [0.05, 0.065, 0.045, 0.06, 0.04], [0, 0.04, 0.07, 0.1, 0.14]), p), f=0.2)
    m.a(CUIVRE, L.tube((0.45, -0.2, 0.05), (0.8, -0.5, 0.02), (1.2, -0.4, 0.02), 0.022, 0.022, 6, 6))
    m.a(LAITON, bt(0.24, 0.03, 0.18, (0, -0.52, 0.06), (0, 0, 0)))                      # plaque « danger »
    m.a(NOIR, T(L.fusionner(L.membre((-0.03, -0.54, 0.22), (0.02, -0.54, 0.15), 0.012, 0.012, 3), L.membre((0.02, -0.54, 0.15), (-0.01, -0.54, 0.14), 0.012, 0.012, 3), L.membre((-0.01, -0.54, 0.14), (0.04, -0.54, 0.08), 0.012, 0.01, 3))), f=0.8)
    if cassee:
        for k in range(8):
            a = rnd.uniform(0, 6.28); d = rnd.uniform(0.6, 1.1)
            m.a(CUIVRE, T(L.tore(0.08, 0.008, 8, 3), (math.cos(a) * d, math.sin(a) * d, 0.02), (rnd.uniform(-20, 20), rnd.uniform(-20, 20), 0)))
        m.a(NOIR, T(prisme(9, [0.9, 0.9], [0, 0.004], rot=0.4), (0, 0, 0.002)), f=0.65)


def _cible_plus(m):
    m.a(TOILE, bt(0.3, 0.02, 0.2, (0.5, 0.18, 1.75), (0, 0, 0)), f=0.45)
    m.a(NOIR, bt(0.06, 0.025, 0.12, (0.47, 0.18, 1.79), droit=True), f=0.8)
    m.a(NOIR, bt(0.06, 0.025, 0.12, (0.55, 0.18, 1.79), droit=True), f=0.8)


def _rail_cible_plus(m):
    for k in range(9):
        for y in (-0.14, 0.14):
            m.a(FER, T(prisme(6, [0.018, 0.018], [0, 0.03]), (-1.9 + k * 0.475 + 0.04, y + 0.04, 0.02)))


def _couverture_plus(m, cassee=False):
    rnd = random.Random(107)
    if cassee:
        for k in range(10):
            m.a(LAITON, T(boule(0.025, 0), (rnd.uniform(-0.9, 0.9), rnd.uniform(-0.5, 0.5), 0.02)))
        return
    for k in range(6):
        x, z = rnd.uniform(-0.75, 0.75), rnd.uniform(0.25, 0.95)
        m.a(NOIR, T(prisme(7, [0.05, 0.03], [0, 0.02]), (x, -0.07, z), (90, 0, 0)), f=0.6)   # impacts
    m.a(ROUGE, bt(0.5, 0.012, 0.1, (-0.4, -0.06, 0.6), (0, -3, 0)), f=0.7)                 # bande peinte
    for k in range(3):
        m.a(TOILE, bt(0.02, 0.012, 0.14, (-0.75 + k * 0.05, -0.065, 1.0), droit=True), f=0.15)   # traits à la craie


def sacs_sable(m):
    """Muret de sacs de sable (2 x 0,6 x 0,85) : sacs de toile bosselés et liés, pelle plantée, planche."""
    rnd = random.Random(9)
    for rang, (z, n) in enumerate(((0.0, 4), (0.24, 3), (0.48, 2))):
        for k in range(n):
            x = (k - (n - 1) / 2) * 0.47 + rnd.uniform(-0.03, 0.03)
            s = T(bosseler(boule(1, 1), rnd, 0.08), (x, rnd.uniform(-0.03, 0.03), z + 0.13), (0, rnd.uniform(-6, 6), rnd.uniform(-8, 8)), (0.25, 0.17, 0.13))
            m.a(CORDE if (k + rang) % 3 else TOILE, s, f=0.45 + 0.2 * rnd.random())
            m.a(CORDE, T(prisme(5, [0.03, 0.04, 0.0], [0, 0.03, 0.06]), (x + 0.24, 0, z + 0.15), (0, 80, 0)), f=0.75)
    m.a(BOIS_CLAIR, L.membre((0.75, 0.1, 0.4), (0.95, 0.15, 1.2), 0.018, 0.018, 5))
    m.a(FER, T(B(0.2, 0.04, 0.25, 0.01), (0.72, 0.1, 0.32), (0, -14, 0)))
    m.a(BOIS, T(R_planche(1.2, 0.18, 0.03, rnd), (-0.3, 0.32, 0.02), (0, 0, 8)))


def _reveil_plus(m):
    m.a(LAITON, cyl_y(0.025, 0.2, (0, 0.18, 0.95), 6))                                   # clé de remontage
    m.a(LAITON, T(B(0.2, 0.02, 0.1, 0.01), (0, 0.29, 0.95)))
    rnd = random.Random(108)
    p_feuille(rnd, TOILE).poser(m, (0.2, -0.2, 0.0))
    p_burette().poser(m, (-0.25, 0.15, 0.0), 40)


def _tapis_plus(m):
    for y in (-0.8, 0.8):
        for k in range(5):
            m.a(FER, T(boule(0.018, 0), (-0.8 + k * 0.4, y, 0.1)))


def _bouche_plus(m):
    rnd = random.Random(109)
    _flaque(m, (-0.2, -0.45, 0.002), 0.35, rnd)
    m.a(NOIR, T(prisme(10, [0.62, 0.62], [0, 0.003]), (0, 0, 0.001)), f=0.6)
    volant(m, (0.55, 0.0, 0.22), 0.06, 'z')


def _rigole_plus(m):
    rnd = random.Random(110)
    for k in range(6):
        y = rnd.choice([-0.62, 0.62]); x = rnd.uniform(-0.9, 0.9)
        m.a(FER, T(bosseler(boule(1, 0), rnd, 0.25), (x, y, 0.04), (0, 0, 0), (0.08, 0.06, 0.03)), f=0.35)


def _passerelle_plus(m):
    for x in (-0.72, 0.72):
        _rivets(m, (x, -1.45, 0.08), (x, 1.45, 0.08), 12, 0.018, FER)
    p_lanterne().poser(m, (0.68, -1.4, 0.98))
    m.a(TOILE, bt(0.3, 0.02, 0.2, (-0.7, -1.4, 0.6), (0, 0, 90)), f=0.45)


def _wagonnet_plus(m):
    rnd = random.Random(111)
    m.a(BOIS_CLAIR, L.membre((-0.1, 0.1, 0.9), (-0.45, 0.25, 1.45), 0.018, 0.018, 5))     # pelle plantée
    m.a(FER, T(B(0.18, 0.04, 0.22, 0.01), (-0.05, 0.08, 0.86), (0, 25, 0)))
    m.a(TOILE, bt(0.3, 0.012, 0.18, (0.1, -0.52, 0.52), (0, 0, 0)), f=0.45)                # numéro
    m.a(NOIR, bt(0.05, 0.015, 0.12, (0.05, -0.53, 0.55), droit=True), f=0.8)
    m.a(NOIR, bt(0.05, 0.015, 0.12, (0.15, -0.53, 0.55), droit=True), f=0.8)
    p_lanterne().poser(m, (0.82, -0.25, 0.65))
    _rivets(m, (-0.66, -0.5, 0.45), (-0.66, -0.5, 0.85), 4, 0.02)


def _rails_plus(m):
    rnd = random.Random(112)
    for k in range(5):
        for y in (-0.5, -0.34, 0.34, 0.5):
            m.a(FER, T(boule(0.02, 0), (-0.8 + k * 0.4, y, 0.03)))
    for k in range(10):
        m.a(PIERRE, T(bosseler(boule(1, 0), rnd, 0.25), (rnd.uniform(-1, 1), rnd.uniform(-0.3, 0.3), 0.01), (0, 0, 0), (0.05, 0.04, 0.03)))


def _presse_plus(m):
    rnd = random.Random(113)
    _rivets(m, (-0.75, -0.71, 0.4), (0.75, -0.71, 0.4), 8)
    for k in range(5):                                                                   # tôles pressées empilées
        m.a(ACIER, T(B(0.6, 0.5, 0.025, 0.005), (1.15, -0.5, 0.015 + k * 0.03), (0, 0, rnd.uniform(-10, 10))), f=0.3)
    _seau(m, (-1.05, -0.45, 0), NOIR)
    for k in range(4): m.a(NOIR if k % 2 else LAITON, bt(0.18, 0.012, 0.1, (-0.55 + k * 0.18, -0.705, 0.25), droit=True), f=0.6 if k % 2 else None)   # bandes d'avertissement


def _alambic_plus(m):
    rnd = random.Random(114)
    for k, x in enumerate((-0.45, -0.3)):
        p_bocal(rnd, VIOLET).poser(m, (x, -0.35, 0))
    m.a(CUIVRE, T(prisme(8, [0.01, 0.08], [0, 0.1]), (0.9, 0.0, 0.42)))
    p_feuille(rnd, TOILE).poser(m, (-0.3, 0.4, 0.0))
    for k in range(5):
        m.a(CHARBON, T(bosseler(boule(1, 0), rnd, 0.2), (rnd.uniform(-0.2, 0.2), -0.48 + rnd.uniform(-0.06, 0.06), 0.04), (0, 0, 0), (0.06, 0.05, 0.04)))


def baril(m):
    """Tonneau gnome (0,66 m de diamètre, 0,9 de haut) : douelles de bois, cerclages de fer, robinet de laiton,
    engrenage au pochoir, chope posée dessus."""
    corps = L.tour([(0.28, 0), (0.32, 0.22), (0.335, 0.45), (0.32, 0.68), (0.28, 0.9), (0, 0.9)], 14)
    m.a(BOIS, corps)
    for z, k in ((0.1, 0.3), (0.28, 0.33), (0.62, 0.33), (0.8, 0.3)):
        m.a(FER, cyl(k + 0.012, 0.04, 14, z - 0.02))
    m.a(LAITON, cyl_y(0.03, 0.14, (0, -0.36, 0.25), 6), T(B(0.03, 0.03, 0.08, 0.005), (0, -0.42, 0.22)))
    m.a(TOILE, T(dents(0.09, 8, 0.004, 0.8), (0.1, -0.33, 0.5), (90, 0, -18)), f=0.4)
    p_chope().poser(m, (0.08, 0.05, 0.9))


def _bonbonne_plus(m):
    m.a(ROUGE, T(cyl(0.205, 0.12, 10), (-0.2, 0, 0.6)), f=0.75)
    m.a(ROUGE, T(cyl(0.205, 0.12, 10), (0.22, 0, 0.5)), f=0.75)
    _chaine(m, (-0.45, 0.2, 0.75), (0.45, 0.2, 0.7), 10, 0.03)
    m.a(TOILE, bt(0.08, 0.01, 0.1, (0.3, -0.2, 0.75), (8, 0, 0)), f=0.45)


def _marmite_plus(m):
    rnd = random.Random(115)
    for k in range(3): p_bol(False).poser(m, (0.75, 0.3, 0.056 * k))
    for k in range(4):
        m.a(BOIS, cyl_x(0.06, 0.5, (-0.8, 0.25 + (k % 2) * 0.13, 0.06 + (k // 2) * 0.11), 7))
    p_sac(rnd, 0.4).poser(m, (-0.7, -0.45, 0))
    for k in range(3): m.a(VERT, T(boule(0.06, 1), (-0.45 + k * 0.08, -0.65, 0.05)))


def tableau_noir(m):
    """Tableau noir sur chevalet (2 x 0,7 x 2) : schémas à la craie (gant électrique, engrenages, calculs), auget à
    craies, éponge, feuilles tombées, tabouret."""
    rnd = random.Random(116)
    for x in (-0.9, 0.9):
        m.a(BOIS, L.membre((x, -0.3, 0), (x, 0, 2.0), 0.04, 0.04, 4))
        m.a(BOIS, L.membre((x, 0.35, 0), (x, 0.02, 1.8), 0.03, 0.03, 4))
    m.a(BOIS, bc(1.9, 0.06, 1.2, (0, -0.12, 1.3), (-8, 0, 0)))
    m.a(NOIR, bc(1.75, 0.02, 1.05, (0, -0.16, 1.3), (-8, 0, 0), droit=True), f=0.75)
    def pt(x, z): return (x, -0.18 - (z - 1.3) * 0.14, z)
    craie = [((-0.5, 1.5), (-0.1, 1.6)), ((-0.1, 1.6), (0.1, 1.3)), ((0.1, 1.3), (-0.4, 1.1)), ((0.3, 1.5), (0.7, 1.1)), ((0.7, 1.1), (0.5, 0.95))]
    for k in range(4): craie.append(((-0.75, 1.0 - k * 0.06), (-0.45 - 0.07 * (k % 2), 1.0 - k * 0.06)))
    for a, b in craie:
        m.a(TOILE, L.membre(pt(*a), pt(*b), 0.01, 0.01, 4), f=0.15)
    for r, x, z in ((0.14, 0.45, 1.6), (0.09, 0.66, 1.52)):
        m.a(TOILE, T(L.tore(r, 0.008, 12, 3), pt(x, z), (82, 0, 0)), f=0.15)
    m.a(BOIS, bt(1.8, 0.12, 0.04, (0, -0.2, 0.72), (-8, 0, 0)))
    for k in range(4): m.a(TOILE, cyl_x(0.012, 0.08, (-0.5 + k * 0.1, -0.21, 0.78), 5), f=0.1)
    m.a(CORDE, bt(0.14, 0.07, 0.05, (0.5, -0.21, 0.76)))
    for k in range(2): p_feuille(rnd).poser(m, (rnd.uniform(-0.5, 0.5), -0.55, 0))
    p_tabouret().poser(m, (0.6, -0.75, 0))


def _mannequin_plus(m):
    rnd = random.Random(117)
    m.a(FER, T(prisme(10, [0.15, 0.18, 0.18], [0, 0.1, 0.14]), (0, 0, 1.62)))           # marmite en guise de casque
    for k in range(5):
        m.a(NOIR, T(prisme(6, [0.025, 0.025], [0, 0.02]), (rnd.uniform(-0.12, 0.12), -0.24, rnd.uniform(0.8, 1.3)), (90, 0, 0)), f=0.85)
    m.a(TOILE, T(B(0.12, 0.02, 0.1, 0.005), (0.1, -0.25, 1.15), (0, 20, 0)), f=0.55)        # rapiéçage
    for k in range(8):
        m.a(CORDE, T(B(0.15, 0.008, 0.008), (rnd.uniform(-0.35, 0.35), rnd.uniform(-0.35, 0.35), 0.004), (0, 0, rnd.uniform(0, 180))), f=0.35)


def _creuset_plus(m):
    rnd = random.Random(118)
    for s in (-1, 1): m.a(FER, L.membre((1.0, -0.2 + s * 0.03, 0.0), (0.88, -0.1 + s * 0.06, 1.1), 0.014, 0.014, 4))   # pinces
    for k in range(3):
        for j in range(2): m.a(LAITON, bc(0.22, 0.08, 0.06, (-1.0 + j * 0.1, 0.3, 0.03 + k * 0.06), (0, 0, 90 * (k % 2))))
    for k in range(4):
        m.a(NOIR, T(bosseler(boule(1, 0), rnd, 0.3), (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.8, -0.3), 0.02), (0, 0, 0), (0.08, 0.06, 0.02)), f=0.5)


def _pupitre_plus(m):
    rnd = random.Random(119)
    p_livre(TOILE, True).poser(m, (0.15, -0.15, 1.01), rot=(25, 0, 5))
    p_chope().poser(m, (0.85, -0.05, 0.8))
    p_feuille(rnd).poser(m, (-0.3, -0.6, 0))
    p_tabouret().poser(m, (-0.3, -0.75, 0))
    m.a(TOILE, bt(0.25, 0.012, 0.18, (-0.3, 0.14, 1.55), (0, 3, 0)), f=0.5)
    m.a(TOILE, bt(0.2, 0.012, 0.15, (0.45, 0.14, 1.5), (0, -4, 0)), f=0.5)


def _automate_plus(m):
    rnd = random.Random(120)
    m.a(LAITON, cyl_y(0.03, 0.25, (0, 0.38, 0.75), 6), T(B(0.24, 0.025, 0.12, 0.01), (0, 0.52, 0.75)))   # clé de remontage
    p_boulons(rnd, 7, 0.15).poser(m, (0.35, -0.6, 0))
    p_burette().poser(m, (-0.55, -0.45, 0), 60)
    p_feuille(rnd, BLEU_PLAN).poser(m, (0.15, -0.75, 0))
    p_engrenage(0.07).poser(m, (0.55, -0.7, 0))


def _maquette_plus(m):
    rnd = random.Random(121)
    p_rouleau(0.45).poser(m, (0.55, 0.25, 0.82), 15)
    p_rouleau(0.45, 0.03, TOILE).poser(m, (0.5, 0.32, 0.82), 25)
    m.a(LAITON, L.membre((-0.55, -0.25, 0.83), (-0.4, -0.2, 0.84), 0.008, 0.004, 3), L.membre((-0.55, -0.25, 0.83), (-0.45, -0.32, 0.84), 0.008, 0.004, 3))
    m.a(BOIS_CLAIR, T(prisme(6, [0.04, 0.04], [0, 0.07]), (-0.6, 0.25, 0.82)))
    for k in range(3):                                                                  # hélice de rechange
        m.a(LAITON, T(B(0.12, 0.03, 0.006, 0.003), (0.3, -0.3, 0.83), (0, 0, k * 120)))
    p_bougie(0.07).poser(m, (-0.7, -0.3, 0.82))
    p_tabouret(True).poser(m, (0.5, -0.65, 0))


def _autel_plus(m):
    rnd = random.Random(122)
    for k in range(5):
        p_bougie(rnd.uniform(0.04, 0.1), 0.022).poser(m, (rnd.uniform(-0.55, 0.55), -0.45, 0))
    for k in range(3):
        m.a(LAITON, T(L.etoile(0.06, 0.028, 0.006), (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.7, -0.35), 0.004), (0, 0, rnd.uniform(0, 70))))
    for k in range(3):
        m.a(VERT, L.membre((-0.55 + k * 0.04, 0.15, 0.74), (-0.6 + k * 0.08, 0.15, 0.95), 0.006, 0.004, 3))
        m.a(ROUGE, T(boule(0.025, 0), (-0.6 + k * 0.08, 0.15, 0.96)))


def _panier_plus(m):
    rnd = random.Random(123)
    for k in range(5): m.a(ROUGE, T(boule(0.045, 1), (rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), 0.24)))
    p_pain(rnd).poser(m, (0.05, 0.08, 0.2))
    p_doudou(rnd).poser(m, (0.45, -0.2, 0.0), -30)


def _fioles_plus(m):
    rnd = random.Random(124)
    m.a(PIERRE, T(prisme(8, [0.05, 0.08, 0.08], [0, 0.03, 0.09]), (-0.45, -0.15, 0.81)))     # mortier et pilon
    m.a(BOIS_CLAIR, L.membre((-0.45, -0.15, 0.85), (-0.38, -0.1, 0.98), 0.012, 0.016, 4))
    p_livre(VIOLET, True).poser(m, (-0.05, -0.15, 0.81), 10)
    p_bougie(0.08).poser(m, (0.52, 0.2, 0.81))
    m.a(TOILE, T(drap(0.4, 0.3, 0.01, rnd, 0, bosse=0.02, nx=3, ny=3), (0.3, -0.5, 0.02)), f=0.55)
    p_bocal(rnd, VERT).poser(m, (-0.4, 0.15, 0.81))


def _charbon_plus(m):
    rnd = random.Random(125)
    _seau(m, (-0.9, 0.5, 0), CHARBON)
    p_sac(rnd, 0.5).poser(m, (0.95, 0.5, 0))


def _ardoise_plus(m):
    for k in range(6): m.a(TOILE, bt(0.01, 0.006, 0.08, (0.2 + k * 0.03, -0.062, 1.35), (0, 25 if k == 5 else 0, 0), droit=True), f=0.05)
    m.a(BOIS, bt(0.8, 0.08, 0.03, (0, -0.06, 1.18)))
    m.a(TOILE, cyl_x(0.012, 0.07, (-0.2, -0.08, 1.225), 5), f=0.1)
    m.a(FER, L.membre((0.6, -0.02, 1.7), (0.6, -0.08, 1.7), 0.008, 0.008, 3))
    for k in range(2): m.a(LAITON, T(L.tore(0.03, 0.006, 8, 3), (0.6 + k * 0.02, -0.09, 1.62 - k * 0.05), (90, 0, 0)))


def _cordages_plus(m):
    rnd = random.Random(126)
    p_sac(rnd, 0.4).poser(m, (1.3, 0, 0.12))
    for k in range(2): m.a(BOIS, bt(0.6, 0.5, 0.45, (-0.2, -0.65 + k * 0.08, 0.45 * k), (0, 0, 10 * k)))


def _ancre_plus(m):
    for k in range(3):
        m.a(ACIER, T(L.tore(0.25 - k * 0.04, 0.03, 12, 4), (2.9, 0.2, 0.03 + k * 0.055)))


def _hangar_plus(m):
    for x in (-4.8, 4.8):
        for k in range(6):
            m.a(NOIR if k % 2 else LAITON, T(B(0.62, 0.62, 0.3, 0.01), (x, 0, 0.15 + k * 0.3)), f=0.6 if k % 2 else None)
        _rivets(m, (x - 0.31, -0.31, 2.2), (x - 0.31, -0.31, 6.4), 9, 0.03)
    levier(m, (-4.3, -0.35, 1.2), 0.5, 25)
    for k in range(2): m.a(BOIS, bt(0.8, 0.7, 0.6, (3.6 + k * 0.1, -1.0, 0.6 * k), (0, 0, 8 * k)))


def _lingots_plus(m):
    for s in (-1, 1): m.a(FER, L.membre((-0.45, -0.5 + s * 0.03, 0.02), (0.05, -0.55 + s * 0.06, 0.04), 0.012, 0.012, 4))


_bob = bobine
bobine = _plus(lambda m: _bob(m), _bobine_plus)
bobine_cassee = _plus(lambda m: _bob(m, True), lambda m: _bobine_plus(m, True))
_couv = couverture
couverture = _plus(lambda m: _couv(m), _couverture_plus)
couverture_cassee = _plus(lambda m: _couv(m, True), lambda m: _couverture_plus(m, True))
tuyaux_mur = _plus(tuyaux_mur, _tuyaux_mur_plus)
escalier_effondre = _plus(escalier_effondre, _escalier_plus)
gravats = _plus(gravats, _gravats_plus)
mur_crible = _plus(mur_crible, _mur_crible_plus)
plans_mur = _plus(plans_mur, _plans_mur_plus)
lampadaire = _plus(lampadaire, _lampadaire_plus)
ampoule_murale = _plus(ampoule_murale, _ampoule_plus)
cible_rail = _plus(cible_rail, _cible_plus)
rail_cible = _plus(rail_cible, _rail_cible_plus)
reveil = _plus(reveil, _reveil_plus)
tapis_roulant = _plus(tapis_roulant, _tapis_plus)
bouche_vapeur = _plus(bouche_vapeur, _bouche_plus)
rigole = _plus(rigole, _rigole_plus)
passerelle = _plus(passerelle, _passerelle_plus)
wagonnet = _plus(wagonnet, _wagonnet_plus)
rails_wagonnet = _plus(rails_wagonnet, _rails_plus)
presse = _plus(presse, _presse_plus)
alambic = _plus(alambic, _alambic_plus)
bonbonne = _plus(bonbonne, _bonbonne_plus)
marmite_vapeur = _plus(marmite_vapeur, _marmite_plus)
mannequin = _plus(mannequin, _mannequin_plus)
creuset = _plus(creuset, _creuset_plus)
pupitre_controle = _plus(pupitre_controle, _pupitre_plus)
automate = _plus(automate, _automate_plus)
maquette_dirigeable = _plus(maquette_dirigeable, _maquette_plus)
autel_etoiles = _plus(autel_etoiles, _autel_plus)
panier_village = _plus(panier_village, _panier_plus)
fioles_remede = _plus(fioles_remede, _fioles_plus)
tas_charbon = _plus(tas_charbon, _charbon_plus)
ardoise = _plus(ardoise, _ardoise_plus)
cordages = _plus(cordages, _cordages_plus)
ancre = _plus(ancre, _ancre_plus)
porte_hangar = _plus(porte_hangar, _hangar_plus)
lingots = _plus(lingots, _lingots_plus)



def engrenage_geant(m):
    """Engrenage géant à demi encastré dans le sol, contre un mur (diamètre 3 m) + un moyen qui l'entraîne.
    Les deux roues sont des enfants « Roue » et « Roue2 » (tournent dans Unity, sens opposés)."""
    r1 = m.partie("Roue", (0, -0.25, 0.6))
    r1.a(BRONZE, T(dents(1.5, 22, 0.25, 0.9), (0, -0.25, 0.6), (90, 0, 0)))
    r1.a(LAITON, T(prisme(12, [0.35, 0.28], [0, 0.4]), (0, -0.25, 0.6), (90, 0, 0)))
    for k in range(6):
        a = k * math.pi / 3
        r1.a(FER, T(prisme(8, [0.25, 0.25], [0, 0.27]), (math.cos(a) * 0.85, -0.25, 0.6 + math.sin(a) * 0.85), (90, 0, 0)))
        b = a + math.pi / 6
        r1.a(LAITON, T(boule(0.04, 0), (math.cos(b) * 0.5, -0.48, 0.6 + math.sin(b) * 0.5)))
    r2 = m.partie("Roue2", (1.75, -0.45, 1.9))
    r2.a(LAITON, T(dents(0.7, 12, 0.2, 0.86), (1.75, -0.45, 1.9), (90, 0, 0)))
    r2.a(FER, T(prisme(8, [0.18, 0.14], [0, 0.32]), (1.75, -0.45, 1.9), (90, 0, 0)))
    m.a(FER, T(prisme(8, [0.08, 0.08], [0, 0.5]), (0, 0.1, 0.6), (90, 0, 0)), T(prisme(8, [0.06, 0.06], [0, 0.5]), (1.75, 0.0, 1.9), (90, 0, 0)))
    m.a(FER, bt(0.5, 0.2, 0.3, (1.75, 0.1, 1.75)))
    m.a(PIERRE, bt(3.4, 0.6, 0.06, (0, -0.3, 0)))
    _chaine(m, (2.2, -0.6, 1.6), (2.1, -0.6, 0.05), 9)
    p_burette().poser(m, (-1.2, -0.75, 0.06), 30)
    _flaque(m, (-1.0, -0.8, 0.06), 0.25, None, NOIR)
    m.a(TOILE, T(drap(0.25, 0.2, 0.008, random.Random(3), 0, bosse=0.01, nx=2, ny=2), (-0.7, -0.75, 0.08)), f=0.55)



# ---------- Mécanisme de la salle des engrenages (retour de Roman du 17/12 : engrenages justifiés) ----------
# Une machine à vapeur entraîne, par une courroie, l'arbre de transmission qui court le long du mur (y = YA, z = ZA) ;
# au-dessus de chaque engrenage géant, un renvoi d'angle descend le mouvement par une seconde courroie jusqu'au moyeu
# de la roue moyenne, qui entraîne la grande roue à demi enfouie (elle actionne les ateliers sous le sol).
# Pièces mobiles : Arbre (axe x), Volant (axe x), Poulie (axe y), Roue et Roue2 (axe y).
YA, ZA = -0.85, 2.72


def _arbre(m, x0, x1, poulies=()):
    """Arbre de transmission (partie « Arbre ») de x0 à x1 ; poulies : [(x, r)]."""
    a = m.partie("Arbre", (0, YA, ZA))
    a.a(ACIER, cyl_x(0.045, x1 - x0, ((x0 + x1) / 2, YA, ZA), 8))
    for x, r in poulies:
        a.a(FER, cyl_x(r, 0.1, (x, YA, ZA), 14))
        a.a(LAITON, cyl_x(r * 0.35, 0.16, (x, YA, ZA), 8))
    return a


def _palier(m, x):
    """Console de fer scellée au mur qui porte l'arbre (bague de laiton)."""
    m.a(FER, bt(0.12, -YA + 0.1, 0.1, (x, (YA + 0.1) / 2, ZA + 0.1)), bt(0.08, 0.08, 0.5, (x, 0.06, ZA - 0.25)))
    m.a(FER, L.membre((x, 0.05, ZA - 0.45), (x, YA * 0.6, ZA + 0.08), 0.025, 0.025, 4))
    m.a(LAITON, cyl_x(0.08, 0.14, (x, YA, ZA), 10))
    m.a(LAITON, T(boule(0.025, 0), (x, YA, ZA + 0.1)))


def _courroie(m, a, ra, b, rb, y, axe_x=False):
    """Courroie de cuir entre deux poulies d'axes parallèles (deux brins droits). a, b : (u, z), u = x (poulies d'axe y)
    ou y (axe_x : poulies d'axe x, la courroie est alors dans le plan x = y donné)."""
    for s in (-1, 1):
        if axe_x: pa, pb = (y, a[0] + s * ra, a[1]), (y, b[0] + s * rb, b[1])
        else: pa, pb = (a[0] + s * ra, y, a[1]), (b[0] + s * rb, y, b[1])
        m.a(BOIS, L.membre(pa, pb, 0.022, 0.022, 4), f=0.8)


def engrenage_geant(m):
    """Engrenage géant à demi encastré dans le sol, contre un mur (diamètre 3 m), entraîné par la roue moyenne,
    elle-même entraînée depuis l'arbre de transmission (renvoi d'angle, poulie, courroie). Largeur 4 m (x -2 .. 2)."""
    r1 = m.partie("Roue", (0, -0.25, 0.6))
    r1.a(BRONZE, T(dents(1.5, 22, 0.25, 0.9), (0, -0.25, 0.6), (90, 0, 0)))
    r1.a(LAITON, T(prisme(12, [0.35, 0.28], [0, 0.4]), (0, -0.25, 0.6), (90, 0, 0)))
    for k in range(6):
        a = k * math.pi / 3
        r1.a(FER, T(prisme(8, [0.25, 0.25], [0, 0.27]), (math.cos(a) * 0.85, -0.25, 0.6 + math.sin(a) * 0.85), (90, 0, 0)))
        b = a + math.pi / 6
        r1.a(LAITON, T(boule(0.04, 0), (math.cos(b) * 0.5, -0.48, 0.6 + math.sin(b) * 0.5)))
    xr, zr = 1.62, 1.75
    r2 = m.partie("Roue2", (xr, -0.45, zr))
    r2.a(LAITON, T(dents(0.62, 12, 0.2, 0.86), (xr, -0.45, zr), (90, 0, 0)))
    r2.a(FER, T(prisme(8, [0.14, 0.12], [0, 0.72]), (xr, -0.45, zr), (90, 0, 0)))
    r2.a(FER, cyl_y(0.17, 0.08, (xr, -1.1, zr), 14))
    r2.a(LAITON, cyl_y(0.06, 0.12, (xr, -1.1, zr), 8))
    # axes scellés dans le mur
    m.a(FER, T(prisme(8, [0.08, 0.08], [0, 0.5]), (0, 0.1, 0.6), (90, 0, 0)), T(prisme(8, [0.06, 0.06], [0, 0.5]), (xr, 0.1, zr), (90, 0, 0)))
    m.a(FER, bt(0.5, 0.2, 0.3, (xr, 0.0, zr - 0.15)))
    # renvoi d'angle sur l'arbre, poulie (partie « Poulie ») et courroie vers la roue moyenne
    m.a(FER, bc(0.34, 0.42, 0.34, (xr, YA, ZA)), bc(0.4, 0.46, 0.05, (xr, YA, ZA + 0.19)))
    m.a(LAITON, cyl_y(0.07, 0.1, (xr, YA - 0.24, ZA), 8))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.a(LAITON, T(boule(0.02, 0), (xr + sx * 0.14, YA - 0.22, ZA + sz * 0.14)))
    p = m.partie("Poulie", (xr, -1.1, ZA))
    p.a(FER, cyl_y(0.13, 0.08, (xr, -1.1, ZA), 14))
    p.a(LAITON, cyl_y(0.05, 0.12, (xr, -1.1, ZA), 8))
    _courroie(m, (xr, ZA), 0.13, (xr, zr), 0.17, -1.1)
    _arbre(m, -2.0, 2.0)
    _palier(m, -1.3); _palier(m, 0.9)
    m.a(PIERRE, bt(3.4, 0.6, 0.06, (0, -0.3, 0)))
    _chaine(m, (2.0, -0.6, 1.2), (1.95, -0.6, 0.05), 7)
    p_burette().poser(m, (-1.2, -0.75, 0.06), 30)
    _flaque(m, (-1.0, -0.8, 0.06), 0.25, None, NOIR)
    m.a(TOILE, T(drap(0.25, 0.2, 0.008, random.Random(3), 0, bosse=0.01, nx=2, ny=2), (-0.7, -0.75, 0.08)), f=0.55)


def arbre_transmission(m):
    """Tronçon d'arbre de transmission de 3 m (x -1,5 .. 1,5) sur deux consoles, entre les machines."""
    _arbre(m, -1.5, 1.5)
    _palier(m, -0.75); _palier(m, 0.75)
    m.a(FER, bt(0.06, 0.04, 0.02, (0, 0.08, 0), droit=True))   # repère d'emprise au pied du mur (invisible au jeu)


def machine_vapeur(m):
    """Machine à vapeur gnome (3 x 1,6 m) : chaudière couchée et foyer, cylindre et bielle, volant (partie « Volant »)
    qui entraîne l'arbre de transmission par une courroie ; cheminée (fumée dans Unity), manomètre, charbon."""
    rnd = random.Random(7)
    m.a(PIERRE, bt(3.0, 1.5, 0.28, (0, -0.8, 0)))
    m.a(FER, bt(3.04, 1.54, 0.05, (0, -0.8, 0.28)))
    # chaudière couchée, frettée de laiton
    m.a(CUIVRE, cyl_x(0.5, 1.5, (-0.7, -0.85, 0.85), 16))
    for x in (-1.35, -0.95, -0.45, -0.05):
        m.a(LAITON, cyl_x(0.53, 0.06, (x, -0.85, 0.85), 16))
    m.a(FER, T(prisme(16, [0.5, 0.46], [0, 0.06]), (-1.45, -0.85, 0.85), (0, -90, 0)))
    for x in (-1.2, -0.2):
        m.a(FER, bt(0.16, 0.9, 0.4, (x, -0.85, 0.3)))
    # foyer : porte ouverte, braises
    m.a(FER, bc(0.4, 0.06, 0.34, (-1.0, -1.37, 0.62)))
    m.l(FEU, bc(0.3, 0.02, 0.22, (-1.0, -1.405, 0.62), droit=True))
    m.a(FER, bc(0.4, 0.04, 0.34, (-0.72, -1.5, 0.62), (0, 0, -60)))
    # cheminée
    m.a(FER, T(cyl(0.16, 1.55, 12), (-1.05, -0.75, 1.25)))
    m.a(LAITON, T(cyl(0.22, 0.12, 12), (-1.05, -0.75, 2.75)))
    # dôme de vapeur, manomètre, sifflet
    m.a(LAITON, T(prisme(12, [0.2, 0.18, 0.08], [0, 0.18, 0.26]), (-0.4, -0.85, 1.3)))
    m.a(LAITON, cyl_y(0.12, 0.06, (-0.15, -1.35, 1.0), 14))
    m.a(CADRAN, cyl_y(0.095, 0.02, (-0.15, -1.39, 1.0), 14))
    m.a(ROUGE, bc(0.015, 0.01, 0.08, (-0.13, -1.405, 1.02), (0, 30, 0), droit=True))
    # cylindre moteur, tige et bielle vers le volant
    m.a(FER, cyl_x(0.22, 0.6, (0.35, -0.85, 0.75), 12))
    m.a(LAITON, cyl_x(0.25, 0.05, (0.07, -0.85, 0.75), 12), cyl_x(0.25, 0.05, (0.63, -0.85, 0.75), 12))
    m.a(CUIVRE, L.tube((-0.2, -0.85, 1.3), (0.35, -0.85, 1.3), (0.35, -0.85, 0.97), 0.05, 0.05, 8, 4))
    m.a(ACIER, cyl_x(0.04, 0.5, (0.85, -0.85, 0.75), 8))
    m.a(FER, bt(0.12, 0.3, 1.15, (1.2, -0.45, 0.33)), bt(0.12, 0.3, 1.15, (1.2, -1.25, 0.33)))
    v = m.partie("Volant", (1.2, -0.85, 1.25))
    v.a(FER, T(L.tore(0.78, 0.07, 24, 6), (1.2, -0.85, 1.25), (0, 90, 0)))
    v.a(FER, cyl_x(0.16, 0.2, (1.2, -0.85, 1.25), 12))
    for k in range(6):
        a = k * math.pi / 3
        v.a(FER, L.membre((1.2, -0.85 + math.cos(a) * 0.12, 1.25 + math.sin(a) * 0.12),
                          (1.2, -0.85 + math.cos(a) * 0.74, 1.25 + math.sin(a) * 0.74), 0.035, 0.025, 4))
    v.a(FER, cyl_x(0.2, 0.08, (0.98, -0.85, 1.25), 14))
    v.a(LAITON, cyl_x(0.07, 0.16, (1.04, -0.85, 1.25), 8))
    v.a(ACIER, L.membre((1.08, -0.85 + 0.15, 1.25), (0.85, -0.85, 0.75), 0.03, 0.03, 4))
    # courroie du volant (poulie de 0,2) à la poulie de l'arbre (0,25)
    _courroie(m, (YA, ZA), 0.25, (-0.85, 1.25), 0.2, 0.98, axe_x=True)
    _arbre(m, 0.6, 1.5, poulies=[(0.98, 0.25)])
    _palier(m, 0.8)
    # charbon et pelle devant le foyer, burette
    for k in range(14):
        m.a(NOIR, T(boule(rnd.uniform(0.06, 0.11), 0), (-1.0 + rnd.uniform(-0.35, 0.35), -1.75 + rnd.uniform(-0.15, 0.15), 0.05)), f=0.85)
    m.a(BOIS, L.membre((-0.45, -1.7, 0.03), (-0.2, -1.55, 0.7), 0.02, 0.02, 4))
    m.a(FER, bc(0.2, 0.25, 0.03, (-0.5, -1.78, 0.04), (10, 0, 30)))
    p_burette().poser(m, (0.55, -1.45, 0.33), 20)



# ---------- Cage de l'escalier effondré du hall d'arrivée (retour de Roman du 17/12 : salle d'arrivée refaite) ----------

PAVE = ((5, 0), 0.36, 0.58)   # le pavé du sol de l'étage 3 (etage1_sol.py, mode etage3)


def _vers(bm, pos, ax, pente):
    """Pièce dont l'axe +x pointe vers le centre du trou (angle ax, en degrés, du centre vers la pièce), penchée
    de pente degrés vers le vide."""
    T(bm, (0, 0, 0), (0, pente, 0))
    return T(bm, pos, (0, 0, ax + 180))


def escalier_effondre(m):
    """Ancien escalier à vis des gnomes, effondré : trou de 3 x 3 m vers l'étage 2 (le sol est percé dans Unity), bord
    de pavés cassés qui penchent vers le vide et arrondissent le trou, fût central brisé et penché, quelques marches
    encore accrochées qui plongent dans le noir, balustrade de laiton arrachée. Les lutins ont barré le trou
    (tréteaux, planche, panneau « danger », lanterne) et noué une corde à un poteau pour descendre voir."""
    rnd = random.Random(11)
    R = 1.2
    # bord déchiqueté : pavés cassés sur le pourtour (le carré moins un disque irrégulier)
    pas = 0.3
    for i in range(11):
        for j in range(11):
            x = -1.5 + i * pas + rnd.uniform(-0.04, 0.04); y = -1.5 + j * pas + rnd.uniform(-0.04, 0.04)
            d = math.hypot(x, y)
            if d < R + rnd.uniform(-0.06, 0.16) or max(abs(x), abs(y)) > 1.52: continue
            pres = max(0.0, 1 - (d - R) / 0.45)
            ax = math.degrees(math.atan2(y, x))
            w = rnd.uniform(0.27, 0.38)
            bm = B(w, w * rnd.uniform(0.75, 1.0), 0.08, 0.012)
            T(bm, (0, 0, 0), (0, 0, rnd.uniform(-25, 25)))
            m.a(PAVE, _vers(bm, (x, y, 0.015 - pres * 0.06), ax, pres * rnd.uniform(8, 22)), f=rnd.uniform(0.5, 0.7))
    # dalles tombées à moitié dans le trou
    for ax in (25, 140, 230, 300):
        a = math.radians(ax + rnd.uniform(-10, 10))
        bm = B(0.5, 0.42, 0.08, 0.012)
        m.a(PAVE, _vers(bm, (math.cos(a) * (R - 0.12), math.sin(a) * (R - 0.12), -0.2), math.degrees(a), rnd.uniform(35, 55)), f=0.5)
    # fût central brisé, penché ; marches de fonte encore accrochées qui descendent en vis dans le noir
    m.a(FER, T(cyl(0.13, 2.1, 10, -1.6), (0, 0, 0), (12, -8, 0)))
    m.a(FER, T(prisme(10, [0.16, 0.16, 0.13], [0, 0.04, 0.12]), (0, 0, -1.6)))
    haut = Vector((0, 0, 0.5)); haut.rotate(Euler((math.radians(12), math.radians(-8), 0)))
    m.a(FER, T(prisme(5, [0.14, 0.09, 0.0], [0, 0.12, 0.2]), tuple(haut), (12, -8, 0)))   # cassure
    for k in range(6):
        a = math.radians(190 + k * 28)
        z = -0.08 - k * 0.2
        bm = B(1.0, 0.36, 0.06, 0.01)
        T(bm, (0.6, 0, 0), (0, 0, 0))
        T(bm, (0, 0, 0), (rnd.uniform(-6, 6), rnd.uniform(4, 12), 0))
        m.a(FER, T(bm, (0, 0, z), (0, 0, math.degrees(a))), f=0.45)
        m.a(LAITON, T(cyl(0.015, 0.7, 4), (math.cos(a) * 1.05, math.sin(a) * 1.05, z)), f=0.6)
    # balustrade de laiton : poteaux sur le bord, main courante en arc, arrachée d'un côté et pendante dans le vide
    angles = [-30 + k * 30 for k in range(7)]   # -30 .. 150
    pts = []
    for k, ad in enumerate(angles):
        a = math.radians(ad)
        r = 1.42
        p = (math.cos(a) * r, math.sin(a) * r)
        pench = 0 if k < 5 else 18 * (k - 4)
        top = (p[0] - math.cos(a) * math.sin(math.radians(pench)) * 0.7, p[1] - math.sin(a) * math.sin(math.radians(pench)) * 0.7,
               0.7 * math.cos(math.radians(pench)))
        m.a(LAITON, L.membre((p[0], p[1], 0.02), top, 0.025, 0.02, 6), f=0.62)
        m.a(LAITON, T(prisme(6, [0.05, 0.05], [0, 0.06]), (p[0], p[1], 0.0)))
        pts.append(top)
    for a_, b_ in zip(pts, pts[1:]):
        m.a(LAITON, L.membre(a_, b_, 0.028, 0.028, 6), f=0.6)
    # main courante arrachée qui pend dans le trou
    a = math.radians(-30)
    p0 = pts[0]
    m.a(LAITON, L.membre(p0, (math.cos(a) * 0.9, math.sin(a) * 0.9 - 0.2, 0.3), 0.028, 0.028, 6))
    m.a(LAITON, L.membre((math.cos(a) * 0.9, math.sin(a) * 0.9 - 0.2, 0.3), (math.cos(a) * 0.7, math.sin(a) * 0.5, -0.6), 0.028, 0.028, 6))
    # barrage des lutins côté +y (vers le point d'arrivée) : deux tréteaux, une planche, un panneau, une lanterne
    for x in (-0.95, 0.95):
        for s in (-1, 1):
            m.a(BOIS, L.membre((x + s * 0.18, 1.72 - 0.15, 0.0), (x, 1.72, 0.62), 0.03, 0.03, 4))
            m.a(BOIS, L.membre((x + s * 0.18, 1.72 + 0.15, 0.0), (x, 1.72, 0.62), 0.03, 0.03, 4))
        m.a(BOIS, bc(0.5, 0.07, 0.06, (x, 1.72, 0.62)))
    m.a(BOIS_CLAIR, bc(2.6, 0.22, 0.05, (0, 1.72, 0.68), (0, 2, 1)))
    m.a(BOIS_CLAIR, bc(0.56, 0.035, 0.38, (0.35, 1.62, 0.95), (6, 0, -4)))
    m.a(ROUGE, bc(0.48, 0.01, 0.06, (0.35, 1.598, 1.04), (6, 0, -4)), f=0.5)
    m.a(ROUGE, bc(0.06, 0.01, 0.16, (0.35, 1.598, 0.92), (6, 0, -4)), f=0.5)
    m.a(ROUGE, T(prisme(6, [0.03, 0.03], [0, 0.01]), (0.35, 1.598, 0.82), (96, 0, -4)), f=0.5)
    p_lanterne().poser(m, (-1.4, 1.95, 0.0), 20)
    # corde nouée à un poteau de la balustrade, qui descend dans le trou
    pt = pts[2]
    m.a(CORDE, L.membre(pt, (pt[0] * 0.55, pt[1] * 0.55, 0.0), 0.018, 0.018, 5))
    m.a(CORDE, L.membre((pt[0] * 0.55, pt[1] * 0.55, 0.0), (pt[0] * 0.45, pt[1] * 0.45, -1.4), 0.018, 0.018, 5))
    m.a(CORDE, T(L.tore(0.05, 0.016, 8, 4), (pt[0], pt[1], 0.45)))
    # gravats sur le bord
    for k in range(16):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(1.3, 1.9)
        m.a(PAVE, T(boule(rnd.uniform(0.05, 0.12), 0), (math.cos(a) * d, math.sin(a) * d, 0.04)), f=rnd.uniform(0.4, 0.6))



def passage_secret(m):
    """Entrée de l'escalier secret derrière le rayonnage pivotant (mur en +y, 3 x 2,7 m) : encadrement de pierre et de
    laiton, ouverture sombre où l'on devine les marches qui descendent vers l'étage 2, une lanterne posée sur la
    première marche (la lueur chaude, avec la lumière de Unity), traces de pas poussiéreuses."""
    rnd = random.Random(23)
    w, h = 1.7, 2.35
    # fond : l'escalier qui s'enfonce (marches de plus en plus sombres), sur la face du mur
    m.a(NOIR, bt(w, 0.02, h, (0, 0.06, 0)), f=0.97)
    for k in range(6):
        z = 0.02 + k * 0.16
        m.a(PAVE, bt(w - 0.04, 0.03, 0.05, (0, 0.03, z)), f=min(0.95, 0.5 + k * 0.09))
        m.a(PAVE, bt(w - 0.04, 0.025, 0.11, (0, 0.045, z + 0.05)), f=min(0.97, 0.75 + k * 0.05))
    # première marche, dans la pièce
    m.a(PAVE, bt(w, 0.4, 0.06, (0, -0.15, 0)), f=0.45)
    # encadrement : jambages de pierre en gros blocs, linteau, filets de laiton, rivets
    for s in (-1, 1):
        z = 0.0
        while z < h:
            hb = min(rnd.uniform(0.42, 0.6), h - z)
            m.a(PIERRE, bt(0.32, 0.16, hb - 0.015, (s * (w / 2 + 0.16), -0.05, z)), f=rnd.uniform(0.5, 0.68))
            z += hb
        m.a(LAITON, bt(0.04, 0.03, h, (s * (w / 2 + 0.01), -0.13, 0)), f=0.6)
    m.a(PIERRE, bt(w + 0.7, 0.18, 0.3, (0, -0.06, h)), f=0.55)
    m.a(LAITON, bt(w + 0.1, 0.03, 0.05, (0, -0.15, h - 0.02)), f=0.55)
    m.a(LAITON, bt(0.5, 0.02, 0.16, (0, -0.16, h + 0.07)), f=0.4)
    # lanterne des lutins sur la première marche, corde de repère qui descend
    p_lanterne().poser(m, (0.45, -0.15, 0.06), 15)
    m.a(CORDE, L.membre((-0.62, -0.08, 1.3), (-0.45, 0.02, 0.4), 0.015, 0.015, 5))
    m.a(FER, T(boule(0.03, 0), (-0.64, -0.1, 1.3)))
    # traces de poussière qui sortent du passage
    for k in range(7):
        x = rnd.uniform(-0.5, 0.5); y = -0.45 - k * 0.25
        m.a(PAVE, T(B(0.09, 0.16, 0.004, 0), (x, y, 0.06), (0, 0, rnd.uniform(-20, 20))), f=0.25)


MODELES = {
    "Structure": {"Tuyaux_Mur": tuyaux_mur, "Rayonnage_Pivotant": rayonnage_pivotant, "Escalier_Effondre": escalier_effondre,
                  "Gravats": gravats, "Mur_Crible": mur_crible, "Engrenage_Geant": engrenage_geant, "Plans_Mur": plans_mur,
                  "Porte_Hangar": porte_hangar, "Arbre_Transmission": arbre_transmission,
                  "Passage_Secret": passage_secret},
    "Lumieres": {"Lampadaire": lampadaire, "Ampoule_Murale": ampoule_murale, "Chaudiere": chaudiere, "Bobine": bobine,
                 "Bobine_Cassee": bobine_cassee, "Machine_Vapeur": machine_vapeur},
    "Machines": {"Cible_Rail": cible_rail, "Rail_Cible": rail_cible, "Couverture": couverture, "Couverture_Cassee": couverture_cassee,
                 "Sacs_Sable": sacs_sable, "Reveil": reveil, "Tapis_Roulant": tapis_roulant, "Bouche_Vapeur": bouche_vapeur,
                 "Rigole": rigole, "Passerelle": passerelle, "Wagonnet": wagonnet, "Rails_Wagonnet": rails_wagonnet,
                 "Presse": presse, "Alambic": alambic},
    "Decor": {"Etabli": etabli, "Etagere_Pieces": etagere_pieces, "Caisse_Gnome": caisse_gnome, "Caisse_Grenades": caisse_grenades,
              "Baril": baril, "Bonbonne": bonbonne, "Marmite_Vapeur": marmite_vapeur, "Lit_Camp": lit, "Tableau_Noir": tableau_noir,
              "Mannequin": mannequin, "Table_Longue": table_longue, "Banc": banc, "Creuset": creuset,
              "Pupitre_Controle": pupitre_controle, "Automate": automate, "Maquette_Dirigeable": maquette_dirigeable,
              "Autel_Etoiles": autel_etoiles, "Panier_Village": panier_village, "Fioles_Remede": fioles_remede,
              "Tas_Charbon": tas_charbon, "Ardoise": ardoise, "Cordages": cordages, "Ancre": ancre, "Lingots": lingots},
    "Vie": {"Vie_Outils_Sol": vie_outils_sol, "Vie_Bougies": vie_bougies, "Vie_Repas": vie_repas, "Vie_Papiers": vie_papiers,
            "Vie_Paquetage": vie_paquetage, "Vie_Tabouret": vie_tabouret, "Vie_Tabouret_Renverse": vie_tabouret_renverse,
            "Vie_Seau_Balai": vie_seau_balai, "Vie_Feu_Camp": vie_feu_camp, "Vie_Corde_Linge": vie_corde_linge,
            "Vie_Horloge_Murale": vie_horloge_murale, "Vie_Outils_Mur": vie_outils_mur, "Vie_Etagere_Murale": vie_etagere_murale,
            "Vie_Affiche": vie_affiche},  # pièces mobiles : Balancier (horloge) ; Roue, Roue2, Poulie, Arbre (Engrenage_Geant) ; Volant, Arbre (Machine_Vapeur)
}


def principal():
    erreurs = []
    for dossier, liste in MODELES.items():
        os.makedirs(SORTIE + "/" + dossier, exist_ok=True)
        for nom, f in liste.items():
            if SEULS and nom not in SEULS: continue
            try:
                L.reset(); L._mat = None; _alea.seed(sum(ord(c) * (i + 1) for i, c in enumerate(nom)))
                global _mat_lueur; _mat_lueur = None
                m = Modele(nom)
                f(m)
                m.construire()
                bpy.context.view_layer.update()
                print("MODELE", dossier, nom, "TRIANGLES", L.triangles())
                if APERCUS: L.apercu(APERCUS + "/" + nom + ".png", taille=360, vues=1, yaw=45, pitch=40, marge=1.05)
                L.exporter(SORTIE + "/" + dossier + "/" + nom + ".fbx")
            except Exception as e:
                import traceback; traceback.print_exc()
                erreurs.append(nom)
    print("ERREURS", erreurs)


principal()
