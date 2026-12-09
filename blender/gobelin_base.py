# Base commune des gobelins de l'étage 2 : atlas cartoon (peint par le script), UV par pièce, corps du gobelin
# (tête, cou, tronc, bras, jambes, culotte, ceinture), squelette et animations communes (attente, marche, coup reçu,
# mort). Chaque gobelin (gobelin_epee.py, gobelin_fioles.py…) ajoute sa tenue, son arme et ses attaques.
# Repère Blender : z en haut, face vers -y, pieds en z = 0. Le gobelin a la taille d'un lutin (~1.1 m).
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, sphere, prisme, membre, tore, tube, arrondie as A, adoucie as S
from mathutils import Vector, Matrix
import bpy, bmesh
import numpy as np
import gobelin_rig as R

ICI = os.path.dirname(os.path.abspath(__file__))
ATLAS = ICI + "/gobelin_atlas.png"     # atlas commun à tous les gobelins (un seul matériau dans Unity)

# ================= Atlas cartoon (4 x 4 cases de 256 px) =================
C = 256
CASES = {"peau": (0, 0), "peau_sombre": (1, 0), "cuir": (2, 0), "piece": (3, 0),
         "toile": (0, 1), "rouille": (1, 1), "corde": (2, 1), "lame": (3, 1),
         "poignee": (0, 2), "noir": (1, 2), "ivoire": (2, 2), "piece_toile": (3, 2),
         "verre": (0, 3, 0.0, 0.5), "verre_clair": (0, 3, 0.5, 1.0), "laiton": (1, 3), "toile_tachee": (2, 3), "liege": (3, 3, 0.0, 0.5), "bois": (3, 3, 0.5, 1.0)}

def bruit(freq, graine):
    r = np.random.RandomState(graine).rand(freq + 1, freq + 1)
    t = np.linspace(0, freq, C, endpoint=False)
    i = t.astype(int); f = t - i
    f = f * f * (3 - 2 * f)
    a = r[i][:, i]; b = r[i][:, i + 1]; c = r[i + 1][:, i]; d = r[i + 1][:, i + 1]
    fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

def fbm(graine, freqs=(4, 8, 16), poids=(0.55, 0.3, 0.15)):
    return sum(w * bruit(fq, graine + k) for k, (fq, w) in enumerate(zip(freqs, poids)))

def paliers(x, n=3):
    """Posterise : quelques teintes franches (rendu cartoon)."""
    return np.floor(np.clip(x, 0, 0.999) * n) / (n - 1)

def teinte(base, ombre, m):
    base = np.array(base); ombre = np.array(ombre)
    return base[None, None, :] * (1 - m[..., None]) + ombre[None, None, :] * m[..., None]

yy, xx = np.mgrid[0:C, 0:C]

def points(img, couleur, masque):
    img[masque] = couleur

def coutures(img, couleur, marge=12, pas=14, long=8, ep=3):
    """Points de couture le long du bord de la case."""
    m = np.zeros((C, C), bool)
    tiret = lambda t: ((t % pas) < long) & (t > marge) & (t < C - marge)
    for d in (xx, C - 1 - xx):
        m |= (abs(d - marge) < ep / 2) & tiret(yy)
    for d in (yy, C - 1 - yy):
        m |= (abs(d - marge) < ep / 2) & tiret(xx)
    img[m] = couleur

def case_peau(sombre=False):
    base = (0.45, 0.62, 0.26) if not sombre else (0.36, 0.52, 0.21)
    return teinte(base, (base[0] * 0.82, base[1] * 0.84, base[2] * 0.75), paliers(bruit(3, 11), 2) * 0.8)

def case_cuir(clair=False):
    base = (0.46, 0.28, 0.15) if not clair else (0.62, 0.43, 0.25)
    img = teinte(base, (base[0] * 0.8, base[1] * 0.78, base[2] * 0.75), paliers(bruit(3, 21 if not clair else 23), 2) * 0.8)
    coutures(img, (0.8, 0.72, 0.55) if not clair else (0.32, 0.2, 0.1), pas=22, long=12, ep=4)
    return img

def case_toile(clair=False):
    base = (0.58, 0.5, 0.33) if not clair else (0.45, 0.42, 0.5)
    img = teinte(base, (base[0] * 0.82, base[1] * 0.8, base[2] * 0.78), paliers(bruit(3, 31), 2) * 0.8)
    if clair: coutures(img, (0.2, 0.15, 0.1), pas=22, long=12, ep=4)
    return img

def case_rouille():
    img = np.zeros((C, C, 3)) + (0.42, 0.41, 0.42)
    r = bruit(3, 61)
    img[r > 0.6] = (0.58, 0.3, 0.13)
    return img

def case_corde():
    img = np.zeros((C, C, 3)) + (0.72, 0.62, 0.42)
    img[((xx + yy) % 24) < 8] = (0.55, 0.45, 0.28)
    img[((xx + yy) % 24) == 8] = (0.4, 0.32, 0.2)
    return img

def case_lame():
    img = np.zeros((C, C, 3)) + (0.6, 0.61, 0.63)
    img[yy > C * 0.75] = (0.5, 0.51, 0.54)
    img[bruit(3, 81) > 0.65] = (0.56, 0.31, 0.15)
    return img

def case_poignee():
    img = np.zeros((C, C, 3)) + (0.3, 0.2, 0.13)
    img[((yy + xx // 3) % 32) < 6] = (0.2, 0.13, 0.08)
    return img

def case_verre():
    # moitié basse : poison vert vif (case "verre") ; moitié haute : verre clair (case "verre_clair")
    img = np.zeros((C, C, 3)) + (0.3, 0.78, 0.22)
    img[bruit(6, 111) > 0.7] = (0.45, 0.9, 0.3)               # bulles
    img[yy >= C // 2] = (0.78, 0.92, 0.9)
    return img

def case_laiton():
    img = np.zeros((C, C, 3)) + (0.66, 0.5, 0.22)
    img[bruit(3, 91) > 0.62] = (0.42, 0.45, 0.25)             # vert-de-gris
    return img

def case_toile_tachee():
    img = case_toile()
    t = bruit(12, 101)
    img[t > 0.78] = (0.42, 0.55, 0.22)                        # petites taches de poison
    img[t > 0.86] = (0.3, 0.42, 0.15)
    return img

def case_bois():
    # moitié basse : liège (beige piqueté) ; moitié haute : planches (brun, veines et joints)
    img = np.zeros((C, C, 3)) + (0.74, 0.58, 0.38)
    img[bruit(24, 121) > 0.68] = (0.55, 0.4, 0.24)
    haut = yy >= C // 2
    planche = teinte((0.52, 0.35, 0.2), (0.4, 0.26, 0.15), paliers(bruit(5, 131), 2))
    img[haut] = planche[haut]
    img[haut & ((xx % 64) < 5)] = (0.28, 0.18, 0.1)
    return img

def generer_atlas():
    atlas = np.zeros((4 * C, 4 * C, 3))
    cases = {"peau": case_peau(), "peau_sombre": case_peau(True), "cuir": case_cuir(), "piece": case_cuir(True),
             "toile": case_toile(), "rouille": case_rouille(), "corde": case_corde(), "lame": case_lame(),
             "poignee": case_poignee(), "noir": np.zeros((C, C, 3)) + 0.025,
             "ivoire": np.zeros((C, C, 3)) + (0.86, 0.8, 0.6), "piece_toile": case_toile(True),
             "verre": case_verre(), "laiton": case_laiton(), "toile_tachee": case_toile_tachee(), "bois": case_bois()}
    for nom, img in cases.items():
        cx, cy = CASES[nom][:2]
        atlas[cy * C:(cy + 1) * C, cx * C:(cx + 1) * C] = np.clip(img, 0, 1)
    rgba = np.concatenate([atlas, np.ones((4 * C, 4 * C, 1))], axis=2)   # ligne 0 = bas de l'image (Blender)
    im = bpy.data.images.new("gobelin_atlas", 4 * C, 4 * C)
    im.pixels = rgba.astype(np.float32).ravel()
    im.filepath_raw = ATLAS; im.file_format = 'PNG'; im.save()
    return im

# ================= UV : projection cubique de chaque pièce dans sa case =================
def uv(bm, case):
    lay = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    cx, cy, *dv = CASES[case]
    v0, v1 = dv if dv else (0.0, 1.0)      # une case peut n'utiliser qu'une bande (ex. verre : bas / haut)
    vs = [v.co for v in bm.verts]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    pad = 6 / (4 * C)
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        a, b = [(1, 2), (0, 2), (0, 1)][ax]
        ea = max(mx[a] - mn[a], 1e-4); eb = max(mx[b] - mn[b], 1e-4)
        for l in f.loops:
            u = (l.vert.co[a] - mn[a]) / ea; v = (l.vert.co[b] - mn[b]) / eb
            v = v0 + v * (v1 - v0)
            l[lay].uv = (cx / 4 + pad + u * (0.25 - 2 * pad), cy / 4 + pad + v * (0.25 - 2 * pad))
    return bm

def materiau_gobelin(im):
    m = bpy.data.materials.new("Gobelin")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = im
    nt.links.new(t.outputs[0], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.85
    return m

def miroir_x(bm):
    bmesh.ops.transform(bm, matrix=Matrix.Diagonal((-1, 1, 1, 1)), verts=bm.verts)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return bm

def membre_lisse(a, c, b, r0, r1, n=12, pas=12):
    """Comme L.tube, mais le repère de chaque anneau est transporté le long de la courbe (aucune torsion)."""
    a, c, b = Vector(a), Vector(c), Vector(b)
    pts = [(1 - t) ** 2 * a + 2 * (1 - t) * t * c + t * t * b for t in (i / pas for i in range(pas + 1))]
    bm = bmesh.new()
    d0 = (pts[1] - pts[0]).normalized()
    x = d0.cross(Vector((1, 0, 0)) if abs(d0.x) < 0.9 else Vector((0, 1, 0))).normalized()
    anneaux, dprec = [], d0
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, pas)] - pts[max(i - 1, 0)]).normalized()
        x = (x - d * x.dot(d)).normalized()          # transport : on garde x perpendiculaire à la courbe
        y = d.cross(x)
        r = r0 + (r1 - r0) * i / pas
        anneaux.append([bm.verts.new(p + (x * math.cos(2 * math.pi * k / n) + y * math.sin(2 * math.pi * k / n)) * r) for k in range(n)])
    for u, v in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], v[(k + 1) % n], v[k]))
    for anneau, dirn, r in ((anneaux[0], -(pts[1] - pts[0]).normalized(), r0), (anneaux[-1], (pts[-1] - pts[-2]).normalized(), r1)):
        centre = sum((v.co for v in anneau), Vector()) / n
        bout = bm.verts.new(centre + dirn * r * 0.6)
        for k in range(n): bm.faces.new((anneau[k], anneau[(k + 1) % n], bout))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def sangle(points, normales, largeur, ep, fermee=True):
    """Bande plate (section rectangulaire) qui suit des points posés sur le corps ; normales = côté extérieur."""
    bm = bmesh.new()
    n = len(points)
    sections = []
    for i, (p, nn) in enumerate(zip(points, normales)):
        a = points[(i - 1) % n] if fermee or i > 0 else p
        b = points[(i + 1) % n] if fermee or i < n - 1 else p
        t = (b - a).normalized()
        cote = t.cross(nn).normalized()
        nn = cote.cross(t).normalized()
        sections.append([bm.verts.new(p + cote * (sx * largeur / 2) + nn * (sy * ep / 2))
                         for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    paires = list(zip(sections, sections[1:] + ([sections[0]] if fermee else [])))
    for u, v in paires:
        for k in range(4): bm.faces.new((u[k], u[(k + 1) % 4], v[(k + 1) % 4], v[k]))
    if not fermee:
        bm.faces.new(sections[0][::-1]); bm.faces.new(sections[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def rayons(bms):
    """Fonction tir(origine, direction) -> (point, normale) ou None : premier point touché sur les pièces bms."""
    from mathutils.bvhtree import BVHTree
    tout = bmesh.new()
    for b in bms:
        me = bpy.data.meshes.new("_s"); b.to_mesh(me); tout.from_mesh(me); bpy.data.meshes.remove(me)
    arbre = BVHTree.FromBMesh(tout)
    tout.free()
    def tir(origine, direction):
        p, n, _, _ = arbre.ray_cast(Vector(origine), Vector(direction).normalized())
        return (p, n) if p is not None else None
    return tir


# ================= Modèle =================
def sym(f):
    for s in (-1, 1): f(s)


class Gobelin:
    """Collecte les pièces (bmesh, case de l'atlas) puis les assemble en un objet."""
    def __init__(self):
        L.reset()
        self.mat = materiau_gobelin(generer_atlas())
        self.pieces = []

    def P(self, bm, case, os=None):
        """os : nom d'os imposé à toute la pièce (pièce rigide, ex. épaulière sur le bras)."""
        self.pieces.append((bm, case, os)); return bm

    def assembler(self, nom):
        self.forces, i = {}, 0           # indice de sommet -> [os imposé] (pour equiper)
        for bm, case, os_ in self.pieces:
            n = len(bm.verts)
            if os_:
                for k in range(i, i + n): self.forces[k] = [os_]
            i += n
        bms = [uv(bm, case) for bm, case, _ in self.pieces]
        ob = L.objet(nom, L.fusionner(*bms))
        ob.data.materials.append(self.mat)
        L.lisser(ob, 40)
        self.pieces = []
        return ob


def tete(P, H, k=1.0):
    """Tête de gobelin (crâne, sourcils, yeux noirs, long nez, bouche, oreilles) centrée en H, à l'échelle k."""
    H0 = Vector()
    locales = []
    def Q(bm, case): locales.append((bm, case)); return bm
    # --- tête trop grosse, penchée en avant ---
    Q(T(sphere(0.165, 18, 12, 1.08, 1.0, 0.92), H0), "peau")                                    # crâne
    sym(lambda s: Q(T(sphere(0.036, 12, 8, 1.3, 0.6, 0.4), H0 + Vector((s * 0.06, -0.148, 0.04)), (0, s * -22, s * 8)), "peau_sombre"))  # sourcils froncés
    sym(lambda s: Q(T(sphere(0.03, 12, 8, 1, 0.55, 1.1), H0 + Vector((s * 0.062, -0.155, 0.005))), "noir"))  # yeux noirs
    Q(membre_lisse(H0 + Vector((0, -0.16, 0.0)), H0 + Vector((0, -0.235, -0.02)), H0 + Vector((0, -0.255, -0.075)), 0.03, 0.014, 10, 8), "peau_sombre")  # long nez
    Q(T(sphere(0.0145, 10, 6), H0 + Vector((0, -0.256, -0.077))), "peau_sombre")  # bout du nez arrondi
    def bouche():
        # fente fine collée à la surface du crâne (ellipsoïde 0.178 x 0.165 x 0.152), légèrement en coin
        def surf(dx, dz, dehors=0.003):
            k = 1 - (dx / 0.178) ** 2 - (dz / 0.152) ** 2
            return H0 + Vector((dx, -(0.165 * math.sqrt(k) + dehors), dz))
        a, m, b = surf(-0.055, -0.078), surf(0.0, -0.092), surf(0.062, -0.07)
        Q(tube(a, 2 * m - (a + b) / 2, b, 0.0065, 0.0075, 8, 10), "noir")
        c = surf(0.03, -0.088, 0.0)
        Q(T(prisme(6, [0.008, 0.0], [0, -0.018]), c), "ivoire")                                    # petit croc
    bouche()
    def oreille(s):
        bm = membre_lisse((0, 0, 0), (0.14, 0, 0.04), (0.29, 0.03, 0.12), 0.06, 0.004, 10, 8)
        bmesh.ops.transform(bm, matrix=Matrix.Diagonal((1, 0.35, 1, 1)), verts=bm.verts)
        T(bm, rot=(0, 0, 12))
        if s < 0: miroir_x(bm)
        Q(T(bm, H0 + Vector((s * 0.14, 0.02, 0.02))), "peau")
    sym(oreille)

    for bm, case in locales:
        bmesh.ops.transform(bm, matrix=Matrix.Translation(H) @ Matrix.Scale(k, 4), verts=bm.verts)
        P(bm, case)


def corps_base(P, bras_x=(0.165, 0.25, 0.26), epaules=False):
    """Corps nu + culotte + ceinture de corde. Rend les points d'articulation (repère du modèle).
    bras_x : écart (x) de l'épaule, du coude et du poignet. epaules : épaules rondes qui relient bras et tronc."""
    H = Vector((0, -0.11, 0.86))
    tete(P, H)

    # --- cou et tronc voûté (ventre rond) ---
    P(membre((0, -0.03, 0.62), H + Vector((0, 0.03, -0.1)), 0.06, 0.055, 12), "peau")
    tronc = prisme(14, [0.12, 0.155, 0.165, 0.15, 0.11], [0.36, 0.44, 0.53, 0.63, 0.7], ry=0.82,
                   decal=[(0, 0.0), (0, -0.02), (0, -0.03), (0, -0.03), (0, -0.05)])
    P(S(tronc, 1), "peau")

    # --- bras longs (droite = épée) ---
    EP = {s: Vector((s * bras_x[0], -0.04, 0.655)) for s in (-1, 1)}
    CO = {s: Vector((s * bras_x[1], -0.07, 0.48)) for s in (-1, 1)}
    PO = {s: Vector((s * bras_x[2], -0.15, 0.35)) for s in (-1, 1)}
    def bras(s):
        P(membre_lisse(EP[s], 2 * CO[s] - (EP[s] + PO[s]) / 2, PO[s], 0.048, 0.034, 12, 12), "peau")
        m = PO[s] + Vector((0, -0.015, -0.045))
        P(T(sphere(0.05, 12, 8, 0.8, 1.0, 1.15), m), "peau")                                     # main en moufle
        P(T(sphere(0.022, 10, 6, 1, 1, 1.3), m + Vector((-s * 0.032, -0.03, 0.01))), "peau")             # pouce
    sym(bras)
    if epaules:
        sym(lambda s: P(T(sphere(0.068, 14, 10, 1.15, 1.0, 0.85), EP[s] + Vector((-s * 0.02, 0.0, -0.005)), (0, s * 20, 0)), "peau"))

    # --- jambes courtes fléchies, grands pieds nus ---
    HA = {s: Vector((s * 0.085, 0.0, 0.38)) for s in (-1, 1)}
    GE = {s: Vector((s * 0.11, -0.06, 0.2)) for s in (-1, 1)}
    CH = {s: Vector((s * 0.11, 0.0, 0.065)) for s in (-1, 1)}
    def jambe(s):
        P(membre_lisse(HA[s], 2 * GE[s] - (HA[s] + CH[s]) / 2, CH[s], 0.058, 0.036, 12, 12), "peau")
        P(T(sphere(0.065, 14, 8, 0.85, 1.6, 0.55), (s * 0.115, -0.07, 0.035)), "peau")          # grand pied simple
    sym(jambe)

    # --- culotte de toile (jusqu'aux genoux, bas effiloché) ---
    P(S(prisme(14, [0.13, 0.165, 0.16], [0.3, 0.38, 0.46], ry=0.85, decal=[(0, 0), (0, -0.02), (0, -0.02)]), 1), "toile")
    def culotte(s):
        bm = tube(HA[s] + Vector((0, 0, 0.03)), (HA[s] + GE[s]) / 2, GE[s] + (HA[s] - GE[s]) * 0.15, 0.078, 0.064, 12, 5)
        P(bm, "toile")
        # pièce rapiécée sur une cuisse
        if s > 0: P(T(A(0.07, 0.014, 0.06, 0.006, 1), (HA[s] + GE[s]) / 2 + Vector((0.01, -0.07, 0.0)), (20, 0, 0)), "piece_toile")
    sym(culotte)

    # --- ceinture de corde et boucle de fer ---
    P(T(tore(0.162, 0.018, 20, 6), (0, -0.015, 0.45), echelle=(1, 0.86, 1)), "corde")
    P(T(A(0.055, 0.02, 0.045, 0.008, 1), (0, -0.155, 0.45)), "rouille")


    return dict(H=H, EP=EP, CO=CO, PO=PO, HA=HA, GE=GE, CH=CH)


def equiper(corps, nom, pts, k=1.0, colonne=None, pieds=None, marge=0.04, forces=None):
    """Squelette + poids (visage rigide, oreilles sur leurs os). k = échelle de la tête ; colonne, pieds : voir
    gobelin_rig.os_gobelin (par défaut ceux du petit gobelin) ; marge = fondu des poids entre os voisins (m)."""
    H = pts["H"]
    oreille = {s: H + Vector((s * 0.42, 0.09, 0.14)) * k for s in (-1, 1)}
    os_ = R.os_gobelin(H, pts["EP"], pts["CO"], pts["PO"], pts["HA"], pts["GE"], pts["CH"], oreille, k, colonne, pieds)
    arm = R.squelette(nom, os_)
    def regle(p):
        if p.z > H.z - 0.14 * k and abs(p.x - H.x) > 0.15 * k: return ["Tete", "OreilleD", "OreilleG"]   # oreilles
        if (p - H).length < 0.3 * k and p.z > H.z - 0.16 * k: return ["Tete"]                       # visage : rigide
        return None
    R.habiller(corps, arm, os_, regle, marge, forces)
    return arm


def sym_(d):
    """Pose miroir (gauche <-> droite) : y et z changent de signe."""
    out = {}
    for k, (x, y, z) in d.items():
        k2 = k[:-1] + {"G": "D", "D": "G"}[k[-1]] if k[-1] in "GD" and k not in ("Racine",) else k
        out[k2] = (x, -y, -z)
    return out

def anims_attente_marche(arm, libre="D"):
    """Attente et Marche du petit gobelin. libre = main qui se gratte la tête (celle qui ne tient rien)."""
    autre = {"D": "G", "G": "D"}[libre]
    # --- Attente (boucle 4 s) : respire, regarde à droite puis à gauche, se gratte la tête ---
    c = R.Clip(arm, "Attente", 120)
    souffle = lambda k: {"Torse": (3 + 2 * k, 0, 0), "Ventre": (1 * k, 0, 0)}
    c.pose(0, souffle(0))
    c.pose(18, R.fusion(souffle(1), {"Tete": (0, 4, 32), "Cou": (0, 0, 10), "OreilleG": (0, 0, 10)}))
    c.pose(36, R.fusion(souffle(0), {"Tete": (5, -4, -30), "Cou": (0, 0, -10), "OreilleD": (0, 0, -12)}))
    gratte = {"Bras" + libre: (-125, 0, 30 if libre == "D" else -30), "AvantBras" + libre: (-100, 0, 0), "Main" + libre: (-20, 0, 0),
                  "Tete": (0, -14 if libre == "D" else 14, -6 if libre == "D" else 6), "Torse": (4, -4 if libre == "D" else 4, 0)}
    c.pose(52, R.fusion(gratte, {"AvantBras" + libre: (10, 0, 0)}))
    for i, f in enumerate(range(56, 84, 4)):
        c.pose(f, R.fusion(gratte, {"AvantBras" + libre: (-14 if i % 2 else 8, 0, 0), "Main" + libre: (-10 if i % 2 else 10, 0, 0),
                                   "Oreille" + libre: (0, 0, 8 if i % 2 else -4)}))
    c.pose(96, R.fusion(souffle(1), {"OreilleG": (0, 0, -10), "OreilleD": (0, 0, 10)}))
    c.pose(120, souffle(0))

    # --- Marche (boucle 0,8 s) ---
    c = R.Clip(arm, "Marche", 24)
    pas = {"CuisseG": (-32, 0, 0), "JambeG": (12, 0, 0), "PiedG": (18, 0, 0),
           "CuisseD": (24, 0, 0), "JambeD": (38, 0, 0), "PiedD": (-12, 0, 0),
           "BrasG": (14, 0, 0), "BrasD": (-26, 0, 0), "AvantBrasD": (-14, 0, 0),
           "Torse": (8, 0, -8), "Ventre": (2, 0, -4), "Tete": (-4, 0, 6), "OreilleG": (0, 0, 8), "OreilleD": (0, 0, 8)}
    passe = {"CuisseG": (-4, 0, 0), "JambeG": (6, 0, 0), "CuisseD": (-26, 0, 0), "JambeD": (62, 0, 0), "PiedD": (-10, 0, 0),
             "BrasG": (0, 0, 0), "BrasD": (-6, 0, 0), "Torse": (10, 0, 0), "Tete": (-6, 0, 0)}
    c.pose(0, pas, {"Bassin": (0, 0, -0.012)})
    c.pose(6, passe, {"Bassin": (0, 0, 0.022)})
    c.pose(12, sym_(pas), {"Bassin": (0, 0, -0.012)})
    c.pose(18, sym_(passe), {"Bassin": (0, 0, 0.022)})
    c.pose(24, pas, {"Bassin": (0, 0, -0.012)})

def anims_communes(arm, libre="D"):
    """Attente, Marche, Touche, Mort."""
    anims_attente_marche(arm, libre)
    anims_touche_mort(arm)


def anims_touche_mort(arm, mort=True):
    """Coup reçu et mort (le clip Mort est ensuite reposé au sol par au_sol). mort=False : le gobelin a sa propre mort."""
    # --- Coup reçu (0,45 s) ---
    c = R.Clip(arm, "Touche", 14)
    c.pose(0, {})
    c.pose(3, {"Torse": (-24, 0, 10), "Ventre": (-8, 0, 0), "Tete": (-26, 0, 8), "BrasG": (25, 0, -30), "BrasD": (25, 0, 35),
               "OreilleG": (-20, 0, 0), "OreilleD": (-20, 0, 0), "CuisseG": (-10, 0, 0), "JambeG": (20, 0, 0)}, {"Bassin": (0, 0.05, -0.01)})
    c.pose(14, {})

    if not mort: return
    # --- Mort (1,8 s) : recul violent, genoux à terre, chute face au sol (la fumée est faite dans Unity) ---
    c = R.Clip(arm, "Mort", 54)
    c.pose(0, {})
    c.pose(5, {"Torse": (-35, 0, 12), "Ventre": (-10, 0, 0), "Tete": (-38, 0, 0), "BrasG": (-20, 0, -70), "BrasD": (-20, 0, 70),
               "AvantBrasG": (-30, 0, 0), "AvantBrasD": (-30, 0, 0), "OreilleG": (-25, 0, 0), "OreilleD": (-25, 0, 0)}, {"Bassin": (0, 0.07, 0.03)})
    c.pose(14, {"Torse": (-28, 0, 10), "Tete": (-30, 0, 10), "BrasG": (-10, 0, -60), "BrasD": (-10, 0, 60), "CuisseG": (-20, 0, 0), "JambeG": (30, 0, 0)}, {"Bassin": (0, 0.09, 0.0)})
    c.pose(24, {"Torse": (30, 0, -6), "Ventre": (10, 0, 0), "Tete": (25, 0, -15), "BrasG": (-15, 0, -10), "BrasD": (-15, 0, 10), "AvantBrasG": (-20, 0, 0),
                "CuisseG": (-85, 0, 0), "JambeG": (110, 0, 0), "PiedG": (-25, 0, 0), "CuisseD": (-80, 0, 0), "JambeD": (110, 0, 0), "PiedD": (-25, 0, 0)}, {"Bassin": (0, 0.0, -0.2)})
    couche = lambda r, t, b: {"Racine": (r, 0, 0), "Torse": (4, 0, 0), "Tete": (-30 + t, 0, -28), "BrasD": (-150 - b, 0, 30), "BrasG": (-150 - b, 0, -30),
                             "CuisseD": (-8, 0, 0), "JambeD": (14, 0, 0), "CuisseG": (-4, 0, 0), "JambeG": (20, 0, 0), "PiedD": (30, 0, 0), "PiedG": (30, 0, 0),
                             "OreilleD": (25, 0, 0), "OreilleG": (25, 0, 0)}
    c.pose(34, couche(88, 0, 0), {"Racine": (0, 0.06, 0.11)})
    c.pose(39, couche(80, 5, -8), {"Racine": (0, 0.06, 0.13)})
    c.pose(46, couche(90, -2, 4), {"Racine": (0, 0.06, 0.1)})
    c.pose(54, couche(90, -2, 4), {"Racine": (0, 0.06, 0.1)})



def plus_bas(arm, corps, act, f, ou=False):
    arm.animation_data.action = act
    bpy.context.scene.frame_set(f)
    ev = corps.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    mz, i = min(((corps.matrix_world @ v.co).z, v.index) for v in me.vertices)
    ev.to_mesh_clear()
    if not ou: return mz
    gr = max(corps.data.vertices[i].groups, key=lambda g: g.weight, default=None)
    return mz, corps.vertex_groups[gr.group].name if gr else "?"


def pieds_au_sol(arm, corps, clips):
    """Cale la racine, image par image, pour que le pied le plus bas touche le sol (genoux pliés sans s'enfoncer,
    sans flotter). Les poings ou le reste du corps ne comptent pas (voir verifier)."""
    idx = [v.index for v in corps.data.vertices
           if any(corps.vertex_groups[gr.group].name.startswith("Pied") and gr.weight > 0.5 for gr in v.groups)]
    pb = arm.pose.bones["Racine"]
    Rq = pb.bone.matrix_local.to_quaternion()
    for nom in clips:
        act = bpy.data.actions.get(nom)
        if act is None: continue
        arm.animation_data.action = act
        fcs = [act.fcurves.find('pose.bones["Racine"].location', index=i) for i in range(3)]
        for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1):
            bpy.context.scene.frame_set(f)
            ev = corps.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            mz = min((corps.matrix_world @ me.vertices[i].co).z for i in idx)
            ev.to_mesh_clear()
            d = Rq.inverted() @ (R.GQ @ Vector((0, 0, -mz)))
            for i, fc in enumerate(fcs):
                for k in fc.keyframe_points:
                    if abs(k.co.x - f) < 0.01: k.co.y += d[i]
                fc.update()


def au_sol(arm, corps, clips=("Mort",)):
    """Remonte la racine, image par image, quand le corps passerait sous le sol (gobelin couché)."""
    pb = arm.pose.bones["Racine"]
    Rq = pb.bone.matrix_local.to_quaternion()
    for nom in clips:
        act = bpy.data.actions.get(nom)
        if act is None: continue
        fcs = [act.fcurves.find('pose.bones["Racine"].location', index=i) for i in range(3)]
        for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1):
            dz = -plus_bas(arm, corps, act, f)
            if dz <= 0: continue
            d = Rq.inverted() @ (R.GQ @ Vector((0, 0, dz + 0.005)))
            for i, fc in enumerate(fcs):
                for k in fc.keyframe_points:
                    if abs(k.co.x - f) < 0.01: k.co.y += d[i]
                fc.update()


def verifier(arm, corps, seuil=-0.015):
    """Pour chaque clip : point le plus bas du maillage déformé (rien ne doit passer sous le sol, z = 0)."""
    sc = bpy.context.scene
    for act in [a for a in bpy.data.actions if a.use_fake_user]:
        arm.animation_data.action = act
        pires = [(plus_bas(arm, corps, act, f), f) for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1)]
        mz, f = min(pires)
        sous = [f for z, f in pires if z < seuil]
        print("VERIF %-16s plus bas %.3f (image %d, %s)%s" % (act.name, mz, f, plus_bas(arm, corps, act, f, True)[1],
                                                           "  SOUS LE SOL : %s" % sous if sous else ""))


def sortie(args, arm, objets, sortie_png, poses, e=1.0, pieds_poses=()):
    """Selon les arguments : export FBX, planche de poses, ou aperçus au repos (tete / bras / vue du jeu).
    e = taille du gobelin (cadrage des aperçus)."""
    fbx = next((a for a in args if a.endswith(".fbx")), None)
    print("triangles :", L.triangles())
    R.assouplir(arm)
    pieds_au_sol(arm, objets[0], pieds_poses)
    au_sol(arm, objets[0])
    if fbx:
        R.exporter(fbx, [arm] + objets)
        return
    if "verifier" in args:
        verifier(arm, objets[0])
        return
    if "poses" in args:
        R.planche(sortie_png, arm, poses, cadre=((0, 0, 0.5 * e), 0.72 * e))
        return
    clip = next((a[5:] for a in args if a.startswith("clip=")), None)
    if clip:                                  # un clip image par image (de profil), ex. clip=Mort
        act = bpy.data.actions[clip]
        images = [(clip, f) for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1, 3)]
        R.planche(sortie_png, arm, images, cadre=((0, 0.3 * e, 0.4 * e), 0.8 * e), yaw=270, pitch=15)
        return
    arm.animation_data.action = None
    for pb in arm.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
    if "bras" in args:
        L.apercu(sortie_png, taille=420, yaw=180, pitch=15, vues=2, cadre=((0, 0.08 * e, 0.5 * e), 0.42 * e))
    elif "tete" in args:
        L.apercu(sortie_png, taille=420, yaw=200, pitch=10, cadre=((0, 0.15 * e, 0.85 * e), 0.32 * e))
    else:
        L.apercu(sortie_png, taille=420, yaw=225, pitch=40, vues=2, cadre=None if e == 1.0 else ((0, 0, 0.5 * e), 0.6 * e))
