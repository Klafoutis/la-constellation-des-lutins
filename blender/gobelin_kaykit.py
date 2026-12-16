# Gobelins de l'étage 2, refaits dans le style du magicien (personnages KayKit Adventurers, CC0) : on part des
# maillages, du squelette et des animations du pack, comme pour le magicien (magicien.py).
#  - tête commune : celle du barbare (crâne chauve, sourcils), sans barbe, peau verte, yeux noirs, grandes oreilles
#    pointues, long nez, bouche à crocs ; une peinture de guerre différente pour chaque gobelin ;
#  - corps : un personnage du pack par gobelin, recoloré (atlas commun : les 4 palettes KayKit côte à côte) ;
#  - clips KayKit choisis et renommés pour les scripts Unity (Attente, Marche, Annonce, Attaque…, Touche, Mort).
# Le pack est attendu dans KAYKIT ou dans ../../kaykit/adv (voir magicien.py).
# Usage : blender -b --factory-startup -P gobelin_kaykit.py -- <epee|fioles|paves|epines> [apercu.png] [tete] [sortie.fbx|sortie.mp4]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
import lib_lutins as L
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TYPE = next((a for a in args if a in ("epee", "fioles", "paves", "epines", "chef1", "chef2", "chef3", "chef4")), "epee")
ICI = os.path.dirname(os.path.abspath(__file__))
KAYKIT = os.environ.get("KAYKIT") or os.path.join(os.path.dirname(os.path.dirname(ICI)), "kaykit", "adv")
PACK = KAYKIT + "/addons/kaykit_character_pack_adventures"
ATLAS = os.path.dirname(ICI) + "/unity-project/Assets/Modeles/Etage2/Gobelin_KayKit_Atlas.png"
PERSOS = ["Barbarian", "Rogue", "Knight", "Mage"]          # ordre des palettes dans l'atlas commun
CORPS_DE = {"epee": "Rogue", "fioles": "Mage", "paves": "Barbarian", "epines": "Knight"}


def iles(bm):
    vu, out = set(), []
    for v in bm.verts:
        if v in vu: continue
        pile, ile = [v], []
        vu.add(v)
        while pile:
            x = pile.pop(); ile.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in vu: vu.add(y); pile.append(y)
        out.append(ile)
    return out


def cases(ile, lay):
    return {(int(l[lay].uv.x * 8), int((1 - l[lay].uv.y) * 4)) for v in ile for l in v.link_loops}


def garder_iles(ob, garder):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    lay = bm.loops.layers.uv.active
    mw = ob.matrix_world
    for ile in iles(bm):
        if not garder(ile, cases(ile, lay), [mw @ v.co for v in ile]):
            bmesh.ops.delete(bm, geom=ile, context='VERTS')
    bm.to_mesh(ob.data); bm.free()


def importer(perso):
    avant = set(bpy.data.objects); actions = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=PACK + "/Characters/gltf/" + perso + ".glb")
    return [o for o in bpy.data.objects if o not in avant], [a for a in bpy.data.actions if a not in actions]


# ================= Atlas commun : les 4 palettes KayKit côte à côte, recolorées =================
def charger_palettes():
    imgs = []
    for p in PERSOS:
        im = bpy.data.images.load(PACK + "/Assets/gltf/" + ("mage" if p == "Accessoires" else p.lower()) + "_texture.png")
        imgs.append(np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], 4))
    return imgs


PAL = None


def recolorer(perso, col, lig, clair, sombre):
    """Teinte d'une case remplacée, nuances (dégradé, bande claire) gardées : luminance -> clair..sombre."""
    px = PAL[PERSOS.index(perso)]
    Hh, W = px.shape[0] // 4, px.shape[1] // 8
    y0 = px.shape[0] - (lig + 1) * Hh
    bloc = px[y0:y0 + Hh, col * W:(col + 1) * W, :3]
    lum = bloc @ np.array([0.3, 0.59, 0.11], np.float32)
    t = (lum - lum.min()) / max(lum.max() - lum.min(), 1e-4)
    if lum.max() - lum.min() < 0.02: t = np.full_like(lum, 0.6)
    px[y0:y0 + Hh, col * W:(col + 1) * W, :3] = np.array(sombre) + t[..., None] * (np.array(clair) - np.array(sombre))


def uv_atlas(ob, perso):
    """UV d'une pièce KayKit (palette `perso`) -> sa colonne dans l'atlas commun."""
    i = PERSOS.index(perso)
    for l in ob.data.uv_layers.active.data:
        l.uv.x = (i + l.uv.x) / len(PERSOS)


def case_uv(perso, col, lig, k=0.3):
    """UV au milieu d'une case (k = 0 haut clair -> 1 bas sombre), directement dans l'atlas commun."""
    return ((PERSOS.index(perso) + (col + 0.35) / 8) / len(PERSOS), 1 - (lig + 0.04 + k * 0.92) / 4)


VERT, VERT_OMBRE = (0.42, 0.6, 0.24), (0.2, 0.34, 0.1)


def palettes():
    for p in PERSOS:                                         # peau verte partout (visage, bras nus)
        recolorer(p, 0, 0, VERT, VERT_OMBRE)
        recolorer(p, 2, 0, (0.04, 0.04, 0.04), (0.0, 0.0, 0.0))     # yeux noirs
    recolorer("Barbarian", 6, 0, VERT, VERT_OMBRE)           # bras nus du barbare
    recolorer("Barbarian", 1, 0, (0.26, 0.26, 0.14), (0.1, 0.1, 0.05))   # sourcils sombres
    # cases libres de la ligne 3 du barbare : peintures de guerre, crocs, intérieur des oreilles
    recolorer("Barbarian", 0, 3, (0.72, 0.1, 0.08), (0.5, 0.05, 0.04))    # rouge
    recolorer("Barbarian", 1, 3, (0.95, 0.93, 0.85), (0.75, 0.72, 0.62))  # blanc d'os / crocs
    recolorer("Barbarian", 2, 3, (0.08, 0.07, 0.07), (0.02, 0.02, 0.02))  # noir de suie
    recolorer("Barbarian", 3, 3, (0.85, 0.62, 0.12), (0.6, 0.4, 0.06))    # ocre jaune
    recolorer("Barbarian", 4, 3, (0.28, 0.2, 0.55), (0.15, 0.1, 0.32))    # violet de fiole
    recolorer("Barbarian", 5, 3, (0.3, 0.45, 0.17), (0.14, 0.24, 0.07))   # peau sombre (creux d'oreille)
    recolorer("Barbarian", 6, 3, (0.2, 0.08, 0.08), (0.08, 0.02, 0.02))   # bouche


def sauver_atlas():
    h = PAL[0].shape[0]
    tout = np.concatenate([p[:h] for p in PAL], axis=1)
    im = bpy.data.images.new("Gobelin_KayKit_Atlas", tout.shape[1], tout.shape[0], alpha=True)
    im.pixels = tout.ravel()
    im.filepath_raw = ATLAS if any(a.endswith(".fbx") for a in args) else os.path.join(os.environ.get("TEMP", ICI), "gobelin_atlas_apercu.png")
    im.file_format = 'PNG'; im.save()
    return im


# ================= Pièces maison (oreilles, nez, crocs) : tubes à section elliptique =================
def tube_plat(points, demi_l, demi_e, axe_l, n=8, bout=True):
    """Tube le long de `points` : section ellipse (demi-largeur selon axe_l, demi-épaisseur perpendiculaire)."""
    bm = bmesh.new()
    anneaux = []
    for i, p in enumerate(points):
        p = Vector(p)
        t = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
        a = (Vector(axe_l) - t * Vector(axe_l).dot(t)).normalized()
        b = t.cross(a)
        if demi_l[i] < 1e-4:
            anneaux.append([bm.verts.new(p)]); continue
        anneaux.append([bm.verts.new(p + a * math.cos(2 * math.pi * k / n) * demi_l[i] + b * math.sin(2 * math.pi * k / n) * demi_e[i])
                        for k in range(n)])
    for r0, r1 in zip(anneaux, anneaux[1:]):
        if len(r1) == 1:
            for k in range(n): bm.faces.new((r0[k], r0[(k + 1) % n], r1[0]))
        else:
            for k in range(n): bm.faces.new((r0[k], r0[(k + 1) % n], r1[(k + 1) % n], r1[k]))
    if len(anneaux[0]) > 1: bm.faces.new(list(reversed(anneaux[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def objet_uv(nom, bm, perso, col, lig, k=0.3):
    ob = L.objet(nom, bm)
    ob.data.uv_layers.new(name="UVMap")
    for l in ob.data.uv_layers.active.data: l.uv = case_uv(perso, col, lig, k)
    return ob


def lisse(ob):
    for p in ob.data.polygons: p.use_smooth = True


# ================= Tête de gobelin (tête du barbare) =================
def tete_gobelin(peinture):
    obs, acts = importer("Barbarian")
    for a in acts: bpy.data.actions.remove(a)
    tete = next(o for o in obs if o.name.startswith("Barbarian_Head"))
    tete.parent = None
    tete.data = tete.data.copy()
    me = tete.data
    me.transform(tete.matrix_world); tete.matrix_world = Matrix()
    tete.vertex_groups.clear()
    for o in obs:
        if o is not tete: bpy.data.objects.remove(o)
    # barbe, oreilles et nez du barbare retirés (remplacés par les nôtres) ; crâne, yeux et sourcils gardés
    def garder(ile, c, ps):
        zmax = max(p.z for p in ps); xmin = min(abs(p.x) for p in ps); ymin = min(p.y for p in ps)
        if c == {(1, 0)} and zmax < 1.56: return False                       # barbe
        if c == {(0, 0)} and xmin > 0.3: return False                         # oreilles
        if c == {(0, 0)} and len(ile) < 40 and ymin < -0.5: return False      # nez
        return True
    garder_iles(tete, garder)
    uv_atlas(tete, "Barbarian")
    # sourcils froncés : bout intérieur plus bas
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.loops.layers.uv.active
    # sous la barbe, le crâne est ouvert : on bouche le bas du visage (mâchoire)
    crane = set(max(iles(bm), key=len))
    bord = [e for e in bm.edges if e.is_boundary and e.verts[0] in crane]
    avant_ = set(bm.faces)
    bmesh.ops.holes_fill(bm, edges=bord, sides=0)
    neuves = [f for f in bm.faces if f not in avant_]
    bmesh.ops.triangulate(bm, faces=neuves)
    uv_bord = {}                                          # la mâchoire reprend la teinte exacte du visage à son bord
    for f in avant_:
        for l in f.loops: uv_bord.setdefault(l.vert, l[lay].uv.copy())
    for f in bm.faces:
        if f in avant_: continue
        for l in f.loops: l[lay].uv = uv_bord.get(l.vert, case_uv("Barbarian", 0, 0, 0.3))
    for ile in iles(bm):
        ps = [v.co for v in ile]
        if not (min(p.z for p in ps) > 1.66 and max(abs(p.x) for p in ps) < 0.4 and min(p.y for p in ps) < -0.3): continue
        cx = 0.21
        for v in ile:
            v.co.z -= (cx - abs(v.co.x)) * 0.35 + 0.02
    bm.to_mesh(me); bm.free()

    pieces = [tete]
    for s in (1, -1):                                         # grandes oreilles pointues, un peu relevées
        pts = [(s * 0.4, 0.02, 1.56), (s * 0.58, 0.07, 1.62), (s * 0.8, 0.13, 1.72), (s * 0.98, 0.17, 1.83), (s * 1.08, 0.19, 1.9)]
        if PLIEES:                                            # chef porté : oreilles rabattues le long de la tête (sous le manteau)
            pts = [(s * 0.4, 0.04, 1.56), (s * 0.52, 0.12, 1.46), (s * 0.58, 0.2, 1.32), (s * 0.58, 0.26, 1.18), (s * 0.55, 0.3, 1.08)]
        o = objet_uv("Oreille", tube_plat(pts, [0.15, 0.15, 0.11, 0.05, 0], [0.05, 0.05, 0.04, 0.025, 0], (0, 0, 1), n=10),
                     "Barbarian", 0, 0, 0.25)
        creux = [(x, y - 0.035, z) for x, y, z in pts[:4]] + [(s * 0.98, 0.15, 1.84)]
        c = objet_uv("Creux", tube_plat(creux, [0.1, 0.1, 0.075, 0.03, 0], [0.02, 0.02, 0.016, 0.01, 0], (0, 0, 1), n=10),
                     "Barbarian", 5, 3, 0.4)
        pieces += [o, c]
        if CHEF:                                              # anneau d'or à l'oreille
            cb_ = Vector(pts[2]) + (Vector((s * 0.06, 0, -0.05)) if PLIEES else Vector((0, 0, -0.11)))
            pieces.append(objet_uv("Anneau", anneau(0.07, 0.016, cb_, axe=(1, 0, 0), n=12, m=5), "Accessoires", 3, 0, 0.3))
    nez = objet_uv("Nez", tube_plat([(0, -0.38, 1.64), (0, -0.52, 1.58), (0, -0.63, 1.51), (0, -0.69, 1.46), (0, -0.71, 1.43)],
                                    [0.075, 0.075, 0.055, 0.03, 0], [0.09, 0.08, 0.055, 0.03, 0], (1, 0, 0), n=10),
                   "Barbarian", 0, 0, 0.3)
    pieces.append(nez)
    for p in pieces[1:]: lisse(p)
    return tete, pieces


def surface(cible, x, z):
    """y de la peau (devant) au point (x, z) vu de face."""
    peau = bmesh.new(); peau.from_mesh(cible.data)
    gros = set(max(iles(peau), key=len))
    bmesh.ops.delete(peau, geom=[v for v in peau.verts if v not in gros], context="VERTS")
    p, _, _, _ = BVHTree.FromBMesh(peau).ray_cast(Vector((x, -2, z)), Vector((0, 1, 0)))
    return p.y


def decalque(cible, formes, nom, couleur, depuis=-1):
    """Peinture posée sur la peau : polygones 2D (x, z) vus de face, projetés sur `cible` (rayons selon y)."""
    peau = bmesh.new(); peau.from_mesh(cible.data)            # rayons sur le crâne seul (pas les yeux ni les sourcils)
    gros = max(iles(peau), key=len)
    bmesh.ops.delete(peau, geom=[v for v in peau.verts if v not in set(gros)], context="VERTS")
    arbre = BVHTree.FromBMesh(peau)
    bm = bmesh.new()
    for poly in formes:
        vs = [bm.verts.new((x, 0, z)) for x, z in poly]
        bm.faces.new(vs)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    for _ in range(8):                                        # triangles fins : la peinture épouse le crâne
        longues = [e for e in bm.edges if e.calc_length() > 0.025]
        if not longues: break
        bmesh.ops.subdivide_edges(bm, edges=longues, cuts=1)
        bmesh.ops.triangulate(bm, faces=bm.faces)
    for v in list(bm.verts):
        p, n, _, _ = arbre.ray_cast(Vector((v.co.x, depuis * 2.0, v.co.z)), Vector((0, -depuis, 0)))
        if p is None: bm.verts.remove(v); continue
        v.co = p + n.normalized() * 0.006
    print("DECAL", nom, len(bm.verts), [round(sum(v.co[i] for v in bm.verts) / max(1, len(bm.verts)), 2) for i in range(3)])
    ob = L.objet(nom, bm)
    ob.data.uv_layers.new(name="UVMap")
    for l in ob.data.uv_layers.active.data: l.uv = case_uv("Barbarian", *couleur, 0.3)
    lisse(ob)
    return ob


def bouche(tete):
    """Bouche fendue en sourire mauvais, deux crocs qui sortent de la lèvre du bas."""
    pts = [(-0.21, 1.41), (-0.1, 1.37), (0.0, 1.36), (0.1, 1.37), (0.21, 1.41), (0.22, 1.385), (0.1, 1.32), (0, 1.305), (-0.1, 1.32), (-0.22, 1.385)]
    b = decalque(tete, [pts], "Bouche", (6, 3))
    crocs = []
    for x in (-0.11, 0.11):
        y = surface(tete, x, 1.33) - 0.01
        cr = tube_plat([(x, y, 1.31), (x, y - 0.01, 1.36), (x * 1.05, y - 0.01, 1.4)], [0.028, 0.02, 0], [0.018, 0.014, 0], (1, 0, 0), n=6)
        crocs.append(objet_uv("Croc", cr, "Barbarian", 1, 3, 0.2))
    return [b] + crocs


# Peintures de guerre (vue de face, x vers la gauche du gobelin, z en haut) : une par gobelin.
def peinture(tete, sorte):
    if sorte == "epee":       # trois griffures rouges en travers de l'œil gauche
        f = [[(0.05 + d, 1.82), (0.1 + d, 1.82), (0.31 + d, 1.5), (0.26 + d, 1.5)] for d in (-0.02, 0.08, 0.18)]
        return [decalque(tete, f, "Peinture", (0, 3))]
    if sorte == "paves":      # masque blanc d'os en bandeau sur les yeux
        f = [[(-0.4, 1.7), (0.4, 1.7), (0.41, 1.56), (0.3, 1.5), (0.08, 1.52), (-0.08, 1.52), (-0.3, 1.5), (-0.41, 1.56)]]
        return [decalque(tete, f, "Peinture", (1, 3))]
    if sorte == "epines":     # coulures noires sous les yeux et trait vertical au front
        f = [[(s * 0.17, 1.54), (s * 0.23, 1.54), (s * 0.22, 1.38), (s * 0.2, 1.35), (s * 0.18, 1.38)] for s in (1, -1)]
        f.append([(-0.035, 2.05), (0.035, 2.05), (0.03, 1.78), (-0.03, 1.78)])
        return [decalque(tete, f, "Peinture", (2, 3))]
    if sorte == "fioles":     # points violets en arc sur les joues et menton marqué
        f = []
        for s in (1, -1):
            for i, (x, z) in enumerate(((0.3, 1.52), (0.36, 1.46), (0.4, 1.39))):
                r = 0.04
                f.append([(s * x + r * math.cos(a), z + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 9)[:-1]])
        f.append([(-0.06, 1.26), (0.06, 1.26), (0.05, 1.18), (-0.05, 1.18)])
        return [decalque(tete, f, "Peinture", (4, 3))]
    return []


# ================= Corps : un personnage KayKit par gobelin, recoloré =================
CUIR, CUIR_SOMBRE = ((0.5, 0.31, 0.16), (0.24, 0.13, 0.06)), ((0.33, 0.2, 0.11), (0.13, 0.07, 0.03))
TOILE, TOILE_SALE = ((0.62, 0.55, 0.4), (0.32, 0.27, 0.17)), ((0.45, 0.4, 0.3), (0.2, 0.17, 0.11))
ROUILLE, FER = ((0.52, 0.43, 0.36), (0.16, 0.13, 0.12)), ((0.5, 0.49, 0.47), (0.2, 0.19, 0.19))
VIOLET, FOURRURE = ((0.43, 0.33, 0.47), (0.17, 0.12, 0.2)), ((0.56, 0.43, 0.29), (0.24, 0.16, 0.09))
ROUGE = ((0.52, 0.2, 0.14), (0.22, 0.08, 0.05))
VERT_ = (VERT, VERT_OMBRE)
TENUES = {
    "Rogue": {(0, 1): CUIR, (1, 1): CUIR_SOMBRE, (5, 2): CUIR_SOMBRE, (5, 0): CUIR_SOMBRE, (6, 0): CUIR, (3, 0): ROUILLE,
              (3, 2): CUIR_SOMBRE, (7, 1): TOILE},
    "Mage": {(0, 1): VIOLET, (4, 0): CUIR, (5, 0): CUIR_SOMBRE, (3, 0): ROUILLE, (7, 1): TOILE_SALE, (7, 2): TOILE,
             (2, 2): CUIR, (3, 2): CUIR_SOMBRE, (0, 2): ROUILLE},
    "Barbarian": {(0, 1): CUIR, (6, 0): CUIR_SOMBRE, (1, 1): VERT_, (2, 1): FOURRURE, (7, 0): FOURRURE, (7, 1): TOILE_SALE, (7, 2): CUIR_SOMBRE, (3, 0): ROUILLE,
                  (3, 2): CUIR_SOMBRE},
    "Knight": {(3, 0): ROUILLE, (7, 0): CUIR_SOMBRE, (7, 1): TOILE_SALE, (6, 0): CUIR, (2, 1): ROUGE, (0, 1): ROUGE,
               (1, 1): CUIR, (4, 0): FER},
}
GARDER = {"epines": ("Knight_Helmet",)}
COIFFES = []          # casque : rendu souple (os de la tête) et joint au corps avec la tête


def tenues():
    for p, t in TENUES.items():
        for (c, l), (clair, sombre) in t.items(): recolorer(p, c, l, clair, sombre)


def corps(perso):
    obs, acts = importer(perso)
    arm = next(o for o in obs if o.type == 'ARMATURE')
    arm.name = "Gobelin"
    garder = [perso + s for s in ("_Body", "_ArmLeft", "_ArmRight", "_LegLeft", "_LegRight")]
    meshes = []
    global ATTACHE
    a = next((o for o in obs if o.type == 'MESH' and o.parent_type == 'BONE' and o.parent_bone == "handslot.r"), None)
    ATTACHE = (a.matrix_parent_inverse.copy(), a.location.copy(), a.rotation_mode, a.rotation_quaternion.copy(), a.rotation_euler.copy(), a.scale.copy()) if a else None
    for o in obs:
        if o.type != 'MESH': continue
        if o.name.split(".")[0] in garder: meshes.append(o); uv_atlas(o, perso)
        elif o.name.split(".")[0] in GARDER.get(TYPE, ()):
            mw = o.matrix_world.copy(); o.parent = None; o.data = o.data.copy(); o.data.transform(mw); o.matrix_world = Matrix()
            uv_atlas(o, perso); COIFFES.append(o)
        else: bpy.data.objects.remove(o)
    return arm, meshes, acts


def coller_tete(arm, cible, pieces):
    """Pièces de la tête -> une seule maille, entièrement sur l'os de la tête, jointe au corps."""
    for p in pieces:
        p.vertex_groups.clear()
        c = sum((p.matrix_world @ v.co for v in p.data.vertices), Vector()) / max(1, len(p.data.vertices))
        if p.get("os"): os_ = p["os"]
        elif p.name.startswith(("Sac", "Noeud")): os_ = "chest"
        else: os_ = "head" if c.z > 1.6 or not p.name.startswith("Epine") else ("chest" if abs(c.x) < 0.3 else ("upperarm.l" if c.x > 0 else "upperarm.r"))
        g = p.vertex_groups.new(name=os_)
        g.add(list(range(len(p.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o in pieces: o.select_set(True)
    cible.select_set(True)
    bpy.context.view_layer.objects.active = cible
    bpy.ops.object.join()


ARMES = {"epee": ("Knight", "1H_Sword", "Epee")}       # (personnage du pack qui la tient, objet, nom chez nous)


def arme(arm, sorte):
    """Arme tenue par un personnage du pack : même os, même placement, palette -> sa colonne de l'atlas."""
    if sorte not in ARMES: return []
    perso_, objet_, nom = ARMES[sorte]
    obs, acts = importer(perso_)
    for a in acts: bpy.data.actions.remove(a)
    src = next(o for o in obs if o.type == 'MESH' and o.name.split(".")[0] == objet_)
    pib, loc, rq, re_, sc_, mode, os_ = (src.matrix_parent_inverse.copy(), src.location.copy(), src.rotation_quaternion.copy(),
                                         src.rotation_euler.copy(), src.scale.copy(), src.rotation_mode, src.parent_bone)
    src.parent = arm; src.parent_type = 'BONE'; src.parent_bone = os_
    src.matrix_parent_inverse = pib; src.rotation_mode = mode
    src.location, src.rotation_quaternion, src.rotation_euler, src.scale = loc, rq, re_, sc_
    src.data = src.data.copy(); src.name = nom
    uv_atlas(src, perso_)
    ob = src
    for o in obs:
        if o is not src: bpy.data.objects.remove(o)
    return [ob]


def fiole(arm):
    """Fiole de poison dans la main droite (objet « Fiole », caché par Unity au lancer puis rendu)."""
    panse = tube_plat([(0, 0, -0.02), (0, 0, 0.06), (0, 0, 0.16), (0, 0, 0.24), (0, 0, 0.27)], [0.0001, 0.11, 0.12, 0.05, 0.045],
                      [0.0001, 0.11, 0.12, 0.05, 0.045], (1, 0, 0), n=10)
    ob = objet_uv("Fiole", panse, "Barbarian", 4, 3, 0.2)
    bouchon = objet_uv("Bouchon", tube_plat([(0, 0, 0.26), (0, 0, 0.33), (0, 0, 0.34)], [0.05, 0.055, 0.0001], [0.05, 0.055, 0.0001], (1, 0, 0), n=8),
                       "Mage", 2, 2, 0.4)
    bpy.ops.object.select_all(action='DESELECT')
    bouchon.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.join()
    lisse(ob)
    ob.parent = arm; ob.parent_type = 'BONE'; ob.parent_bone = "handslot.r"
    ob.matrix_parent_inverse = Matrix(); ob.location = (0, 0, 0)
    return [ob]


def epines():
    """Épines de fer rouillé sur les épaulières, le dos et le casque du gros gobelin."""
    out = []
    def pic(base, dirn, long, r):
        b = Vector(base); d = Vector(dirn).normalized()
        bm = tube_plat([b - d * 0.03, b + d * long * 0.5, b + d * long], [r, r * 0.45, 0], [r, r * 0.45, 0], d.orthogonal(), n=6)
        o = objet_uv("Epine", bm, "Knight", 3, 0, 0.55)
        out.append(o)
    for s in (1, -1):
        for k, (dx, dz) in enumerate(((0.0, 0.05), (0.08, -0.03), (-0.07, -0.02))):
            pic((s * (0.42 + dx), 0.0, 1.13 + dz), (s * 0.8, 0.1 * k, 0.7), 0.32, 0.06)
    for z in (0.75, 0.92, 1.08):
        pic((0, 0.3, z), (0, 1, 0.25), 0.28, 0.06)
    for y in (-0.1, 0.12, 0.33):
        pic((0, y, 2.25 - abs(y) * 0.3), (0, y * 0.6, 1), 0.28, 0.06)
    return out


# ================= Silhouettes : proportions non humaines (maillage ET squelette au repos, en T) =================
# Les clips KayKit sont des rotations relatives au repos : un squelette déformé au repos (bras allongés, dos voûté,
# torse élargi) garde sa silhouette dans toutes les animations.
FORMES = {
    "epee": dict(jambes=0.8),
    "fioles": dict(jambes=0.8),
    # très grand, voûté, torse énorme, bras démesurés dont les poings frôlent le sol, petite tête
    "paves": dict(jambes=0.95, jambes_l=1.1, buste=2.0, largeur=1.3, profondeur=1.35, bras=2.7, bras_ep=1.35, tete=0.55, cou=0.0, voute=40),
    # brute trapue très large, tête enfoncée entre les épaules
    "epines": dict(jambes=0.75, jambes_l=1.55, buste=1.35, largeur=2.1, profondeur=1.9, bras=1.15, bras_ep=1.75, tete=0.62, cou=-0.14, voute=14),
}
HAUTEUR = {"epee": 1.1, "fioles": 1.1, "paves": 2.5, "epines": 1.8}     # taille dans le jeu (m)
CHEF = TYPE.startswith("chef")                                # boss : chefN = phase N, pile de 5 - N gobelins
PHASE = int(TYPE[4]) if CHEF else 0
PILE = 5 - PHASE
if CHEF: FORMES[TYPE] = dict(jambes=0.8, largeur=1.45, profondeur=1.25, bras=1.05)
F = FORMES[TYPE]
JAMBES = F.get("jambes", 0.8)
Z_HANCHE, Z_COU, X_EPAULE, Z_BRAS = 0.55, 1.22, 0.28, 1.1


def proportions(arm, meshes, actions):
    """Pose du squelette (os allongés, élargis, dos voûté) puis « appliquer la pose comme repos » : le maillage suit
    ses os (pas de déchirure) et les repères des os restent propres pour les clips KayKit."""
    J, JL = JAMBES, F.get("jambes_l", 1.0)
    W, D, A, T = F.get("largeur", 1.0), F.get("profondeur", 1.0), F.get("bras", 1.0), F.get("bras_ep", 1.0)
    BU, S, cou, voute = F.get("buste", 1.0), F.get("tete", 1.0), F.get("cou", 0.0), math.radians(F.get("voute", 0))
    arm.animation_data.action = None
    bpy.context.view_layer.objects.active = arm
    for b in arm.data.bones: b.inherit_scale = 'NONE'          # chaque os garde sa propre échelle
    bpy.ops.object.mode_set(mode='POSE')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'XYZ'; pb.location = (0, 0, 0); pb.rotation_euler = (0, 0, 0); pb.scale = (1, 1, 1)
    P = arm.pose.bones
    bpy.context.view_layer.update()
    pied0 = (arm.matrix_world @ P["foot.l"].head).z
    for c in ("l", "r"):
        for n in ("upperleg.", "lowerleg."): P[n + c].scale = (JL, J, JL)
        for n in ("upperarm.", "lowerarm."): P[n + c].scale = (T, A, T)
        for n in ("wrist.", "hand."): P[n + c].scale = (T, T, T)
    P["hips"].scale = (1 + (W - 1) * 0.6, 1, 1 + (D - 1) * 0.6)
    P["spine"].scale = (W * 0.92, 1 + (BU - 1) * 1.3, D)       # le ventre prend l'essentiel de l'allongement
    P["chest"].scale = (W, 1 + (BU - 1) * 0.35, D)             # épaules et fourrures peu étirées
    P["head"].scale = (S, S, S)
    # dos voûté : spine + chest basculent vers l'avant (-y) ; la tête bascule en sens inverse (regard droit)
    if voute:
        bpy.context.view_layer.update()
        y0 = (arm.matrix_world @ P["head"].head).y
        P["spine"].rotation_euler.x = voute * 0.4; P["chest"].rotation_euler.x = voute * 0.6
        bpy.context.view_layer.update()
        if (arm.matrix_world @ P["head"].head).y > y0:          # mauvais sens : on inverse
            P["spine"].rotation_euler.x *= -1; P["chest"].rotation_euler.x *= -1
        P["head"].rotation_euler.x = -(P["spine"].rotation_euler.x + P["chest"].rotation_euler.x)
    if cou:                                                         # tête enfoncée (en z monde)
        P["head"].location = arm.data.bones["head"].matrix_local.to_3x3().inverted() @ Vector((0, 0, cou))
    # bassin descendu d'autant que les jambes ont raccourci (pieds au sol)
    bpy.context.view_layer.update()
    dz = (arm.matrix_world @ P["foot.l"].head).z - pied0
    P["hips"].location = arm.data.bones["hips"].matrix_local.to_3x3().inverted() @ Vector((0, 0, -dz))
    bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob in meshes:                                               # maillages figés dans la pose, puis re-liés
        mods = [m for m in ob.modifiers if m.type == 'ARMATURE']
        if not mods: continue
        bpy.context.view_layer.objects.active = ob
        nom = mods[0].name
        bpy.ops.object.modifier_apply(modifier=nom)
        m = ob.modifiers.new("Armature", 'ARMATURE'); m.object = arm
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    for b in arm.data.bones: b.inherit_scale = "FULL"
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"; pb.rotation_euler = (0, 0, 0)     # les clips sont en quaternions
    bas = min((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
    print("PIEDS", round(bas, 3))
    for act in actions:
        for fc in act.fcurves:
            if fc.data_path in ('pose.bones["hips"].location', 'pose.bones["root"].location') and fc.array_index == 1:
                for k in fc.keyframe_points:
                    k.co.y *= J; k.handle_left.y *= J; k.handle_right.y *= J


# ================= Clips : ceux du pack, renommés (et découpés pour annonce / attaque) =================
CLIPS_COMMUNS = {"Attente": ("Idle",), "Marche": ("Walking_A",), "Touche": ("Hit_A",), "Mort": ("Death_A",)}
CLIPS = {
    "epee": {"Annonce": ("1H_Melee_Attack_Slice_Diagonal", 0, 0.3), "Attaque1": ("1H_Melee_Attack_Slice_Diagonal",),
             "Attaque2": ("1H_Melee_Attack_Slice_Horizontal",), "Attaque3": ("1H_Melee_Attack_Chop",)},
    "fioles": {"Annonce": ("Throw", 0, 0.4), "Attaque": ("Throw", 0.4, 1)},
    "paves": {"AnnonceLancer": ("Throw", 0, 0.4), "Attaque": ("Throw", 0.4, 1),
              "AnnonceBalayage": ("2H_Melee_Attack_Spin", 0, 0.25), "AttaqueBalayage": ("2H_Melee_Attack_Spin", 0.25, 1)},
    "epines": {"Annonce": ("2H_Melee_Idle",), "Attaque": ("Running_B",)},
}


def action(src):
    return bpy.data.actions.get(src) or bpy.data.actions.get(src + "_Rig")


def extrait(src, nom, a=0.0, b=1.0):
    """Copie d'un clip du pack, éventuellement réduite à la part [a, b] de sa durée (recalée à l'image 0)."""
    act = action(src).copy(); act.name = nom; act.use_fake_user = True
    if (a, b) == (0.0, 1.0): return act
    f0, f1 = act.frame_range
    d0, d1 = f0 + (f1 - f0) * a, f0 + (f1 - f0) * b
    for fc in act.fcurves:
        vals = [(f - d0, fc.evaluate(f)) for f in np.arange(d0, d1 + 0.01, 1.0)]
        fc.keyframe_points.clear()
        for f, v in vals: fc.keyframe_points.insert(f, v, options={'FAST'})
    act.frame_range = (0, d1 - d0) if hasattr(act, "use_frame_range") and act.use_frame_range else act.frame_range
    return act


# ================= Gobelin aux pavés : bras ballants et gestes de brute, animés à la main =================
# Les poses s'écrivent dans le repère du monde (modèle face à -y, z en haut, sa droite = -x) : on oriente chaque os
# vers une direction (« dir ») ou on le tourne autour d'un axe monde (« rot »), en partant d'un clip KayKit
# (jambes, bassin) ; les os non cités gardent la pose du clip de base.
def _orienter(arm, pb, cible):
    bpy.context.view_layer.update()
    M = pb.matrix.copy()
    d = (arm.matrix_world.inverted().to_3x3() @ Vector(cible)).normalized()
    q = M.to_3x3().col[1].normalized().rotation_difference(d)
    t = M.translation
    pb.matrix = Matrix.Translation(t) @ q.to_matrix().to_4x4() @ Matrix.Translation(-t) @ M


def _tourner(arm, pb, axe, deg):
    bpy.context.view_layer.update()
    M = pb.matrix.copy()
    a = (arm.matrix_world.inverted().to_3x3() @ Vector(axe)).normalized()
    t = M.translation
    pb.matrix = Matrix.Translation(t) @ Matrix.Rotation(math.radians(deg), 4, a) @ Matrix.Translation(-t) @ M


def _baisser(arm, pb, dz):
    bpy.context.view_layer.update()
    pb.matrix = Matrix.Translation(arm.matrix_world.inverted().to_3x3() @ Vector((0, 0, dz))) @ pb.matrix


def clip_main(arm, nom, cles, sec=()):
    """cles : [(image, action de base, image de base, [opérations])] ; opérations : ("dir", os, v),
    ("rot", os, axe, degrés), ("bas", os, dz). sec : images d'où le mouvement part sec (départ rapide, arrivée amortie)."""
    act = bpy.data.actions.new(nom); act.use_fake_user = True
    sc = bpy.context.scene
    for f, base, fb, ops in cles:
        arm.animation_data.action = base
        sc.frame_set(int(fb))
        poses = {pb.name: pb.matrix_basis.copy() for pb in arm.pose.bones}
        arm.animation_data.action = act
        for pb in arm.pose.bones: pb.matrix_basis = poses[pb.name]
        for op in ops:
            pb = arm.pose.bones[op[1]]
            if op[0] == "dir": _orienter(arm, pb, op[2])
            elif op[0] == "rot": _tourner(arm, pb, op[2], op[3])
            else: _baisser(arm, pb, op[2])
        bpy.context.view_layer.update()
        for pb in arm.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=f)
            pb.keyframe_insert("location", frame=f)
    for fc in act.fcurves:
        for k in fc.keyframe_points:
            if int(round(k.co.x)) in sec: k.interpolation = 'EXPO'; k.easing = 'EASE_OUT'
    return act


def ballants(k=0.0, x=0.0, s=0.0):
    """Bras qui pendent, poings près du sol ; k avance les avant-bras, x les écarte, s les balance (+ : gauche devant)."""
    return [("dir", "upperarm.l", (0.3 + x, -0.35 - 0.5 * s, -1)), ("dir", "lowerarm.l", (0.12 + x, -0.5 - k - 0.8 * s, -1)),
            ("dir", "upperarm.r", (-0.3 - x, -0.35 + 0.5 * s, -1)), ("dir", "lowerarm.r", (-0.12 - x, -0.5 - k + 0.8 * s, -1))]


def anims_paves(arm, clips):
    idle, marche = clips["Attente"], clips["Marche"]
    i0, i1 = idle.frame_range
    X, Z = (1, 0, 0), (0, 0, 1)
    # attente : grosse respiration (épaules qui montent, buste qui gonfle), bras en pendule, tête qui dodeline
    L_ = 40
    clips["Attente"] = clip_main(arm, "Attente_", [
        (f, idle, i0 + (i1 - i0) * f / L_, [("bas", "hips", dz), ("rot", "chest", X, b), ("rot", "chest", Z, t)] + ballants(k, 0.02, s)
         + [("rot", "head", X, -b * 1.4)])
        for f, dz, b, t, k, s in ((0, 0, 0, 0, 0, 0.12), (10, -0.03, 5, 3, 0.08, 0), (20, -0.05, 8, 0, 0.12, -0.12),
                                  (30, -0.02, 4, -3, 0.06, 0), (40, 0, 0, 0, 0, 0.12))])
    # marche lourde : le bassin plonge à chaque pas, le buste se tord, les bras battent loin devant et derrière
    m0, m1 = marche.frame_range
    arm.animation_data.action = marche
    bpy.context.scene.frame_set(int(m0))
    sens = 1 if (arm.matrix_world @ arm.pose.bones["foot.l"].head).y < (arm.matrix_world @ arm.pose.bones["foot.r"].head).y else -1
    cles = []
    for i, (s, dz) in enumerate(((1, -0.07), (0, 0.02), (-1, -0.07), (0, 0.02), (1, -0.07))):
        s *= sens
        cles.append((round((m1 - m0) * i / 4), marche, m0 + (m1 - m0) * i / 4,
                     [("bas", "hips", dz), ("rot", "spine", Z, -6 * s), ("rot", "chest", Z, -10 * s), ("rot", "chest", X, 6)]
                     + ballants(0.05, 0.03, s * 1.3) + [("rot", "head", Z, 8 * s)]))
    clips["Marche"] = clip_main(arm, "Marche_", cles)
    # annonce du lancer (0,9 s) : plongée rapide, il arrache le pavé (le pavé apparaît à 0,45 s), se cambre et l'arme loin derrière
    pench = [("bas", "hips", -0.2), ("rot", "spine", X, 24), ("rot", "chest", X, 20)]
    arrache = [("dir", "upperarm.r", (-0.15, -0.6, -1)), ("dir", "lowerarm.r", (-0.05, -0.3, -1))]
    recul = [("bas", "hips", -0.05), ("rot", "spine", X, -12), ("rot", "chest", X, -16), ("rot", "chest", Z, -18),
             ("dir", "upperarm.r", (-0.3, 0.6, 1)), ("dir", "lowerarm.r", (-0.1, 1, 0.1)),
             ("dir", "upperarm.l", (0.6, -0.9, 0.35)), ("dir", "lowerarm.l", (0.4, -1, 0.5)), ("rot", "head", X, 10)]
    clips["AnnonceLancer"] = clip_main(arm, "AnnonceLancer_", [
        (0, idle, i0, ballants()),
        (6, idle, i0, pench + ballants(0.15) + [("dir", "upperarm.r", (-0.15, -0.75, -1)), ("dir", "lowerarm.r", (-0.05, -0.6, -1))]),
        (9, idle, i0, pench + [("bas", "hips", -0.04)] + ballants(0.15) + arrache),
        (12, idle, i0, [("bas", "hips", -0.12), ("rot", "spine", X, 10), ("rot", "chest", X, 4)] + ballants(0.1)
         + [("dir", "upperarm.r", (-0.3, -0.2, 0.2)), ("dir", "lowerarm.r", (-0.2, 0.2, 0.8))]),
        (17, idle, i0, recul + [("rot", "chest", X, -5)]),
        (22, idle, i0, recul)], sec=(0, 9))
    # lancer : fouet très rapide (3 images), tout le buste s'écrase vers l'avant, rebond, lente remise en place
    fouet = [("bas", "hips", -0.16), ("rot", "spine", X, 22), ("rot", "chest", X, 30), ("rot", "chest", Z, 14),
             ("dir", "upperarm.r", (0.05, -1, -0.45)), ("dir", "lowerarm.r", (0.1, -0.6, -0.9)),
             ("dir", "upperarm.l", (0.45, 0.7, -0.8)), ("dir", "lowerarm.l", (0.25, 0.6, -1)), ("rot", "head", X, -12)]
    clips["Attaque"] = clip_main(arm, "Attaque_", [
        (0, idle, i0, recul),
        (2, idle, i0, [("rot", "chest", X, 6), ("dir", "upperarm.r", (-0.15, -0.4, 1)), ("dir", "lowerarm.r", (-0.05, -1, 0.7)),
                       ("dir", "upperarm.l", (0.5, -0.2, -0.5)), ("dir", "lowerarm.l", (0.3, -0.2, -1))]),
        (4, idle, i0, fouet),
        (7, idle, i0, fouet + [("bas", "hips", 0.04), ("rot", "chest", X, -5)]),
        (13, idle, i0, [("bas", "hips", -0.08), ("rot", "spine", X, 12), ("rot", "chest", X, 14)] + ballants(0.25, 0.05)),
        (22, idle, i0, ballants())], sec=(2, 4))
    # annonce du balayage : torsion profonde vers sa droite, bras armés loin derrière, accroupi, la tête fixe la cible
    arme_b = [("bas", "hips", -0.14), ("rot", "spine", Z, -28), ("rot", "chest", Z, -36), ("rot", "chest", X, 10),
              ("dir", "upperarm.r", (-0.85, 0.7, 0.05)), ("dir", "lowerarm.r", (-0.6, 0.85, 0.15)),
              ("dir", "upperarm.l", (-0.45, -0.55, 0.15)), ("dir", "lowerarm.l", (-0.9, -0.1, 0.1)), ("rot", "head", Z, 40)]
    clips["AnnonceBalayage"] = clip_main(arm, "AnnonceBalayage_", [
        (0, idle, i0, ballants()), (8, idle, i0, arme_b + [("rot", "chest", Z, -6)]), (14, idle, i0, arme_b),
        (20, idle, i0, arme_b + [("rot", "chest", Z, -3)])], sec=(0,))
    # balayage : les bras traversent tout l'avant en 4 images, entraînent le buste au-delà de sa gauche, puis il récupère
    fin_b = [("bas", "hips", -0.1), ("rot", "spine", Z, 30), ("rot", "chest", Z, 40), ("rot", "chest", X, 14),
             ("dir", "upperarm.r", (0.75, -0.55, -0.35)), ("dir", "lowerarm.r", (0.95, -0.2, -0.35)),
             ("dir", "upperarm.l", (0.9, 0.45, -0.3)), ("dir", "lowerarm.l", (0.7, 0.7, -0.35)), ("rot", "head", Z, -15)]
    clips["AttaqueBalayage"] = clip_main(arm, "AttaqueBalayage_", [
        (0, idle, i0, arme_b + [("rot", "chest", Z, -3)]),
        (2, idle, i0, [("bas", "hips", -0.16), ("rot", "chest", X, 20), ("rot", "chest", Z, -8),
                       ("dir", "upperarm.r", (-0.5, -1, -0.3)), ("dir", "lowerarm.r", (-0.2, -1, -0.35)),
                       ("dir", "upperarm.l", (0.3, -1, -0.3)), ("dir", "lowerarm.l", (0.05, -1, -0.35))]),
        (4, idle, i0, fin_b),
        (7, idle, i0, fin_b + [("rot", "chest", Z, 6), ("bas", "hips", 0.03)]),
        (13, idle, i0, [("bas", "hips", -0.06), ("rot", "chest", Z, 15), ("rot", "chest", X, 10)] + ballants(0.2, 0.08)),
        (22, idle, i0, ballants())], sec=(0, 2))
    for n in ("Attente", "Marche", "AnnonceLancer", "Attaque", "AnnonceBalayage", "AttaqueBalayage"):
        clips[n].name = n                                           # les anciens clips du pack ont pris « .001 »


# ================= Boss de l'étage 2 : les 4 chefs empilés sous un long manteau ouvert =================
# chefN = phase N : la pile compte 5 - N gobelins, chacun assis sur les épaules de celui du dessous. Un seul squelette
# KayKit : ses jambes sont celles du gobelin du bas (il marche), un os « Pile » ajouté entre le bassin et le buste porte
# les gobelins du milieu, et le buste, les bras et la tête sont ceux du chef du haut (il frappe). Les autres chefs sont
# des maillages posés (générés par ce même script, mode « statique »), soudés au maillage. Le manteau (ouvert devant
# pour qu'on voie les têtes empilées), les manches et le sac à dos sont faits ici ; la couronne et l'étoile sont des
# objets à part (« Couronne », « Etoile ») : dans Unity elles tombent d'un chef à l'autre.
STATIQUE = "statique" in args
PLIEES = STATIQUE                   # les chefs portés (statues) ont les oreilles pliées sous le manteau
PEINTURE_CHEF = {1: "paves", 2: "fioles", 3: "epee", 4: "epines"}     # chaque chef porte les peintures d'une tribu
ROUGE_CHEF, LAITON = ((0.46, 0.13, 0.1), (0.14, 0.03, 0.03)), ((0.85, 0.64, 0.3), (0.42, 0.26, 0.1))
OR, FONTE = ((1.0, 0.82, 0.35), (0.6, 0.38, 0.08)), ((0.32, 0.31, 0.33), (0.07, 0.07, 0.08))
BOIS, VELOURS = ((0.45, 0.3, 0.18), (0.18, 0.11, 0.05)), ((0.55, 0.1, 0.14), (0.2, 0.02, 0.05))
CUIR_CHEF, DOUBLURE = ((0.36, 0.22, 0.13), (0.12, 0.07, 0.04)), ((0.3, 0.08, 0.07), (0.1, 0.02, 0.02))
TENUES_CHEF = {(0, 1): ROUGE_CHEF, (4, 0): LAITON, (3, 0): OR, (6, 2): FONTE, (1, 2): BOIS, (6, 1): VELOURS,
               (5, 2): CUIR_CHEF, (7, 2): TOILE, (7, 1): TOILE_SALE, (2, 2): FOURRURE, (1, 1): DOUBLURE}
BORDEAUX, VIOLET_R = ((0.42, 0.08, 0.17), (0.12, 0.02, 0.05)), ((0.42, 0.16, 0.55), (0.14, 0.04, 0.2))
BLEU_R, EMERAUDE = ((0.18, 0.28, 0.65), (0.05, 0.08, 0.22)), ((0.12, 0.5, 0.36), (0.03, 0.16, 0.1))
HERMINE, DRAP_OR = ((0.96, 0.94, 0.88), (0.62, 0.6, 0.54)), ((0.95, 0.75, 0.3), (0.5, 0.32, 0.08))
TENUES_RICHES = {                    # chaque chef : son personnage KayKit en étoffes précieuses, fourrure d'hermine, or
    "Barbarian": {(0, 1): BORDEAUX, (6, 0): CUIR_CHEF, (2, 1): HERMINE, (7, 0): HERMINE, (7, 1): DRAP_OR, (7, 2): CUIR_CHEF,
                  (3, 0): OR, (3, 2): CUIR_SOMBRE},
    "Rogue": {(0, 1): VIOLET_R, (1, 1): ((0.25, 0.08, 0.32), (0.08, 0.02, 0.1)), (5, 2): CUIR_SOMBRE, (5, 0): CUIR_SOMBRE,
              (6, 0): VIOLET_R, (3, 0): OR, (3, 2): CUIR_SOMBRE, (7, 1): DRAP_OR},
    "Knight": {(3, 0): OR, (4, 0): OR, (7, 0): CUIR_SOMBRE, (7, 1): HERMINE, (6, 0): CUIR, (2, 1): BLEU_R, (0, 1): BLEU_R, (1, 1): CUIR},
    "Mage": {(0, 1): EMERAUDE, (4, 0): OR, (5, 0): CUIR_SOMBRE, (3, 0): OR, (7, 1): DRAP_OR, (7, 2): HERMINE, (2, 2): OR,
             (3, 2): CUIR_SOMBRE, (0, 2): OR},
}
CLIPS_CHEF = {
    1: {"Attente": ("Idle",), "Marche": ("Walking_A",), "Onde": ("2H_Melee_Attack_Chop",),
        "Balayage": ("2H_Melee_Attack_Slice",), "Saut": ("Jump_Full_Long",)},
    2: {"Attente": ("Idle",), "Marche": ("Walking_B",), "Course": ("Running_A",), "Tir": ("1H_Ranged_Shoot",),
        "Recharge": ("1H_Ranged_Reload",), "Grenade": ("Throw",)},
    3: {"Attente": ("Idle",), "Course": ("Running_A",), "Coup1": ("1H_Melee_Attack_Slice_Diagonal",),
        "Coup2": ("1H_Melee_Attack_Slice_Horizontal",), "Coup3": ("1H_Melee_Attack_Chop",), "Fente": ("1H_Melee_Attack_Stab",),
        "Tourbillon": ("2H_Melee_Attack_Spinning",)},
    4: {"Attente": ("Idle",), "Marche": ("Walking_A",), "Orbe": ("Spellcast_Shoot",), "Salve": ("Spellcast_Raise",),
        "Spirale": ("Spellcast_Long",), "Rayon": ("Spellcasting",)},
}
# poses des chefs portés et porteurs : bras levés qui tiennent les chevilles du dessus, jambes à califourchon
BRAS_PORTEUR = [("dir", "upperarm.l", (0.5, -0.3, -0.75)), ("dir", "lowerarm.l", (0.2, -0.95, 0.15)),
                ("dir", "upperarm.r", (-0.5, -0.3, -0.75)), ("dir", "lowerarm.r", (-0.2, -0.95, 0.15))]
JAMBES_ASSIS = [("dir", "upperleg.l", (0.55, 0.35, -0.6)), ("dir", "lowerleg.l", (0.08, 0.25, -1)),
                ("dir", "upperleg.r", (-0.55, 0.35, -0.6)), ("dir", "lowerleg.r", (-0.08, 0.25, -1))]
PENCHE = [("rot", "spine", (1, 0, 0), 12), ("rot", "chest", (1, 0, 0), 8), ("rot", "head", (1, 0, 0), -18)]
ASSISE = Vector((0, 0.25, 0.45))          # bassin du porté (assis sur le haut de la tête du porteur) / base de son cou
if CHEF:
    CORPS_DE[TYPE] = {1: "Barbarian", 2: "Rogue", 3: "Knight", 4: "Mage"}[PHASE]
    PERSOS.append("Accessoires")
    ATLAS = os.path.dirname(ICI) + "/unity-project/Assets/Modeles/Etage2/Boss/Chef_Atlas.png"
    CLIPS[TYPE] = {**CLIPS_CHEF[PHASE], "Entree": ("Cheer",), "Porteur": ("T-Pose",)}
POIDS_BRAS = {}
MAT_MANTEAU = [None]
POIDS_MANTEAU = None


def tenues_chef():
    """Tenues de riche, une par chef (chacun a son personnage KayKit, donc sa colonne de l'atlas), et la palette des
    accessoires (manteau, laiton, or, pierres, fonte, bois)."""
    for p_, t_ in TENUES_RICHES.items():
        for (c, l), (clair, sombre) in t_.items(): recolorer(p_, c, l, clair, sombre)
    for (c, l), (clair, sombre) in TENUES_CHEF.items(): recolorer("Accessoires", c, l, clair, sombre)


def C(col, lig, k=0.4, perso="Accessoires"):
    return (perso, col, lig, k)


def piece(nom, bm, couleur, os_=None):
    """Maille d'une seule couleur de l'atlas ; os_ : nom d'os, « manteau » (poids selon la hauteur) ou « bras »."""
    o = objet_uv(nom, bm, couleur[0], couleur[1], couleur[2], couleur[3])
    if os_: o["os"] = os_
    return o


def boule(r, centre, aplati=(1, 1, 1), sub=2):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    bmesh.ops.scale(bm, vec=aplati, verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=bm.verts)
    return bm


def anneau(rayon, tube, centre, axe=(0, 0, 1), n=20, m=6, ry=None):
    """Tore (rayon, épaisseur du tube) autour de `axe` ; ry : rayon sur le 2e axe (ellipse)."""
    bm = bmesh.new()
    ax = Vector(axe).normalized()
    u = ax.orthogonal().normalized(); v = ax.cross(u)
    ry = ry or rayon
    rangs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c = Vector(centre) + u * math.cos(a) * rayon + v * math.sin(a) * ry
        rad = (u * math.cos(a) + v * math.sin(a)).normalized()
        rangs.append([bm.verts.new(c + rad * math.cos(2 * math.pi * j / m) * tube + ax * math.sin(2 * math.pi * j / m) * tube)
                      for j in range(m)])
    for i in range(n):
        r0, r1 = rangs[i], rangs[(i + 1) % n]
        for j in range(m): bm.faces.new((r0[j], r0[(j + 1) % m], r1[(j + 1) % m], r1[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def L_boite(sx, sy, sz, centre, angle, axe):
    bm = L.boite(sx, sy, sz)
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(angle, 3, Vector(axe)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=bm.verts)
    return bm


def cristal(r_ext, r_int, ep):
    """Étoile taillée à 5 branches (comme celle de l'étage 1) : arêtes vives devant et derrière, face à -y."""
    bm = bmesh.new()
    pointes, creux = [], []
    for k in range(5):
        a = math.pi / 2 + 2 * math.pi * k / 5
        b = a + math.pi / 5
        pointes.append(bm.verts.new((math.cos(a) * r_ext, 0, math.sin(a) * r_ext)))
        creux.append(bm.verts.new((math.cos(b) * r_int, 0, math.sin(b) * r_int)))
    av, ar = bm.verts.new((0, -ep, 0)), bm.verts.new((0, ep, 0))
    for k in range(5):
        k2 = (k + 1) % 5
        for c_ in (av, ar):
            bm.faces.new((c_, pointes[k], creux[k])); bm.faces.new((c_, creux[k], pointes[k2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def fusion(morceaux, nom):
    """[(bmesh, couleur)] -> un seul objet."""
    bm_all = bmesh.new()
    for bm_, (p_, col, lig, k_) in morceaux:
        o_ = objet_uv("tmp", bm_, p_, col, lig, k_)
        bm_all.from_mesh(o_.data); bpy.data.objects.remove(o_)
    return L.objet(nom, bm_all)


def os_monde(nom, bout="head"):
    b = arm.data.bones[nom]
    return arm.matrix_world @ (b.head_local if bout == "head" else b.tail_local)


def garder_sommets(ob, garder):
    """Supprime les sommets de `ob` pour lesquels garder(v, couche) est faux."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    dl = bm.verts.layers.deform.active
    bm.verts.ensure_lookup_table()
    tuer = [v for v in bm.verts if not garder(v, dl)]
    bmesh.ops.delete(bm, geom=tuer, context='VERTS')
    bm.to_mesh(ob.data); bm.free()


def dans_groupe(ob, nom):
    g = ob.vertex_groups.get(nom)
    gi = g.index if g else -1
    return lambda v, dl: dl is not None and gi in v[dl] and v[dl][gi] > 0.5


def poser(nom, base, ops):
    act = clip_main(arm, nom, [(0, base, base.frame_range[0], ops)])
    arm.animation_data.action = act
    bpy.context.scene.frame_set(0)
    bpy.context.view_layer.update()
    return act


def figer(ob):
    """Applique le squelette (pose courante) au maillage : il devient une statue."""
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    for m in [m for m in ob.modifiers if m.type == 'ARMATURE']: bpy.ops.object.modifier_apply(modifier=m.name)
    ob.data.transform(ob.matrix_world); ob.matrix_world = Matrix()


def export_statique():
    """Mode statique : le chef posé, sauvé dans un .blend avec ses repères. Assis : statue (sans groupes). Porteur
    (le gobelin du bas) : bras figés, le reste garde ses poids ; ce qui suivait le haut du corps suit le bassin, ce qui
    suivait les jambes (jambes, bas de robe) continue de les suivre : ce sont elles qui marchent."""
    pose = args[args.index("statique") + 1]
    sortie = next(a for a in args if a.endswith(".blend"))
    ops = BRAS_PORTEUR + (JAMBES_ASSIS + PENCHE if pose == "assis" else [])
    poser("Pose", clips["Porteur"], ops)
    pb = arm.pose.bones
    reperes = {"hanche": arm.matrix_world @ pb["hips"].head, "cou": arm.matrix_world @ pb["head"].head}
    figer(corps_ob)
    if pose == "porteur":
        bas = {"hips", "root", "upperleg.l", "upperleg.r", "lowerleg.l", "lowerleg.r", "foot.l", "foot.r", "toes.l", "toes.r"}
        noms = {g.index: g.name for g in corps_ob.vertex_groups}
        gh = corps_ob.vertex_groups.get("hips") or corps_ob.vertex_groups.new(name="hips")
        for v in corps_ob.data.vertices:
            haut_ = [(g.group, g.weight) for g in v.groups if noms[g.group] not in bas and not noms[g.group].startswith("_")]
            w = sum(x[1] for x in haut_)
            for gi, _ in haut_: corps_ob.vertex_groups[gi].remove([v.index])
            if w > 0: gh.add([v.index], w, 'ADD')
        for g in list(corps_ob.vertex_groups):
            if g.name.startswith("_"): corps_ob.vertex_groups.remove(g)
    else:
        corps_ob.vertex_groups.clear()
    mw = corps_ob.matrix_world.copy(); corps_ob.parent = None; corps_ob.matrix_world = mw
    for k, v in reperes.items(): corps_ob[k] = list(v)
    corps_ob.name = "Chef%d_%s" % (PHASE, pose)
    bpy.data.libraries.write(sortie, {corps_ob}, fake_user=True)
    print("STATIQUE", sortie, {k: tuple(round(x, 3) for x in v) for k, v in reperes.items()})


def charger_statiques():
    """Génère (en parallèle, avec ce script) puis charge les chefs du dessous : le plus bas est porteur, les autres assis."""
    import subprocess
    d = os.path.join(os.environ.get("TEMP", ICI), "gob_chefs"); os.makedirs(d, exist_ok=True)
    voulus = [(k, "porteur" if k == 4 else "assis") for k in range(4, PHASE, -1)]
    procs, chemins = [], []
    for k, pose in voulus:
        p = os.path.join(d, "chef%d_%s.blend" % (k, pose)).replace("\\", "/")
        chemins.append(p)
        if not os.path.exists(p) or os.path.getmtime(p) < os.path.getmtime(os.path.abspath(__file__)):
            procs.append(subprocess.Popen([bpy.app.binary_path, "-b", "--factory-startup", "-P", os.path.abspath(__file__),
                                           "--", "chef%d" % k, "statique", pose, p],
                                          stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
    for p_ in procs: p_.wait()
    obs = []
    for p in chemins:
        with bpy.data.libraries.load(p) as (src, dst): dst.objects = [n for n in src.objects if n.startswith("Chef")]
        o = dst.objects[0]; o.parent = None; bpy.context.scene.collection.objects.link(o)
        obs.append(o)
    return obs                                     # du bas vers le haut


def empiler():
    """Pose les chefs du dessous, ajoute l'os « Pile » et monte le chef du haut (buste, bras, tête) sur leurs épaules.
    Les jambes qui marchent sont celles du porteur (le chef du bas). Renvoie (statues, bassin du haut, bassin du bas)."""
    sous = charger_statiques()
    bas_z = os_monde("hips").z
    if not sous: return [], bas_z, bas_z
    cou = Vector(sous[0]["cou"])
    for o in sous[1:]:                              # les assis, du bas vers le haut
        d = cou + ASSISE - Vector(o["hanche"])
        o.data.transform(Matrix.Translation(d))
        cou = Vector(o["cou"]) + d
    T = cou + ASSISE - os_monde("hips")
    # jambes assises du chef du haut : copie de ses jambes, figée en pose assise, montée avec lui
    jambes = corps_ob.copy(); jambes.data = corps_ob.data.copy(); bpy.context.scene.collection.objects.link(jambes)
    garder_sommets(jambes, dans_groupe(jambes, "_jambe"))
    poser("Assis", clips["Porteur"], JAMBES_ASSIS)
    figer(jambes); jambes.vertex_groups.clear()
    jambes.data.transform(Matrix.Translation(T))
    arm.animation_data.action = clips["Attente"]; bpy.context.scene.frame_set(0)
    # ses vraies jambes disparaissent : celles du porteur marchent
    dj = dans_groupe(corps_ob, "_jambe")
    garder_sommets(corps_ob, lambda v, dl: not dj(v, dl))
    # squelette : os Pile (bassin -> nouveau départ du buste), tout le buste monté de T
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = arm; arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    tl = arm.matrix_world.inverted().to_3x3() @ T
    sp = eb["spine"]
    pile = eb.new("Pile"); pile.head = sp.head.copy(); pile.tail = sp.head + tl; pile.parent = eb["hips"]
    pile.roll = 0; pile.use_deform = True
    haut_ = [b for b in eb if b == sp or sp in b.parent_recursive]
    neuf = {b.name: (b.head + tl, b.tail + tl) for b in haut_}
    sp.use_connect = False; sp.parent = pile
    for b in haut_: b.head, b.tail = neuf[b.name]
    bpy.ops.object.mode_set(mode='OBJECT')
    hauts = {b.name for b in arm.data.bones if b.name == "spine" or arm.data.bones["spine"] in b.parent_recursive}
    me = corps_ob.data
    gp = corps_ob.vertex_groups.new(name="Pile").index
    noms = {g.index: g.name for g in corps_ob.vertex_groups}
    tm = corps_ob.matrix_world.inverted().to_3x3() @ T
    for v in me.vertices:
        v.co += tm
        bas = [(g.group, g.weight) for g in v.groups if noms[g.group] not in hauts and g.group != gp and not noms[g.group].startswith("_")]
        w = sum(x[1] for x in bas)
        for gi, _ in bas: corps_ob.vertex_groups[gi].remove([v.index])
        if w > 0: corps_ob.vertex_groups[gp].add([v.index], w, 'ADD')
    for o in sous[1:] + [jambes]: o["os"] = "Pile"
    sous[0]["garder_poids"] = 1
    return sous + [jambes], os_monde("hips").z + T.z, bas_z


def profil_pile(z0, z1, n):
    """Silhouette de la pile (sans les bras du chef du haut) : par tranche de hauteur, centre y et demi-largeurs x, y."""
    exclus = {corps_ob.vertex_groups[g].index for g in ("upperarm.l", "upperarm.r", "lowerarm.l", "lowerarm.r",
                                                         "wrist.l", "wrist.r", "hand.l", "hand.r") if g in corps_ob.vertex_groups}
    pts = [corps_ob.matrix_world @ v.co for v in corps_ob.data.vertices
           if not any(g.group in exclus and g.weight > 0.3 for g in v.groups)]
    P = np.array([p[:] for p in pts])
    tr = []
    for i in range(n + 1):
        z = z1 + (z0 - z1) * i / n                   # du haut vers le bas
        s = P[np.abs(P[:, 2] - z) < abs(z1 - z0) / n]
        if len(s) < 4: tr.append(None); continue
        tr.append((z, (s[:, 1].min() + s[:, 1].max()) / 2, np.abs(s[:, 0]).max(), (s[:, 1].max() - s[:, 1].min()) / 2))
    return tr


def surface_manteau(prof, t, a, dehors=0.0):
    """Point du manteau (t : 0 épaules -> 1 bas, a : angle depuis le devant) et sa normale, `dehors` au-dessus du tissu."""
    n_z = len(prof) - 1
    f = min(max(t, 0.0), 1.0) * n_z
    i = min(int(f), n_z - 1); u = f - i
    z, cy, rx, ry = [prof[i][k] * (1 - u) + prof[i + 1][k] * u for k in range(4)]
    dos = math.exp(-((a - math.pi) / 0.9) ** 2)
    bord = min(1.0, max(0.0, (min(a, 2 * math.pi - a) - 0.6) / 0.9))      # pas de plis le long de l'ouverture
    k = 1 + dehors / max(rx, 0.01)
    p = Vector((rx * k * math.sin(a), cy - ry * k * math.cos(a), z))
    nrm = Vector((math.sin(a) / rx, -math.cos(a) / ry, 0)).normalized()
    return p, nrm


def motif(prof, t, a, poly, ep=0.02, dehors=0.04, couleur=None, nom="Motif"):
    """Pièce plate (polygone 2D : u le long du tour, v vers le haut) cousue sur le manteau au point (t, a)."""
    p, nrm = surface_manteau(prof, t, a, dehors)
    H = prof[0][0] - prof[-1][0]
    R = (prof[int(t * (len(prof) - 1))][2] + prof[int(t * (len(prof) - 1))][3]) / 2
    bm = bmesh.new()
    vs = [bm.verts.new(surface_manteau(prof, t - v / H, a + u / R, dehors)[0]) for u, v in poly]
    f = bm.faces.new(vs)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if f.normal.dot(nrm) < 0: f.normal_flip()
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=ep)
    return piece(nom, bm, couleur, "manteau")


def etoile2d(r_ext, r_int, cx=0.0, cy=0.0, n=5):
    return [(cx + math.cos(math.pi / 2 + math.pi * k / n) * (r_ext if k % 2 == 0 else r_int),
             cy + math.sin(math.pi / 2 + math.pi * k / n) * (r_ext if k % 2 == 0 else r_int)) for k in range(2 * n)]


def manteau(z_epaule, z_taille, z_bas_pile, statues):
    """Long manteau de velours rouge, ouvert devant (on y voit les visages empilés) ; il suit la pile au plus près (les
    oreilles des chefs du dessous sont pliées dedans). Motifs brodés dans sa texture ; revers et ourlet de laiton,
    boutons d'or, col de fourrure, bas effiloché."""
    global POIDS_MANTEAU
    n_z, n_a = 20, 32
    z_sol = 0.07
    xs = abs(os_monde("upperarm.l").x)
    exclus = {corps_ob.vertex_groups[g].index for g in ("upperarm.l", "upperarm.r", "lowerarm.l", "lowerarm.r",
                                                         "wrist.l", "wrist.r", "hand.l", "hand.r", "handslot.r", "handslot.l", "head")
              if g in corps_ob.vertex_groups}
    pts = [corps_ob.matrix_world @ v.co for v in corps_ob.data.vertices if not any(g.group in exclus and g.weight > 0.3 for g in v.groups)]
    pts += [o.matrix_world @ v.co for o in statues for v in o.data.vertices]
    P = np.array([p[:] for p in pts])
    t_taille = (z_epaule - z_taille) / max(z_epaule - z_sol, 0.1)
    ouv_t = lambda t: 0.6 + 0.3 * t                  # demi-ouverture devant (rad)
    pas = abs(z_epaule - z_sol) / n_z
    req = []
    for i in range(n_z + 1):
        t = i / n_z
        z = z_epaule + (z_sol - z_epaule) * t
        s = P[np.abs(P[:, 2] - z) < pas * 0.6]
        if len(s) < 4: req.append(None); continue
        coeur = s[np.abs(s[:, 0]) < 0.3]
        cy = (coeur[:, 1].min() + coeur[:, 1].max()) / 2 if len(coeur) > 3 else (s[:, 1].min() + s[:, 1].max()) / 2
        ang = np.arctan2(np.abs(s[:, 0]), -(s[:, 1] - cy))
        hors = s[ang > ouv_t(t) - 0.15]
        if not len(hors): hors = s
        rx = max(xs * 1.05, np.abs(hors[:, 0]).max() + 0.015)
        ry = max(xs * 0.8, (hors[:, 1].max() - cy) + 0.015)
        e = ((hors[:, 0] / rx) ** 2 + ((hors[:, 1] - cy) / ry) ** 2).max()
        if e > 1: rx, ry = rx * math.sqrt(e), ry * math.sqrt(e)
        req.append([z, cy, rx, ry])
    for i in range(n_z + 1):                          # tranches vides (jambes du bas) : comme au-dessus
        if req[i] is None: req[i] = list(req[i - 1]) if i else [z_epaule, 0.0, xs * 1.05, xs * 0.8]
        req[i][0] = z_epaule + (z_sol - z_epaule) * i / n_z
    # forme simple : une cloche lisse et droite, des épaules au sol, qui contient toute la pile (pas de creux, pas de plis)
    cy_ = float(np.median([r[1] for r in req]))
    rxs, rys = max(req[0][2], xs * 1.0), max(req[0][3], xs * 0.8)
    rx_, ry_ = [rxs], [rys]                          # descend sans jamais se resserrer
    for i in range(1, n_z + 1):
        rx_.append(max(rx_[-1], req[i][2] + 0.01)); ry_.append(max(ry_[-1], req[i][3] + abs(req[i][1] - cy_) + 0.01))
    for _ in range(6):                               # lissé (sans repasser sous ce qu'il faut couvrir)
        for v_, k_ in ((rx_, 2), (ry_, 3)):
            w_ = v_[:]
            for i in range(1, n_z): v_[i] = max((w_[i - 1] + w_[i] + w_[i + 1]) / 3, v_[i - 1])
    evase = {3: 0.35, 4: 0.55}.get(PHASE, 0.0)        # chefs 3 et 4 : moins de gobelins dessous, la robe s'évase plus vers le bas
    for i in range(n_z + 1):
        k_ = 1 + evase * (i / n_z) ** 1.6
        rx_[i] *= k_; ry_[i] *= k_
    prof = [(req[i][0], cy_, rx_[i], ry_[i]) for i in range(n_z + 1)]
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    rangs = []
    z0, cy0, rx0, ry0 = prof[0]
    rangs.append([bm.verts.new((xs * 1.12 * math.sin(a), cy0 - ry0 * 0.75 * math.cos(a), z0 + 0.12))
                  for a in (0.7 + (2 * math.pi - 1.4) * j / n_a for j in range(n_a + 1))])      # épaules
    for i, (z, cy, rx, ry) in enumerate(prof):
        t = i / n_z
        ouv = ouv_t(t)
        r = []
        for j in range(n_a + 1):
            a = ouv + (2 * math.pi - 2 * ouv) * j / n_a
            p, _ = surface_manteau(prof, t, a)
            r.append(bm.verts.new(p))
        rangs.append(r)
    # traîne : le bas du dos du même manteau continue au sol derrière lui (phases 2 à 4), d'un seul tenant
    longueur = (PHASE - 1) * 1.1 + 0.5 if PHASE > 1 else 0
    n_t = 6 if longueur > 0 else 0
    pied = [v.co.copy() for v in rangs[-1]]
    angles = [ouv_t(1) + (2 * math.pi - 2 * ouv_t(1)) * j / n_a for j in range(n_a + 1)]
    for k in range(1, n_t + 1):
        s_ = k / n_t
        r = []
        for j, a in enumerate(angles):
            w = max(0.0, -math.cos(a)) ** 2                   # 1 au milieu du dos, 0 sur les côtés
            q = pied[j] + Vector((pied[j].x * 0.25 * w * s_, longueur * w * s_, 0))
            q.z = z_sol + 0.03 + (pied[j].z - z_sol - 0.03) * (1 - w * s_) + 0.02 * (1 + math.sin(3 * a + 4 * s_)) * w
            r.append(bm.verts.new(q))
        rangs.append(r)
    # v de la texture : longueur de tissu depuis les épaules, la même pour toutes les colonnes (le motif garde sa taille
    # et sa place ; la traîne ne fait que le prolonger). La bande brodée suit le bas de chaque colonne (texture_manteau).
    dist = [[0.0] * (n_a + 1) for _ in rangs]
    for i in range(1, len(rangs)):
        for j in range(n_a + 1):
            dist[i][j] = dist[i - 1][j] + (rangs[i][j].co - rangs[i - 1][j].co).length
    Hh = max(max(dist[-1]), 0.1)
    Hcorps = dist[n_z + 1][n_a // 2]                    # épaules -> ourlet du dos, sans la traîne
    bas = [Hh - dist[-1][j] for j in range(n_a + 1)]     # hauteur (texture) du bas de chaque colonne
    dist = [[Hh - d for d in rg] for rg in dist]
    Larc = (2 * math.pi - 2 * ouv_t(0.5)) * (prof[n_z // 2][2] + prof[n_z // 2][3]) / 2
    for ir, (r0, r1) in enumerate(zip(rangs, rangs[1:])):
        for j in range(n_a):
            f = bm.faces.new((r0[j], r0[j + 1], r1[j + 1], r1[j]))
            for l, (ii, jj) in zip(f.loops, ((ir, j), (ir, j + 1), (ir + 1, j + 1), (ir + 1, j))):
                l[uvl].uv = (jj / n_a, dist[ii][jj] / Hh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        c = f.calc_center_median()
        if f.normal.dot(Vector((c.x, c.y - cy0, 0))) < 0: f.normal_flip()
        if c.z < z_sol + 0.15 and abs(f.normal.z) > 0.6 and f.normal.z < 0: f.normal_flip()   # traîne posée au sol : endroit vers le haut
    bords = [[rg[0].co.copy() for rg in rangs], [rg[-1].co.copy() for rg in rangs]]
    ourlet = [v.co.copy() for v in rangs[-1]]
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=-0.03)
    m = L.objet("Manteau", bm)
    m["os"] = "manteau"; m["mat_propre"] = 1
    MAT_MANTEAU[0] = texture_manteau(Larc, Hh, Hcorps, bas)
    m.data.materials.append(MAT_MANTEAU[0])
    lisse(m)
    out = [m]

    def poids(z):                                     # buste : passe en douceur poitrine -> ventre -> pile
        if z >= z_taille + 0.6: return [("chest", 1.0)]
        if z >= z_taille + 0.25:
            t = (z - z_taille - 0.25) / 0.35
            return [("chest", t), ("spine", 1 - t)]
        if z >= z_taille:
            t = (z - z_taille) / 0.25
            return [("spine", t), ("Pile" if PILE > 1 else "hips", 1 - t)]
        if PILE == 1: return [("hips", 1.0)]
        if z >= z_bas_pile + 0.3: return [("Pile", 1.0)]
        t = min(1.0, max(0.0, (z - z_bas_pile + 0.2) / 0.5))
        return [("Pile", t), ("hips", 1 - t)]
    y_dos = max(p.y for p in pied)

    def poids_co(co):                                 # traîne et ourlet : suivent la racine, pas le bassin qui plonge
        base = poids(co.z)
        t = min(1.0, max(0.0, (co.y - y_dos) / 0.35)) if longueur > 0 else 0.0
        t = max(t, 0.6 * min(1.0, max(0.0, (z_sol + 0.35 - co.z) / 0.35)))
        if t <= 0: return base
        return [(n_, w_ * (1 - t)) for n_, w_ in base] + [("root", t)]
    POIDS_MANTEAU = poids_co
    return out, prof


def traine(prof):
    """Pan du manteau qui traîne au sol derrière lui (phases 2 à 4), d'autant plus long que la pile a rapetissé."""
    long = (PHASE - 1) * 0.55
    if long <= 0: return []
    z, cy, rx, ry = prof[-1]
    bm = bmesh.new()
    rangs = []
    for i in range(8):
        t = i / 7
        y = cy + ry * 0.9 + long * t; zz = 0.03 + 0.25 * (1 - t) ** 2; w = rx * (0.85 + 0.1 * t - 0.45 * t ** 3)
        rangs.append([bm.verts.new((x * w, y, zz + 0.03 * math.sin(3 * x + 2 * t))) for x in (-1, -0.66, -0.33, 0, 0.33, 0.66, 1)])
    for r0, r1 in zip(rangs, rangs[1:]):
        for k in range(6): bm.faces.new((r0[k], r0[k + 1], r1[k + 1], r1[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.03)
    o = piece("Traine", bm, C(0, 1, 0.55), "hips"); lisse(o)
    o["mat_propre"] = 1; o.data.materials.clear(); o.data.materials.append(MAT_MANTEAU[0])
    uv = o.data.uv_layers.active.data                     # même velours damassé que le manteau
    for l in o.data.loops:
        c = o.data.vertices[l.vertex_index].co
        uv[l.index].uv = (0.5 + c.x / 4, 0.55 + (c.y - cy) / 6)
    return [o]


def manches():
    """Manches du manteau (même velours damassé) sur les bras du chef du haut, de l'épaule au poignet, larges et
    évasées, parement de laiton au poignet. Poids : épaule mêlée à la poitrine, puis bras, puis avant-bras."""
    out = []
    n, n_r = 14, 11
    for s in ("l", "r"):
        e, c_, p = os_monde("upperarm." + s), os_monde("lowerarm." + s), os_monde("hand." + s)
        r_bras, _, _ = epaisseur_os("upperarm." + s, 0.4)
        r_avb, _, _ = epaisseur_os("lowerarm." + s, 0.5)
        dep = Vector((e.x * 0.8, e.y, e.z))                           # départ : dans l'épaule
        bm = bmesh.new()
        uvl = bm.loops.layers.uv.new("UVMap")
        rangs, ts = [], []
        for i in range(n_r):
            t = i / (n_r - 1)
            q = dep.lerp(c_, t * 2) if t <= 0.5 else c_.lerp(p, (t - 0.5) * 2)
            nxt = (c_ - dep) if t <= 0.5 else (p - c_)
            d = nxt.normalized()
            a = d.orthogonal().normalized(); b = d.cross(a)
            r = (r_bras + 0.06) * (1 - t) + (r_avb + 0.05) * t + (0.05 * (t - 0.75) / 0.25 if t > 0.75 else 0)
            rangs.append([bm.verts.new(q + (a * math.cos(2 * math.pi * k / n) + b * math.sin(2 * math.pi * k / n)) * r) for k in range(n + 1)])
            ts.append(t)
        for i in range(n_r - 1):
            for k in range(n):
                f = bm.faces.new((rangs[i][k], rangs[i][k + 1], rangs[i + 1][k + 1], rangs[i + 1][k]))
                for l, (kk, ii) in zip(f.loops, ((k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1))):
                    l[uvl].uv = (0.06 + 0.12 * kk / n, 0.62 + 0.14 * ts[ii])       # zone unie de damas
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            ce = f.calc_center_median()
            proches = []
            for a_, b_ in ((dep, c_), (c_, p)):
                d_ = b_ - a_; t_ = min(1.0, max(0.0, (ce - a_).dot(d_) / d_.length_squared))
                proches.append(a_ + d_ * t_)
            pr = min(proches, key=lambda q_: (ce - q_).length)
            if f.normal.dot(ce - pr) < 0: f.normal_flip()
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=-0.02)
        o = L.objet("Manche", bm)
        o["os"] = "bras"; o["mat_propre"] = 1
        o.data.materials.append(MAT_MANTEAU[0])
        lisse(o)

        def poids(co, s=s, dep=dep, p=p, c_=c_):
            ax_ = p - dep
            t = (Vector(co) - dep).dot(ax_.normalized()) / ax_.length
            tc = (c_ - dep).length / ax_.length
            if t < 0.12: k = max(0.0, t / 0.12); return [("chest", 1 - k), ("upperarm." + s, k)]
            if t < tc - 0.07: return [("upperarm." + s, 1.0)]
            if t > tc + 0.07: return [("lowerarm." + s, 1.0)]
            k = (t - tc + 0.07) / 0.14
            return [("upperarm." + s, 1 - k), ("lowerarm." + s, k)]
        POIDS_BRAS[o.name] = poids
        out.append(o)
    return out


def sac(prof):
    """Grand sac à dos de voyage cousu au dos du manteau : corps de toile à coins arrondis, poche de cuir devant,
    poches latérales, rabat bouclé, couverture roulée dessus, gamelle accrochée, bretelles ; en dépassent les armes des
    chefs suivants (crosse du fusil, poignée de l'épée, bâton)."""
    zc = os_monde("chest").z + 0.02
    n_z = len(prof) - 1
    t = min(range(n_z + 1), key=lambda i: abs(prof[i][0] - zc)) / n_z
    p_dos, _ = surface_manteau(prof, t, math.pi, 0.06)
    y0 = p_dos.y                                           # contre le manteau
    Lx, Ly, Lz = 0.82, 0.4, 0.95
    yc = y0 + Ly / 2
    out = []
    def boite(nom, sx, sy, sz, c, couleur, ch=0.04, reduit=(1, 1)):
        bm = L.boite(sx, sy, sz, chanfrein=ch, haut_reduit=reduit)
        bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
        out.append(piece(nom, bm, couleur))
    boite("Sac", Lx, Ly, Lz, (0, yc, zc), C(7, 2, 0.4), ch=0.08, reduit=(0.92, 0.9))
    boite("Fond", Lx * 1.02, Ly * 1.04, 0.07, (0, yc, zc - Lz / 2 + 0.02), C(5, 2, 0.5), ch=0.02)       # fond de cuir
    boite("Poche", Lx * 0.62, 0.12, Lz * 0.38, (0, y0 + Ly + 0.05, zc - Lz * 0.18), C(5, 2, 0.4), ch=0.03)
    boite("RabatPoche", Lx * 0.64, 0.13, 0.1, (0, y0 + Ly + 0.06, zc - Lz * 0.02), C(5, 2, 0.55), ch=0.025)
    out.append(piece("Boucle", boule(0.03, (0, y0 + Ly + 0.125, zc - Lz * 0.06), (1, 0.4, 1.1), 1), C(4, 0, 0.3)))
    for s in (-1, 1):                                      # poches latérales
        out.append(piece("PocheCote", tube_plat([(s * (Lx / 2 + 0.06), yc, zc - Lz * 0.42), (s * (Lx / 2 + 0.07), yc, zc - Lz * 0.05)],
                                                [0.09, 0.08], [0.1, 0.09], (0, 1, 0), n=10), C(7, 1, 0.45)))
        out.append(piece("Lacet", anneau(0.095, 0.012, (s * (Lx / 2 + 0.07), yc, zc - Lz * 0.12), axe=(0, 0, 1), n=12, m=4, ry=0.1), C(5, 2, 0.7)))
    # rabat du dessus, deux sangles qui descendent jusqu'à leurs boucles
    boite("Rabat", Lx * 0.96, Ly * 1.12, 0.07, (0, yc + 0.03, zc + Lz / 2 + 0.01), C(5, 2, 0.45), ch=0.025)
    for x in (-0.18, 0.18):
        out.append(piece("Sangle", tube_plat([(x, yc + 0.03, zc + Lz / 2 + 0.05), (x, y0 + Ly + 0.03, zc + Lz / 2 - 0.02),
                                              (x, y0 + Ly + 0.02, zc + Lz * 0.12)], [0.035] * 3, [0.01] * 3, (1, 0, 0), n=6), C(5, 2, 0.65)))
        out.append(piece("Boucle", L_boite(0.07, 0.025, 0.06, (x, y0 + Ly + 0.03, zc + Lz * 0.12), 0, (0, 0, 1)), C(4, 0, 0.3)))
    # couverture roulée sur le dessus, deux liens
    zr = zc + Lz / 2 + 0.13
    out.append(piece("Couverture", tube_plat([(-Lx / 2 - 0.05, yc, zr), (Lx / 2 + 0.05, yc, zr)], [0.1, 0.1], [0.1, 0.1], (0, 1, 0), n=12), C(7, 1, 0.4)))
    for x in (-0.24, 0.24):
        out.append(piece("Lien", anneau(0.105, 0.014, (x, yc, zr), axe=(1, 0, 0), n=12, m=4), C(5, 2, 0.6)))
    # gamelle accrochée sur le côté
    out.append(piece("Gamelle", tube_plat([(Lx / 2 + 0.05, y0 + Ly + 0.02, zc + 0.02), (Lx / 2 + 0.05, y0 + Ly + 0.1, zc + 0.02)],
                                          [0.08, 0.08], [0.08, 0.08], (1, 0, 0), n=10), C(6, 2, 0.35)))
    # bretelles par-dessus les épaules du chef du haut
    for s, x in (("l", 0.2), ("r", -0.2)):
        e = os_monde("upperarm." + s)
        out.append(piece("Bretelle", tube_plat([(x, y0, zc + Lz * 0.35), (x * 1.15, e.y + 0.12, e.z + 0.22), (x * 1.1, e.y - 0.12, e.z + 0.2),
                                                (x * 0.95, e.y - 0.26, e.z - 0.2)], [0.045] * 4, [0.016] * 4, (1, 0, 0), n=6), C(5, 2, 0.6)))
    # armes des chefs suivants, plantées dans le sac derrière la couverture
    zt_ = zc + Lz / 2
    if PHASE < 2:          # crosse du fusil
        out.append(piece("Crosse", tube_plat([(0.2, yc - 0.06, zt_ - 0.1), (0.27, yc - 0.06, zt_ + 0.25), (0.3, yc - 0.06, zt_ + 0.36)],
                                             [0.05, 0.06, 0.075], [0.035, 0.04, 0.05], (1, 0, 0), n=8), C(1, 2, 0.4)))
        out.append(piece("Plaque", L_boite(0.16, 0.11, 0.025, (0.3, yc - 0.06, zt_ + 0.37), 0, (0, 0, 1)), C(4, 0, 0.4)))
    if PHASE < 3:          # poignée de l'épée
        out.append(piece("Garde", tube_plat([(-0.34, yc - 0.08, zt_ + 0.12), (-0.08, yc - 0.08, zt_ + 0.16)], [0.026] * 2, [0.026] * 2, (0, 1, 0)), C(4, 0, 0.4)))
        out.append(piece("Poignee", tube_plat([(-0.21, yc - 0.08, zt_ - 0.05), (-0.23, yc - 0.08, zt_ + 0.36)], [0.03] * 2, [0.03] * 2, (1, 0, 0)), C(5, 2, 0.5)))
        out.append(piece("Pommeau", boule(0.05, (-0.235, yc - 0.08, zt_ + 0.39)), C(4, 0, 0.3)))
    if PHASE < 4:          # bâton magique
        out.append(piece("Baton", tube_plat([(0.02, yc - 0.1, zt_ - 0.1), (-0.02, yc - 0.1, zt_ + 0.62)], [0.035] * 2, [0.035] * 2, (1, 0, 0)), C(1, 2, 0.6)))
        out.append(piece("Cristal", boule(0.075, (-0.025, yc - 0.1, zt_ + 0.71), (0.8, 0.8, 1.4), 1), C(4, 3, 0.3, "Barbarian")))
    for o in out:
        if o.name.startswith(("Couverture", "PocheCote", "Gamelle")): lisse(o)
    return out


def couronne():
    """Couronne de chef gobelin, sertie de la deuxième étoile : bandeau de laiton martelé à deux bourrelets, huit
    fleurons à boules d'or, pierres rouges et violettes serties, rivets, coiffe de velours ; devant, un chaton à griffes
    tient l'étoile taillée. Objets « Couronne » (sur l'os de la tête) et « Etoile » (enfant de la couronne)."""
    gi = corps_ob.vertex_groups["head"].index
    tete_ = [corps_ob.matrix_world @ v.co for v in corps_ob.data.vertices
             if any(g.group == gi and g.weight > 0.9 for g in v.groups) and abs((corps_ob.matrix_world @ v.co).x) < 0.4]
    zt = max(p.z for p in tete_)
    cy = sum(p.y for p in tete_) / len(tete_)
    # bandeau posé sur le crâne : rayon mesuré à sa hauteur (oreilles et nez exclus)
    zb, hb = (zt - 0.12, 0.13) if PHASE == 4 else (zt - 0.17, 0.13)   # phase 4 : posée plus haut, sur le haut du crâne
    tranche = [p for p in tete_ if zb - 0.03 < p.z < zb + 0.05]
    cy = sum(p.y for p in tranche) / len(tranche)
    rs = sorted(math.hypot(p.x, p.y - cy) for p in tranche)
    r = (rs[int(len(rs) * 0.9)] + 0.015) * (0.9 if PHASE == 4 else 1.0)
    ctr = Vector((0, cy, 0))
    mx = []
    n = 16
    bm = bmesh.new()                                  # bandeau évasé à 16 pans (martelé)
    bas = [bm.verts.new((r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n), zb)) for k in range(n)]
    hau = [bm.verts.new((r * 1.07 * math.cos(2 * math.pi * k / n), cy + r * 1.07 * math.sin(2 * math.pi * k / n), zb + hb)) for k in range(n)]
    for k in range(n): bm.faces.new((bas[k], bas[(k + 1) % n], hau[(k + 1) % n], hau[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.03)
    mx.append((bm, C(4, 0, 0.35)))
    mx.append((anneau(r * 1.01, 0.022, (0, cy, zb), n=24), C(3, 0, 0.3)))
    mx.append((anneau(r * 1.08, 0.022, (0, cy, zb + hb), n=24), C(3, 0, 0.3)))
    for k in range(16):                               # rivets
        a = 2 * math.pi * (k + 0.5) / 16
        mx.append((boule(0.012, (r * 1.04 * math.cos(a), cy + r * 1.04 * math.sin(a), zb + 0.035), sub=1), C(4, 0, 0.7)))
    for k in range(8):                                # fleurons (le grand de devant porte l'étoile)
        a = -math.pi / 2 + 2 * math.pi * k / 8
        grand = k % 2 == 0
        h = (0.3 if k == 0 else 0.2) if grand else 0.12
        u = Vector((math.cos(a), math.sin(a), 0))
        base = ctr + u * (r * 1.07) + Vector((0, 0, zb + hb - 0.01))
        pts = [base, base + u * 0.015 + Vector((0, 0, h * 0.45)), base + u * 0.02 + Vector((0, 0, h))]
        larg = 0.07 if grand else 0.05
        mx.append((tube_plat(pts, [larg, larg * 0.75, 0.0001], [0.014, 0.012, 0.0001], Vector((-u.y, u.x, 0)), n=6), C(4, 0, 0.35)))
        if k != 0: mx.append((boule(0.03 if grand else 0.022, pts[-1] + Vector((0, 0, 0.02)), sub=1), C(3, 0, 0.25)))
        b_ = 2 * math.pi * (k + 0.5) / 8 - math.pi / 2  # pierres serties entre les fleurons
        ub = Vector((math.cos(b_), math.sin(b_), 0))
        pc = ctr + ub * (r * 1.07) + Vector((0, 0, zb + hb * 0.55))
        mx.append((boule(0.03, pc + ub * 0.012, (1, 1, 1.2), 1), C(0, 3, 0.2, "Barbarian") if k % 2 else C(4, 3, 0.3, "Barbarian")))
        mx.append((anneau(0.036, 0.008, pc + ub * 0.008, axe=ub, n=10, m=4), C(3, 0, 0.3)))
    mx.append((boule(r * 0.98, (0, cy, zb + hb - 0.02), (1, 1, 0.45), 2), C(6, 1, 0.4)))     # coiffe de velours
    ef = ctr + Vector((0, -r * 1.09 - 0.03, zb + hb + 0.13))                                  # chaton de l'étoile
    mx.append((anneau(0.1, 0.018, ef + Vector((0, 0.02, 0)), axe=(0, 1, 0), n=20, m=6), C(3, 0, 0.3)))
    for k in range(5):
        a = math.pi / 2 + 2 * math.pi * k / 5
        d = Vector((math.cos(a), 0, math.sin(a)))
        mx.append((tube_plat([ef + d * 0.075 + Vector((0, 0.03, 0)), ef + d * 0.13, ef + d * 0.135 + Vector((0, -0.03, 0))],
                             [0.012, 0.01, 0.0001], [0.012, 0.01, 0.0001], (0, 1, 0), n=5), C(3, 0, 0.3)))
    cour = fusion(mx, "Couronne")
    centre = Vector((0, cy, zb + hb * 0.5))
    cour.data.transform(Matrix.Translation(-centre)); cour.location = centre
    et = L.objet("Etoile", cristal(0.15, 0.065, 0.05))
    et.data.uv_layers.new(name="UVMap")
    for l in et.data.uv_layers.active.data: l.uv = case_uv("Accessoires", 3, 0, 0.2)
    et.location = ef
    mat_et = bpy.data.materials.new("Etoile"); mat_et.use_nodes = True
    mat_et.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (1.0, 0.85, 0.3, 1)
    cour.data.materials.append(mat); et.data.materials.append(mat_et)
    tb = arm.data.bones["head"]
    M = arm.matrix_world @ tb.matrix_local @ Matrix.Translation((0, tb.length, 0))
    bpy.context.view_layer.update()
    w = cour.matrix_world.copy()
    cour.parent = arm; cour.parent_type = 'BONE'; cour.parent_bone = "head"
    cour.matrix_parent_inverse = M.inverted(); cour.matrix_world = w
    bpy.context.view_layer.update()
    we = et.matrix_world.copy()
    et.parent = cour; et.matrix_parent_inverse = cour.matrix_world.inverted(); et.matrix_world = we
    return [cour, et]


def arme_chef():
    """Arme de la phase dans la main droite (et une grenade dans la gauche en phase 2)."""
    if PHASE == 4:
        ARMES[TYPE] = ("Mage", "2H_Staff", "Baton"); return arme(arm, TYPE)
    ARMES[TYPE] = {1: ("Barbarian", "2H_Axe", "Marteau"), 2: ("Rogue", "1H_Crossbow", "Fusil"), 3: ("Knight", "2H_Sword", "Epee")}[PHASE]
    ob = arme(arm, TYPE)[0]
    co = np.array([v.co[:] for v in ob.data.vertices])
    lo, hi = co.min(0), co.max(0)
    ax = int(np.argmax(hi - lo))                          # manche / canons
    autres = sorted([i for i in range(3) if i != ax], key=lambda i: -(hi[i] - lo[i]))
    def P(a, b, c):                                       # (le long du manche, sens de la tête, travers)
        v = [0.0, 0.0, 0.0]; v[ax], v[autres[0]], v[autres[1]] = a, b, c
        return Vector(v)
    def bloc(sa, sb, sc, centre, ch=0.0):                 # boîte alignée sur (manche, tête, travers)
        bm = L.boite(1, 1, 1, chanfrein=ch)
        for vv in bm.verts:
            vv.co = P(vv.co.x * sa, vv.co.y * sb, vv.co.z * sc) + Vector(centre)
        return bm
    cb = (lo[autres[0]] + hi[autres[0]]) / 2
    mx = []
    a0, a1 = lo[ax], hi[ax]
    if PHASE == 1:                                        # gros marteau de fonte brute, gravé de runes gnomes
        mx.append((tube_plat([P(a0 + 0.05, 0, 0), P(a1 - 0.1, 0, 0)], [0.055, 0.06], [0.055, 0.06], P(0, 1, 0), n=8), C(1, 2, 0.45)))
        mx.append((tube_plat([P(a0 + 0.1, 0, 0), P(a0 + 0.55, 0, 0)], [0.068, 0.068], [0.068, 0.068], P(0, 1, 0), n=8), C(5, 2, 0.5)))   # cuir
        mx.append((bloc(0.09, 0.15, 0.15, P(a0 + 0.04, 0, 0), 0.02), C(6, 2, 0.5)))                                        # talon de fonte
        hc = a1 + 0.05                                    # tête : gros bloc de fonte, faces de frappe élargies
        mx.append((bloc(0.5, 1.05, 0.5, P(hc, cb, 0), 0.06), C(6, 2, 0.45)))
        for d in (-0.47, 0.47):
            mx.append((bloc(0.58, 0.12, 0.58, P(hc, cb + d, 0), 0.04), C(6, 2, 0.6)))
        mx.append((bloc(0.2, 0.3, 0.2, P(a1 - 0.25, 0, 0), 0.03), C(6, 2, 0.55)))                  # douille
        for s in (-1, 1):                                 # runes gnomes gravées (traits sombres creusés) dans un cartouche
            f_ = s * 0.252
            for (u0, v0, u1, v1) in ((-0.18, -0.3, 0.18, -0.3), (-0.18, 0.3, 0.18, 0.3), (-0.18, -0.3, -0.18, 0.3), (0.18, -0.3, 0.18, 0.3),
                                     (-0.1, -0.2, 0.1, -0.12), (0.1, -0.12, -0.1, -0.04), (-0.1, 0.02, 0.1, 0.02), (0, 0.02, 0, 0.2),
                                     (-0.08, 0.12, 0, 0.2), (0.08, 0.12, 0, 0.2), (-0.12, 0.24, 0.12, 0.24)):
                pa, pb_ = P(hc + u0, cb + v0, f_), P(hc + u1, cb + v1, f_)
                mx.append((tube_plat([pa, pb_], [0.014, 0.014], [0.014, 0.014], P(0, 0, 1), n=4), C(6, 2, 0.95)))
    elif PHASE == 3:                                      # grande épée de chef : lame d'acier à gouttière, garde et pommeau d'or
        sg = 1.0 if a1 > -a0 else -1.0                    # sens de la lame depuis la main (le modèle du pack a la poignée au pivot)
        L_ = max(a1, -a0)
        def Q(u, w, e):                                   # (le long de la lame depuis la main, largeur, épaisseur)
            return P(sg * u, w, e)
        ac, acs, cuir, orr = C(6, 2, 0.12), C(6, 2, 0.6), C(5, 2, 0.5), C(3, 0, 0.3)
        pied, pointe = 0.2, L_
        # lame : section aplatie, s'affine vers la pointe
        mx.append((tube_plat([Q(pied, 0, 0), Q(pied + (pointe - pied) * 0.55, 0, 0), Q(pointe - 0.22, 0, 0), Q(pointe, 0, 0)],
                             [0.1, 0.092, 0.075, 0.004], [0.034, 0.03, 0.026, 0.004], P(0, 1, 0), n=8), ac))
        for e_ in (-1, 1):                                # gouttière sombre sur les deux faces
            mx.append((tube_plat([Q(pied + 0.06, 0, e_ * 0.031), Q(pointe - 0.35, 0, e_ * 0.025)], [0.022, 0.016], [0.005, 0.005], P(0, 1, 0), n=4), acs))
        mx.append((bloc(0.1, 0.17, 0.05, Q(pied + 0.02, 0, 0), 0.01), orr))                       # talon de lame doré
        mx.append((boule(0.03, Q(pied + 0.02, 0, 0), (1, 1, 1.9), 1), C(0, 3, 0.2, "Barbarian")))  # rubis serti
        # garde : barre d'or aux bouts relevés vers la lame, boules aux extrémités
        for s_ in (-1, 1):
            mx.append((tube_plat([Q(0.12, 0, 0), Q(0.12, s_ * 0.2, 0), Q(0.17, s_ * 0.3, 0), Q(0.24, s_ * 0.33, 0)],
                                 [0.035, 0.032, 0.028, 0.024], [0.035, 0.032, 0.028, 0.024], P(0, 0, 1), n=8), orr))
            mx.append((boule(0.04, Q(0.25, s_ * 0.335, 0), (1, 1, 1), 1), orr))
        # poignée de cuir à fil d'or, pommeau
        mx.append((tube_plat([Q(-0.34, 0, 0), Q(0.1, 0, 0)], [0.04, 0.04], [0.04, 0.04], P(0, 1, 0), n=8), cuir))
        for k in range(4):
            mx.append((anneau(0.042, 0.009, Q(-0.28 + 0.1 * k, 0, 0), axe=P(1, 0, 0), n=10, m=4), orr))
        mx.append((boule(0.07, Q(-0.4, 0, 0), (1, 1, 1), 1), orr))
        mx.append((boule(0.032, Q(-0.46, 0, 0), (1, 1, 1), 1), C(0, 3, 0.2, "Barbarian")))
    else:                                                 # fusil de chasse à deux canons sciés, richement orné
        mi = a0 + (a1 - a0) * 0.4                         # (le long, côté, haut)
        fo, la, orr, bo = C(6, 2, 0.35), C(4, 0, 0.35), C(3, 0, 0.3), C(1, 2, 0.4)
        for s in (-0.046, 0.046):                         # canons, bouches évasées, âmes noires
            mx.append((tube_plat([P(mi + 0.1, s, 0.05), P(a1 - 0.04, s, 0.05), P(a1, s, 0.05)], [0.044, 0.044, 0.05], [0.044, 0.044, 0.05], P(0, 0, 1), n=12), fo))
            mx.append((anneau(0.05, 0.012, P(a1, s, 0.05), axe=P(1, 0, 0), n=12, m=4), la))
            mx.append((tube_plat([P(a1 - 0.1, s, 0.05), P(a1 + 0.005, s, 0.05)], [0.03, 0.03], [0.03, 0.03], P(0, 0, 1), n=10), C(6, 2, 0.98)))
        mx.append((bloc(a1 - mi - 0.15, 0.025, 0.03, P((a1 + mi + 0.1) / 2, 0, 0.1), 0.005), fo))          # bande de visée
        mx.append((boule(0.014, P(a1 - 0.03, 0, 0.12), (1, 1, 1), 1), orr))                                # guidon d'or
        for u in (0.35, 0.7):                             # frettes de laiton autour des deux canons
            mx.append((anneau(0.1, 0.014, P(mi + 0.1 + (a1 - mi - 0.1) * u, 0, 0.05), axe=P(1, 0, 0), n=14, m=4, ry=0.055), la))
        mx.append((bloc(0.32, 0.1, 0.07, P(mi + 0.3, 0, -0.01), 0.02), bo))                                 # devant en bois
        mx.append((bloc(0.26, 0.14, 0.17, P(mi, 0, 0.02), 0.03), fo))                                       # bascule
        for s in (-1, 1):                                 # plaques d'or gravées, pierre sertie
            mx.append((bloc(0.2, 0.012, 0.12, P(mi, s * 0.075, 0.02), 0.004), orr))
            for k in range(3):
                mx.append((tube_plat([P(mi - 0.07 + 0.06 * k, s * 0.083, -0.02), P(mi - 0.04 + 0.06 * k, s * 0.083, 0.06)], [0.006, 0.006], [0.006, 0.006], P(0, 1, 0), n=4), C(3, 0, 0.9)))
            mx.append((boule(0.022, P(mi + 0.05, s * 0.085, 0.02), (1, 0.5, 1), 1), C(0, 3, 0.2, "Barbarian")))
            mx.append((tube_plat([P(mi - 0.1, s * 0.03, 0.1), P(mi - 0.13, s * 0.03, 0.16), P(mi - 0.08, s * 0.03, 0.19)],
                                 [0.015, 0.014, 0.018], [0.015, 0.014, 0.018], P(0, 1, 0), n=6), fo))       # chiens
        mx.append((anneau(0.07, 0.012, P(mi - 0.02, 0, -0.1), axe=P(0, 1, 0), n=12, m=4, ry=0.045), la))    # pontet
        for k in (0, 1):
            mx.append((tube_plat([P(mi - 0.03 + 0.03 * k, 0, -0.05), P(mi - 0.04 + 0.03 * k, 0, -0.1)], [0.008, 0.008], [0.008, 0.008], P(0, 1, 0), n=4), orr))
        crosse = [P(mi - 0.12, 0, 0.0), P(mi - 0.25, 0, -0.06), P(a0 + 0.06, 0, -0.14), P(a0, 0, -0.16)]   # crosse sciée en poignée
        mx.append((tube_plat(crosse, [0.055, 0.05, 0.06, 0.065], [0.075, 0.07, 0.1, 0.11], P(0, 1, 0), n=10), bo))
        mx.append((bloc(0.03, 0.135, 0.24, P(a0 - 0.01, 0, -0.16), 0.01), la))                              # plaque de couche
        mx.append((anneau(0.065, 0.012, P(mi - 0.22, 0, -0.05), axe=P(1, -0.0, -0.4), n=12, m=4, ry=0.08), orr))
    tmp = fusion(mx, "tmp_arme")
    if PHASE == 2:                                        # canons vers l'avant (le modèle du pack est tenu à l'envers)
        tmp.data.transform(Matrix.Rotation(math.pi, 4, P(0, 0, 1).normalized()) @ Matrix.Translation(-P(a0 + (a1 - a0) * 0.4 - 0.18, 0, -0.06)))   # poignée dans la main
    vieux = ob.data; ob.data = tmp.data; bpy.data.objects.remove(tmp); bpy.data.meshes.remove(vieux)
    ob.scale = (ECH_MARTEAU,) * 3 if PHASE == 1 else (1.6,) * 3 if PHASE == 3 else (1.3, 1.3, 1.3)
    res = [ob]
    if PHASE == 2:
        g = tube_plat([(0, 0, -0.12), (0, 0, -0.08), (0, 0, 0.04), (0, 0, 0.12), (0, 0, 0.17), (0, 0, 0.2)],
                      [0.0001, 0.1, 0.12, 0.08, 0.03, 0.0001], [0.0001, 0.1, 0.12, 0.08, 0.03, 0.0001], (1, 0, 0), n=10)
        go = objet_uv("Grenade", g, "Barbarian", 5, 3, 0.2); lisse(go)
        go.parent = arm; go.parent_type = 'BONE'; go.parent_bone = "handslot.l"
        go.matrix_parent_inverse = Matrix(); go.location = (0, 0, 0)
        res.append(go)
    for o in res: o.data.materials.clear(); o.data.materials.append(mat)
    return res


def construire_chef():
    """Pile, manteau, manches, sac, couronne, arme : tout est posé sur le squelette déjà mis aux proportions."""
    statues, z_taille, z_bas = empiler()
    if PHASE == 4:                                        # seul : tête un peu plus grosse (elle paraissait petite)
        tete_c = corps_ob.matrix_world.inverted() @ os_monde("head")
        gh_ = corps_ob.vertex_groups["head"].index
        for v in corps_ob.data.vertices:
            if any(g.group == gh_ and g.weight > 0.5 for g in v.groups): v.co = tete_c + (v.co - tete_c) * 1.2
    z_epaule = os_monde("upperarm.l").z
    pieces_, prof = manteau(z_epaule, z_taille, z_bas, statues)
    pieces_ += manches() + sac(prof)
    for o in statues + pieces_:
        if not o.get("mat_propre"):
            o.data.materials.clear(); o.data.materials.append(mat)
        if o.get("garder_poids"): continue
        o.vertex_groups.clear()
        if o.name in POIDS_BRAS:
            f = POIDS_BRAS[o.name]
            for v in o.data.vertices:
                for nom, w in f(o.matrix_world @ v.co): (o.vertex_groups.get(nom) or o.vertex_groups.new(name=nom)).add([v.index], w, 'REPLACE')
        elif o.get("os") == "manteau":
            for v in o.data.vertices:
                for nom, w in POIDS_MANTEAU(o.matrix_world @ v.co):
                    if w > 0.001: (o.vertex_groups.get(nom) or o.vertex_groups.new(name=nom)).add([v.index], w, 'REPLACE')
        else:
            o.vertex_groups.new(name=o.get("os", "chest")).add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o in statues + pieces_: o.select_set(True)
    corps_ob.select_set(True); bpy.context.view_layer.objects.active = corps_ob
    bpy.ops.object.join()
    for g in list(corps_ob.vertex_groups):
        if g.name.startswith("_"): corps_ob.vertex_groups.remove(g)
    return arme_chef() + couronne()


def os_poids(o):
    """Os d'une pièce soudée (rigide)."""
    return o.get("os", "chest")


def souder_pieces(obs, cible):
    """Soude des pièces rigides (chacune sur son os o["os"]) au maillage `cible`."""
    for o in obs:
        if not o.get("mat_propre"):
            o.data.materials.clear(); o.data.materials.append(mat)
        o.vertex_groups.clear()
        o.vertex_groups.new(name=os_poids(o)).add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    cible.select_set(True); bpy.context.view_layer.objects.active = cible
    bpy.ops.object.join()


def face_avant(z, demi=0.12):
    """Point le plus en avant (y minimal) du corps à la hauteur z, près de l'axe."""
    gh = corps_ob.vertex_groups["head"].index
    pts = [corps_ob.matrix_world @ v.co for v in corps_ob.data.vertices if not any(g.group == gh and g.weight > 0.5 for g in v.groups)]
    s = [p for p in pts if abs(p.z - z) < 0.04 and abs(p.x) < demi]
    return min(s, key=lambda p: p.y) if s else Vector((0, -0.2, z))


def epaisseur_os(nom, t=0.5):
    """Rayon du membre autour de l'os `nom` (au repos), à la fraction t de sa longueur."""
    a, b = os_monde(nom), os_monde(nom, "tail")
    c = a.lerp(b, t); d = (b - a).normalized()
    pts = [corps_ob.matrix_world @ v.co for v in corps_ob.data.vertices]
    r = [((p - c) - d * (p - c).dot(d)).length for p in pts if abs((p - c).dot(d)) < 0.03 and (p - c).length < 0.35]
    return (max(r) if r else 0.08), c, d


def chaine(points, maillon=0.035, couleur=None, os_="chest"):
    """Chaîne d'or : maillons alternés le long de `points`."""
    out = []
    pts = [Vector(p) for p in points]
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        n = max(1, int((b - a).length / (maillon * 1.6)))
        for k in range(n):
            c = a.lerp(b, (k + 0.5) / n)
            d = (b - a).normalized()
            ax = d.cross(Vector((0, 0, 1))) if k % 2 else Vector((0, 0, 1)).cross(d).cross(d)
            if ax.length < 1e-3: ax = Vector((1, 0, 0))
            out.append(piece("Maillon", anneau(maillon, maillon * 0.3, c, axe=ax, n=8, m=4, ry=maillon * 0.65), couleur or C(3, 0, 0.3), os_))
    return out


def richesses():
    """Signes ostentatoires de richesse, propres à chaque chef (au repos, sur ses os) : chaînes et médaillons d'or,
    bracelets, bagues, épaulettes, médailles, ceinture à boucle sertie."""
    out = []
    zc = os_monde("head").z - 0.05                         # base du cou
    av = face_avant(zc - 0.32)
    # chaîne autour du cou, qui pend en V sur la poitrine, et son médaillon
    nc = os_monde("head")
    tour = [(0.27 * math.sin(a), nc.y + 0.22 * math.cos(a), zc + 0.02) for a in np.linspace(2.3, -2.3, 15)]
    devant = [tour[-1], (-0.12, av.y - 0.01, zc - 0.2), (0, av.y - 0.03, zc - 0.32), (0.12, av.y - 0.01, zc - 0.2), tour[0]]
    out += chaine(tour + devant[1:], 0.035 if PHASE != 1 else 0.045)
    med = Vector((0, av.y - 0.05, zc - 0.4))
    r_med = {1: 0.13, 2: 0.09, 3: 0.08, 4: 0.1}[PHASE]
    out.append(piece("Medaillon", tube_plat([med + Vector((0, 0.02, 0)), med - Vector((0, 0.02, 0))], [r_med, r_med], [r_med, r_med], (1, 0, 0), n=16), C(3, 0, 0.3)))
    out.append(piece("Medaillon", anneau(r_med, 0.018, med - Vector((0, 0.022, 0)), axe=(0, 1, 0), n=16, m=4), C(4, 0, 0.3)))
    gemme = {1: C(0, 3, 0.2, "Barbarian"), 2: C(5, 1, 0.3), 3: C(2, 1, 0.3), 4: C(4, 3, 0.3, "Barbarian")}[PHASE]
    out.append(piece("Gemme", boule(r_med * 0.5, med - Vector((0, 0.03, 0)), (1, 0.6, 1), 1), gemme))
    # bracelets d'or (bras), bagues (mains)
    for s in ("l", "r"):
        for nom_os, t in (("lowerarm." + s, 0.75),) + ((("upperarm." + s, 0.55),) if PHASE in (1, 4) else ()):
            r, c, d = epaisseur_os(nom_os, t)
            for k in range(2 if PHASE == 1 else 1):
                out.append(piece("Bracelet", anneau(r + 0.012, 0.022, c + d * 0.05 * k, axe=d, n=14, m=5), C(3, 0, 0.3), nom_os))
        h = os_monde("hand." + s, "tail")
        for k in range(3 if PHASE in (2, 4) else 1):
            out.append(piece("Bague", boule(0.03, h + Vector((0, -0.02, 0.02 - 0.03 * k)), (1, 1, 1), 1),
                             (C(0, 3, 0.2, "Barbarian"), C(5, 1, 0.3), C(4, 3, 0.3, "Barbarian"))[k % 3], "hand." + s))
    # boucle de ceinture énorme, sertie
    zb = os_monde("spine").z + 0.02
    fb = face_avant(zb, 0.15)
    out.append(piece("BoucleCeinture", L_boite(0.2, 0.04, 0.15, fb + Vector((0, -0.02, 0)), 0, (0, 0, 1)), C(3, 0, 0.3), "spine"))
    out.append(piece("Gemme", boule(0.035, fb + Vector((0, -0.05, 0)), (1, 0.6, 1), 1), gemme, "spine"))
    if PHASE == 3:                                    # épaulettes à franges et rangée de médailles
        for s in ("l", "r"):
            e = os_monde("upperarm." + s)
            sg = 1 if s == "l" else -1
            out.append(piece("Epaulette", tube_plat([e + Vector((0, 0, 0.09)), e + Vector((0, 0, 0.13))], [0.13, 0.11], [0.11, 0.09], (1, 0, 0), n=12), C(3, 0, 0.3), "chest"))
            for k in range(7):
                q = -math.pi / 2 + math.pi * k / 6
                f0 = e + Vector((sg * 0.12 * math.cos(q) * 0 + sg * 0.1, 0.11 * math.sin(q), 0.08))
                out.append(piece("Frange", tube_plat([f0, f0 + Vector((sg * 0.03, 0, -0.09))], [0.012, 0.012], [0.012, 0.012], (0, 1, 0), n=4), C(3, 0, 0.35), "chest"))
        for k in range(3):
            p = face_avant(zc - 0.25, 0.3)
            p = Vector((0.12 + 0.07 * k, p.y - 0.02, zc - 0.25))
            out.append(piece("Ruban", L_boite(0.05, 0.02, 0.06, p + Vector((0, 0, 0.05)), 0, (0, 0, 1)), (C(0, 1, 0.3), C(5, 1, 0.3), C(2, 1, 0.3))[k], "chest"))
            out.append(piece("Medaille", tube_plat([p + Vector((0, 0.01, 0)), p - Vector((0, 0.01, 0))], [0.03, 0.03], [0.03, 0.03], (1, 0, 0), n=10), C(3, 0, 0.3), "chest"))
    if PHASE == 4:                                    # rangs de perles en plus de la chaîne
        for k, dz in enumerate((0.1, 0.2)):
            pts = [Vector((0.22 * math.sin(a), av.y + 0.1 - 0.06 * math.cos(a) + 0.12 * (1 - math.cos(a)), zc - dz - 0.12 * math.cos(a)))
                   for a in np.linspace(-1.2, 1.2, 14)]
            for p in pts: out.append(piece("Perle", boule(0.022, p, sub=1), C(7, 2, 0.15)))
    if PHASE == 2:                                    # bandoulière de grenades empoisonnées, de l'épaule gauche à la hanche droite
        epl = os_monde("upperarm.l")
        bande = [Vector((epl.x * 0.7, epl.y + 0.12, epl.z + 0.08)), Vector((epl.x * 0.75, face_avant(epl.z - 0.05, 0.35).y - 0.03, epl.z - 0.05))]
        for k in range(1, 6):
            t = k / 5
            z = epl.z - 0.05 - 0.3 * t                # en haut de la poitrine (le bas est caché par la tête du dessous)
            x = epl.x * 0.75 * (1 - 2 * t)
            bande.append(Vector((x, face_avant(z, 0.4).y - 0.03, z)))
        out.append(piece("Bandouliere", tube_plat(bande, [0.045] * len(bande), [0.015] * len(bande), (0, 1, 0), n=6), C(5, 2, 0.5), "chest"))
        for k in range(1, 6):
            p = bande[1].lerp(bande[-1], (k - 0.5) / 5) + Vector((0, -0.1, 0))
            out.append(piece("Grenade", boule(0.095, p, (1, 0.9, 1.1), 1), C(0, 1, 0.15, "Mage")))
            out.append(piece("Bouchon", tube_plat([p + Vector((0, 0, 0.08)), p + Vector((0, 0, 0.14))], [0.032, 0.028], [0.032, 0.028], (1, 0, 0), n=6), C(1, 2, 0.4)))
            out.append(piece("Bague", anneau(0.036, 0.01, p + Vector((0, 0, 0.085)), axe=(0, 0, 1), n=8, m=4), C(4, 0, 0.35)))
            out.append(piece("Crane", boule(0.035, p + Vector((0, -0.088, 0.0)), (1, 0.5, 1), 1), C(1, 3, 0.2, "Barbarian")))
    if PHASE == 2:                                    # broche sertie au col et chaîne de montre
        out.append(piece("Broche", tube_plat([face_avant(zc - 0.1) + Vector((0.1, 0.01, 0)), face_avant(zc - 0.1) + Vector((0.1, -0.03, 0))],
                                             [0.05, 0.05], [0.05, 0.05], (1, 0, 0), n=10), C(3, 0, 0.3)))
        out.append(piece("Gemme", boule(0.03, face_avant(zc - 0.1) + Vector((0.1, -0.05, 0)), (1, 0.6, 1), 1), C(5, 1, 0.3)))
    return out


def texture_manteau(Larc, Hh, Hcorps, bas):
    """Texture du manteau : velours rouge damassé (treillis de losanges, points d'or), dans le dos un grand médaillon
    brodé (couronne et étoile d'or), deux galons d'or en chevrons, bande brodée au-dessus de l'ourlet (dents de loup,
    losanges). u : le tour du manteau (dos au milieu), v : la hauteur (0 en bas)."""
    W = 1024
    H = int(min(2048, max(1024, round(1024 * Hh / max(Hcorps, 0.5) / 256) * 256)))   # même finesse avec la traîne
    u = (np.arange(W) + 0.5) / W; v = (np.arange(H) + 0.5) / H
    X, Y = np.meshgrid((u - 0.5) * Larc, v * Hh)           # en unités du modèle
    Yb = Y - np.interp(u, np.linspace(0, 1, len(bas)), bas)[None, :]   # hauteur au-dessus du bas de la colonne
    rouge = np.array(ROUGE_CHEF[0]); fonce = np.array(ROUGE_CHEF[1]) * 1.6 + 0.04
    orc, orf = np.array(OR[0]), np.array(OR[1])
    img = np.ones((H, W, 3)) * rouge
    def peindre(masque, coul):
        img[masque] = coul
    # damas : treillis de losanges sombres et points d'or aux nœuds
    p = 0.34
    a_ = np.abs(((X + Y) / p) % 1 - 0.5); b_ = np.abs(((X - Y) / p) % 1 - 0.5)
    peindre((np.minimum(a_, b_) < 0.035), rouge * 0.78)
    nx, ny = (X / p * 2) % 1 - 0.5, (Y / p * 2) % 1 - 0.5
    peindre((np.hypot(nx, ny) < 0.09) & (((np.floor(X / p * 2) + np.floor(Y / p * 2)) % 2) == 0), orc * 0.85)
    # galons en chevrons de chaque côté du dos
    for xg in (-0.62, 0.62):
        bande = np.abs(X - xg) < 0.09
        peindre(bande, fonce)
        chev = np.abs(((Y + np.abs(X - xg) * 1.2) / 0.16) % 1 - 0.5) < 0.18
        peindre(bande & chev & (np.abs(X - xg) < 0.075), orc)
        peindre(np.abs(np.abs(X - xg) - 0.09) < 0.012, orf)
    # bande brodée au-dessus de l'ourlet
    y0, y1 = 0.12, 0.5
    peindre((Yb > y0) & (Yb < y1), fonce)
    peindre((np.abs(Yb - y0) < 0.018) | (np.abs(Yb - y1) < 0.018), orc)
    lp = 0.22
    fx = (X / lp) % 1
    dent = (Yb > y0 + 0.03) & (Yb < y0 + 0.03 + 0.2 * (1 - np.abs(fx - 0.5) * 2))
    peindre(dent & (Yb < y1 - 0.1), orc)
    los = (np.abs(fx - 0.5) * lp + np.abs(Yb - (y1 - 0.08))) < 0.05
    peindre(los, orc)
    # bordures d'or peintes le long de l'ouverture (plus de revers rapportés qui traversent)
    bordx = np.abs(X) > Larc / 2 - 0.09
    peindre(bordx, orc); peindre(bordx & (np.abs(np.abs(X) - (Larc / 2 - 0.05)) < 0.012), orf)
    # médaillon du dos
    cy_m = Hh - Hcorps * 0.58                               # médaillon à la même place sur le dos
    R = np.hypot(X, Y - cy_m)
    peindre(R < 0.5, orf); peindre(R < 0.47, orc); peindre(R < 0.42, fonce)
    peindre((np.abs(R - 0.36) < 0.012), orc)
    def dans_poly(poly):
        m = np.zeros(X.shape, bool)
        n = len(poly)
        for i in range(n):
            (x1, y1_), (x2, y2) = poly[i], poly[(i + 1) % n]
            c = ((y1_ > Y) != (y2 > Y)) & (X < (x2 - x1) * (Y - y1_) / (y2 - y1_ + 1e-9) + x1)
            m ^= c
        return m
    s = 0.95
    couronne_ = [(-0.2 * s, -0.12 * s), (0.2 * s, -0.12 * s), (0.24 * s, 0.1 * s), (0.11 * s, -0.01 * s), (0, 0.14 * s), (-0.11 * s, -0.01 * s), (-0.24 * s, 0.1 * s)]
    peindre(dans_poly([(x, y + cy_m - 0.06) for x, y in couronne_]), orc)
    peindre(dans_poly([(x, y + cy_m + 0.2) for x, y in etoile2d(0.11, 0.045)]), orc)
    for k in range(3):                                     # pierres de la couronne brodée
        peindre(np.hypot(X - (k - 1) * 0.12, Y - (cy_m - 0.13)) < 0.025, np.array((0.75, 0.1, 0.12)))
    im = bpy.data.images.new("Chef_Manteau", W, H, alpha=True)
    px = np.ones((H, W, 4), np.float32); px[..., :3] = np.clip(img, 0, 1)
    im.pixels = px.ravel()
    chemin = os.path.dirname(ATLAS) + "/Chef_Manteau_%d.png" % PHASE if any(a.endswith(".fbx") for a in args) else \
        os.path.join(os.environ.get("TEMP", ICI), "chef_manteau_apercu.png")
    im.filepath_raw = chemin; im.file_format = 'PNG'; im.save()
    m = bpy.data.materials.new("Manteau"); m.use_nodes = True
    tx = m.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = im
    m.node_tree.links.new(tx.outputs[0], m.node_tree.nodes["Principled BSDF"].inputs[0])
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    return m


def anims_chef(arm, clips):
    """Attente des chefs 2 à 4 : arme tenue devant, bras hors du manteau (au lieu de pendre dedans), léger souffle."""
    bras = {
        1: [("dir", "upperarm.r", (-0.85, -0.2, -0.45)), ("dir", "lowerarm.r", (-0.35, -0.85, 0.4)), ("rot", "wrist.r", (0, 1, 0), -40),
            ("dir", "upperarm.l", (0.6, -0.45, -0.3)), ("dir", "lowerarm.l", (0.2, -0.9, 0.2))],
        2: [("dir", "upperarm.r", (-0.45, -0.7, -0.35)), ("dir", "lowerarm.r", (-0.1, -1, 0.45)),
            ("dir", "upperarm.l", (0.6, -0.45, -0.25)), ("dir", "lowerarm.l", (0.3, -0.55, 0.6))],
        3: [("dir", "upperarm.r", (-0.9, -0.1, -0.45)), ("dir", "lowerarm.r", (-0.6, -0.7, 0.3)), ("rot", "wrist.r", (0, 1, 0), -65),
            ("dir", "upperarm.l", (0.55, -0.45, -0.3)), ("dir", "lowerarm.l", (0.15, -0.9, 0.15))],
        4: [("dir", "upperarm.r", (-0.9, -0.2, -0.4)), ("dir", "lowerarm.r", (-0.45, -0.75, 0.45)), ("rot", "wrist.r", (0, 1, 0), -40),
            ("dir", "upperarm.l", (0.55, -0.5, -0.35)), ("dir", "lowerarm.l", (0.15, -0.9, 0.3))],
    }.get(PHASE)
    if not bras: return
    idle = clips["Attente"]
    f0 = idle.frame_range[0]
    souffle = lambda d: [("rot", "chest", (1, 0, 0), d)]
    clips["Attente"] = clip_main(arm, "Attente_", [(0, idle, f0, bras + souffle(0)), (20, idle, f0, bras + souffle(3)),
                                                  (40, idle, f0, bras + souffle(0))])
    bpy.data.actions.remove(idle)
    clips["Attente"].name = "Attente"


def anims_marteau(arm, clips):
    """Chef au marteau : la pile entière se balance et plonge, le marteau frappe vraiment le sol (z = 0)."""
    X, Z = (1, 0, 0), (0, 0, 1)
    att = clips["Attente"]; a0 = att.frame_range[0]
    pose = lambda f: (f, att, a0)
    # bras du marteau tenu à deux mains : d = direction des bras (monde), p = rotation du poignet (le marteau suit)
    def deux_mains(d, p=0.0, ecart=0.25):
        dx, dy, dz = d
        return [("dir", "upperarm.r", (dx - ecart, dy, dz)), ("dir", "lowerarm.r", (dx, dy, dz)), ("rot", "wrist.r", X, p),
                ("dir", "upperarm.l", (dx + ecart * 1.6, dy, dz)), ("dir", "lowerarm.l", (dx - ecart * 0.4, dy, dz))]
    def pile(av=0.0, cote=0.0, buste=0.0, tour=0.0, dz=0.0, dos=None):
        dos = av * DOS if dos is None else dos
        return (accroupi(-dz) if dz < 0 else [("bas", "hips", dz)] if dz else []) + [("rot", "Pile", X, av), ("rot", "Pile", Z, cote), ("rot", "spine", X, dos),
                                                        ("rot", "chest", X, buste), ("rot", "chest", Z, tour)]
    tete = lambda d: [("rot", "head", X, d)]
    # porteur accroupi : le bassin descend de d, genoux en avant, pieds qui restent au sol
    jl = {c: (os_monde("upperleg." + c), os_monde("lowerleg." + c), os_monde("foot." + c)) for c in "lr"}
    def accroupi(d):
        ops = [("bas", "hips", -d)]
        for c, sx in (("l", 1), ("r", -1)):
            h_, k_, p_ = jl[c]
            a, b = (k_ - h_).length, (p_ - k_).length
            cc = max(abs(b - a) + 0.01, min(a + b - 0.01, (h_.z - p_.z) - d))
            al = math.acos(max(-1, min(1, (a * a + cc * cc - b * b) / (2 * a * cc))))
            ops += [("dir", "upperleg." + c, (0.12 * sx, -math.sin(al), -math.cos(al))),
                    ("dir", "lowerleg." + c, (0.05 * sx, a * math.sin(al), -(cc - a * math.cos(al))))]
        return ops
    repos = clips["Attente"]
    # --- attente : toute la pile respire et oscille, le marteau rebondit sur l'épaule
    tenu = [("dir", "upperarm.r", (-0.85, -0.2, -0.45)), ("dir", "lowerarm.r", (-0.35, -0.85, 0.4)), ("rot", "wrist.r", (0, 1, 0), -40),
            ("dir", "upperarm.l", (0.6, -0.45, -0.3)), ("dir", "lowerarm.l", (0.2, -0.9, 0.2))]
    cles = []
    for f, av, co, b, t in ((0, 0, 1.5, 0, 0), (12, 1.2, 0, 3, -3), (24, 0, -1.5, 1, 0), (36, 1.2, 0, 3, 3), (48, 0, 1.5, 0, 0)):
        cles.append((f, att, a0, pile(av, co, b, t) + tenu + tete(-b)))
    clips["Attente"] = clip_main(arm, "AttenteM", cles)
    # --- marche : jambes du pack, la pile tangue d'un pied sur l'autre et plonge à chaque pas
    mar = clips["Marche"]; m0, m1 = mar.frame_range
    cles = []
    for i, (s, dz) in enumerate(((1, -0.06), (0, 0.04), (-1, -0.06), (0, 0.04), (1, -0.06))):
        cles.append((round((m1 - m0) * i / 4), mar, m0 + (m1 - m0) * i / 4,
                     pile(4 + (1 if s == 0 else 0), -4 * s, 2, 6 * s, dz) + tenu + tete(3 * s)))
    clips["Marche"] = clip_main(arm, "MarcheM", cles)
    # --- onde : le marteau monte haut derrière la tête, puis toute la tour s'abat et frappe le sol devant (impact image 22)
    haut_ = deux_mains((0, 0.45, 0.9), -30)
    impact = deux_mains((0, -BRAS_Y, -(1 - BRAS_Y ** 2) ** 0.5), POIGNET_ONDE)
    clips["Onde"] = clip_main(arm, "OndeM", [
        pose(0) + (pile() + tenu,),
        pose(9) + (pile(-3, 0, -14, 0, 0.03, -6) + deux_mains((0, 0.2, 1), -10) + tete(-8),),
        pose(17) + (pile(-5, 0, -24, 0, 0.06, -10) + haut_ + tete(-14),),
        pose(22) + (pile(PENCHE_ONDE, 0, 18, 0, -ACCROUPI) + deux_mains((0, -BRAS_Y, -(1 - BRAS_Y ** 2) ** 0.5), POIGNET_ONDE) + tete(10),),
        pose(26) + (pile(PENCHE_ONDE, 0, 15, 0, -ACCROUPI) + impact + tete(6),),
        pose(40) + (pile(PENCHE_ONDE, 0, 13, 0, -ACCROUPI) + impact + tete(4),),
        pose(56) + (pile() + tenu,)], sec=(17,))
    # --- balayage : élan à droite (dos tourné), le marteau rase le sol devant en arc vers la gauche (impact image 17)
    clips["Balayage"] = clip_main(arm, "BalayageM", [
        pose(0) + (pile() + tenu,),
        pose(10) + (pile(6, -10, 4, -45, -ACC_BAL * 0.3) + deux_mains((-0.85, 0.45, -0.25), -20) + tete(0),),
        pose(14) + (pile(14, -6, 8, -30, -ACC_BAL * 0.7) + deux_mains((-0.8, -0.3, -0.5), POIGNET_BAL) + tete(4),),
        pose(17) + (pile(PENCHE_BAL, 0, 10, 0, -ACC_BAL) + deux_mains((0, -0.75, -0.66), POIGNET_BAL) + tete(6),),
        pose(20) + (pile(PENCHE_BAL - 4, 6, 8, 35, -ACC_BAL * 0.8) + deux_mains((0.85, -0.35, -0.4), POIGNET_BAL) + tete(4),),
        pose(30) + (pile(10, 8, 6, 45, -ACC_BAL * 0.4) + deux_mains((0.75, 0.3, -0.55), -10) + tete(2),),
        pose(48) + (pile() + tenu,)], sec=(14,))
    # --- saut : accroupi, bond (bassin monté), marteau au-dessus de la tête, chute et frappe au sol (impact image 32)
    clips["Saut"] = clip_main(arm, "SautM", [
        pose(0) + (pile() + tenu,),
        pose(9) + (pile(8, 0, 6, 0, -0.3) + deux_mains((0, 0.3, -0.9), 10) + tete(6),),
        pose(13) + (pile(-4, 0, -6, 0, 1.2) + deux_mains((0, 0.1, 1), -10) + tete(-6),),
        pose(21) + (pile(-10, 0, -16, 0, 2.2) + haut_ + tete(-12),),
        pose(28) + (pile(5, 0, 0, 0, 1.0) + deux_mains((0, 0.1, 1), -20) + tete(0),),
        pose(32) + (pile(PENCHE_ONDE, 0, 18, 0, -ACCROUPI) + deux_mains((0, -BRAS_Y, -(1 - BRAS_Y ** 2) ** 0.5), POIGNET_ONDE) + tete(10),),
        pose(36) + (pile(PENCHE_ONDE, 0, 15, 0, -ACCROUPI) + impact + tete(6),),
        pose(48) + (pile(PENCHE_ONDE, 0, 13, 0, -ACCROUPI) + impact + tete(4),),
        pose(62) + (pile() + tenu,)], sec=(13, 28))
    for n in ("Attente", "Marche", "Onde", "Balayage", "Saut"):
        clips[n].name = n


ECH_MARTEAU = float(os.environ.get("ECH_MARTEAU", 2.5))
ACCROUPI = float(os.environ.get("ACCROUPI", 0.72))
BRAS_Y = float(os.environ.get("BRAS_Y", 0.7))
ACC_BAL = float(os.environ.get("ACC_BAL", 0.22))
PENCHE_ONDE, POIGNET_ONDE, PENCHE_BAL, POIGNET_BAL = (float(os.environ.get(k, d)) for k, d in
    (("PENCHE_ONDE", 15), ("POIGNET_ONDE", 0), ("PENCHE_BAL", 22), ("POIGNET_BAL", 5)))
DOS = float(os.environ.get("DOS", 1.5))         # le chef du haut se plie en plus de la pile (part de la bascule de la pile)


def outils_pile(arm):
    """Opérations de pose communes aux chefs : pile(...) penche / tourne toute la pile et accroupit le porteur
    (pieds au sol), tete(d) hoche la tête, bras(cote, haut, bas, poignet) oriente un bras (directions monde)."""
    X, Z = (1, 0, 0), (0, 0, 1)
    jl = {c: (os_monde("upperleg." + c), os_monde("lowerleg." + c), os_monde("foot." + c)) for c in "lr"}

    def accroupi(d):
        ops = [("bas", "hips", -d)]
        for c, sx in (("l", 1), ("r", -1)):
            h_, k_, p_ = jl[c]
            a, b = (k_ - h_).length, (p_ - k_).length
            cc = max(abs(b - a) + 0.01, min(a + b - 0.01, (h_.z - p_.z) - d))
            al = math.acos(max(-1, min(1, (a * a + cc * cc - b * b) / (2 * a * cc))))
            ops += [("dir", "upperleg." + c, (0.12 * sx, -math.sin(al), -math.cos(al))),
                    ("dir", "lowerleg." + c, (0.05 * sx, a * math.sin(al), -(cc - a * math.cos(al))))]
        return ops

    def pile(av=0.0, cote=0.0, buste=0.0, tour=0.0, dz=0.0, dos=None):
        dos = av * 0.8 if dos is None else dos
        if "Pile" not in arm.pose.bones:             # dernier chef seul : c'est son buste qui se penche
            dos, av, cote = dos + av, 0, 0
        socle = [("rot", "Pile", X, av), ("rot", "Pile", Z, cote)] if "Pile" in arm.pose.bones else []
        return ((accroupi(-dz) if dz < 0 else [("bas", "hips", dz)] if dz else [])
                + socle + [("rot", "spine", X, dos), ("rot", "chest", X, buste),
                   ("rot", "chest", Z, tour)])

    def bras(c, haut, bas, poignet=None):
        ops = [("dir", "upperarm." + c, haut), ("dir", "lowerarm." + c, bas)]
        if poignet: ops.append(("rot", "wrist." + c, poignet[0], poignet[1]))
        return ops
    return pile, (lambda d: [("rot", "head", X, d)]), bras


def anims_trone(arm, clips):
    """Chef 1, début du combat (Roman, 16/12) : la pile est assise sur le trône de livres de la bibliothèque, le chef
    du haut lit un livre (à l'envers ; le livre est tenu par le jeu entre ses mains). « Trone » (boucle) puis
    « Lever » : il jette le livre, bondit du trône et se reçoit, marteau en main (le jeu fait apparaître le marteau
    et déplace le boss du trône au sol pendant le bond, images 16 à 32)."""
    pile, tete, bras = outils_pile(arm)
    X, Z = (1, 0, 0), (0, 0, 1)
    att = clips["Attente"]; a0 = att.frame_range[0]
    jl = {c: (os_monde("upperleg." + c), os_monde("lowerleg." + c), os_monde("foot." + c)) for c in "lr"}
    h_, k_, p_ = jl["l"]
    b = (p_ - k_).length
    d = h_.z - (p_.z + b)                          # le bassin descend jusqu'à la hauteur des genoux
    print("ASSIS bassin debout", round(h_.z, 3), "assis", round(h_.z - d, 3), "(avant échelle)")
    assis = [("bas", "hips", -d)]
    for c, sx in (("l", 1), ("r", -1)):           # cuisses à l'horizontale, jambes qui pendent un peu en avant
        assis += [("dir", "upperleg." + c, (0.18 * sx, -1, -0.06)), ("dir", "lowerleg." + c, (0.06 * sx, -0.25, -1))]
    lire = bras("r", (-0.35, -0.55, -0.75), (0.45, -0.85, 0.3)) + bras("l", (0.35, -0.55, -0.75), (-0.45, -0.85, 0.3))
    tenu = [("dir", "upperarm.r", (-0.85, -0.2, -0.45)), ("dir", "lowerarm.r", (-0.35, -0.85, 0.4)), ("rot", "wrist.r", (0, 1, 0), -40),
            ("dir", "upperarm.l", (0.6, -0.45, -0.3)), ("dir", "lowerarm.l", (0.2, -0.9, 0.2))]
    pose = lambda f: (f, att, a0)
    # --- assis : affalé en arrière, il penche la tête d'un côté puis de l'autre (il ne comprend pas le livre)
    cles = []
    for f, co, t, hoche in ((0, 0, -6, 14), (30, 2, 6, 18), (60, 0, -6, 14), (90, -2, 6, 20), (120, 0, -6, 14)):
        cles.append(pose(f) + (assis + pile(-6, co, 2, 0) + lire + tete(hoche) + [("rot", "head", (0, 1, 0), t)],))
    clips["Trone"] = clip_main(arm, "TroneT", cles)   # (« Assis » est déjà la pose des chefs portés)
    # --- lever : sursaut (livre jeté), penché en avant, bond, réception accroupie, debout marteau en main
    clips["Lever"] = clip_main(arm, "LeverT", [
        pose(0) + (assis + pile(-6, 0, 2, 0) + lire + tete(14),),
        pose(6) + (assis + pile(-10, 0, -8, 0) + bras("r", (-0.6, 0.2, 0.75), (-0.5, 0.3, 0.8)) + bras("l", (0.6, 0.2, 0.75), (0.5, 0.3, 0.8)) + tete(-12),),
        pose(16) + (assis + pile(14, 0, 10, 0) + bras("r", (-0.5, 0.3, -0.8), (-0.3, 0.5, -0.8)) + bras("l", (0.5, 0.3, -0.8), (0.3, 0.5, -0.8)) + tete(4),),
        pose(24) + (pile(-4, 0, -6, 0, 0.5) + bras("r", (-0.7, 0.1, 0.7), (-0.4, -0.2, 0.9)) + bras("l", (0.7, 0.1, 0.7), (0.4, -0.2, 0.9)) + tete(-6),),
        pose(32) + (pile(10, 0, 8, 0, -0.45) + tenu + tete(8),),
        pose(46) + (pile() + tenu,)], sec=(6, 24))
    for n in ("Trone", "Lever"): clips[n].name = n


POIGNET_F = float(os.environ.get("POIGNET_F", -10))
POIGNET_B = float(os.environ.get("POIGNET_B", 60))


def anims_dyn(arm, clips):
    """Chefs 2 à 4 : toutes les animations de combat faites à la main, la pile entière vit (tangage, élan, recul)."""
    pile, tete, bras = outils_pile(arm)
    X, Y = (1, 0, 0), (0, 1, 0)
    att = clips["Attente"]; a0 = att.frame_range[0]
    neuf = {}

    def clip(nom, cles, sec=()):
        neuf[nom] = clip_main(arm, nom + "_dyn", [(f, att, a0, ops) for f, ops in cles], sec)

    def cycle(nom, base_ops, n=48, amp=1.0):
        """Attente vivante : la pile oscille en huit, le buste respire."""
        clip(nom, [(f, pile(1.2 * amp * s_, 1.5 * amp * c_, 2.5 * amp * (1 + s_), 3 * amp * c_) + base_ops + tete(-2 * s_))
                   for f, s_, c_ in ((0, 0, 1), (n // 4, 1, 0), (n // 2, 0, -1), (3 * n // 4, 1, 0), (n, 0, 1))])

    if PHASE == 2:
        # fusil dans la main droite (canons vers l'avant quand l'avant-bras pointe devant), grenade dans la gauche
        vise = bras("r", (-0.45, -0.75, -0.3), (-0.05, -1, 0.05), (Y, POIGNET_F)) + bras("l", (0.6, -0.4, -0.3), (0.3, -0.6, 0.45))
        cycle("Attente", vise); base_bras = vise
        recul = pile(-7, 0, -12, -6, 0.0) + bras("r", (-0.45, -0.6, 0.1), (-0.1, -0.6, 0.8), (Y, -10)) + bras("l", (0.6, -0.3, -0.2), (0.35, -0.4, 0.5))
        clip("Tir", [(0, pile(2, 0, 2) + vise), (2, recul + tete(-10)), (5, pile(-3, 0, -5, -3) + vise + tete(-4)), (12, pile(2, 0, 2) + vise)], sec=(0,))
        casse = bras("r", (-0.4, -0.5, -0.75), (-0.2, -0.85, -0.45), (Y, -10)) + bras("l", (0.3, -0.7, -0.4), (-0.15, -0.9, 0.2))
        clip("Recharge", [(0, pile() + vise), (6, pile(6, 0, 8, 10, -0.2) + casse + tete(12)), (14, pile(6, 0, 8, 12, -0.2) + casse + tete(14)),
                          (18, pile(-4, 0, -6, -8) + vise + tete(-6)), (26, pile() + vise)], sec=(18,))
        elan = pile(-6, 4, -10, 25, 0.05) + bras("l", (0.55, 0.55, 0.6), (0.4, 0.6, 0.7)) + bras("r", (-0.45, -0.75, -0.3), (-0.05, -1, 0.05), (Y, -10))
        lache = pile(9, -4, 10, -20, -0.25) + bras("l", (0.3, -0.85, 0.35), (0.15, -0.9, 0.4)) + bras("r", (-0.5, -0.6, -0.4), (-0.2, -0.9, 0.1), (Y, -10))
        clip("Grenade", [(0, pile() + vise), (7, elan + tete(-8)), (11, lache + tete(8)), (16, lache), (28, pile() + vise)], sec=(7,))
        clip("Pluie", [(0, pile() + vise), (5, elan), (8, lache), (12, elan), (16, lache), (20, elan), (24, lache), (36, pile() + vise)], sec=(5, 12, 20))
        clip("Bond", [(0, pile(4, 0, 4, 0, -0.35) + vise), (5, pile(-10, 0, -12, 0, 1.0) + recul + tete(-10)),
                      (9, pile(-6, 0, -8, 0, 0.6) + vise), (13, pile(6, 0, 6, 0, -0.4) + vise + tete(6)), (22, pile() + vise)], sec=(0,))
        crosse = bras("r", (-0.4, -0.9, 0.1), (-0.05, -1, 0.2), (Y, 160))
        clip("Crosse", [(0, pile() + vise), (5, pile(-6, 0, -8, -30) + bras("r", (-0.8, 0.3, 0.2), (-0.6, 0.6, 0.3), (Y, 160)) + tete(-6)),
                        (8, pile(14, 0, 16, 25, -0.3) + crosse + tete(10)), (12, pile(12, 0, 14, 20, -0.3) + crosse), (24, pile() + vise)], sec=(5,))
    elif PHASE == 3:
        garde = bras("r", (-0.6, -0.6, -0.4), (-0.25, -0.9, 0.35), (Y, -50)) + bras("l", (0.6, -0.45, -0.3), (0.15, -0.9, 0.15))
        cycle("Attente", garde); base_bras = garde
        g = lambda h, b, p=-50: bras("r", h, b, (Y, p))
        lg = bras("l", (0.6, -0.3, -0.5), (0.4, -0.5, -0.4))
        clip("Coup1", [(0, pile() + garde), (4, pile(-5, 0, -8, -30) + g((-0.7, 0.2, 0.6), (-0.5, 0.3, 0.8)) + lg + tete(-6)),
                       (7, pile(12, 0, 12, 30, -0.3) + g((0.4, -0.8, -0.3), (0.6, -0.6, -0.5)) + lg + tete(8)),
                       (11, pile(10, 0, 10, 32, -0.25) + g((0.5, -0.7, -0.35), (0.7, -0.5, -0.5)) + lg), (20, pile() + garde)], sec=(4,))
        clip("Coup2", [(0, pile(10, 0, 10, 32, -0.25) + g((0.5, -0.7, -0.35), (0.7, -0.5, -0.5)) + lg),
                       (3, pile(6, 0, 6, 40, -0.15) + g((0.8, -0.2, 0.0), (0.9, 0.2, 0.1), -80) + lg),
                       (6, pile(10, 0, 10, -35, -0.3) + g((-0.8, -0.5, 0.0), (-0.9, -0.1, 0.0), -80) + lg + tete(6)),
                       (10, pile(8, 0, 8, -40, -0.25) + g((-0.8, 0.0, -0.1), (-0.8, 0.5, -0.1), -80) + lg), (18, pile() + garde)], sec=(3,))
        haut = pile(-8, 0, -18, 0, 0.05) + bras("r", (-0.2, 0.2, 0.95), (-0.05, 0.6, 0.8), (Y, -50)) + bras("l", (0.3, 0.1, 0.95), (-0.05, 0.5, 0.85))
        frappe = pile(18, 0, 20, 0, -0.45) + bras("r", (-0.25, -0.8, -0.5), (0, -0.8, -0.6), (Y, -50)) + bras("l", (0.35, -0.8, -0.45), (0.05, -0.8, -0.6))
        clip("Coup3", [(0, pile() + garde), (6, haut + tete(-10)), (9, frappe + tete(12)), (16, frappe), (28, pile() + garde)], sec=(6,))
        pousse = pile(16, 0, 14, 0, -0.35) + bras("r", (-0.25, -0.95, 0.0), (0, -1, 0.05), (Y, -90)) + bras("l", (0.6, 0.5, -0.2), (0.5, 0.6, 0.0))
        clip("Fente", [(0, pile(-4, 0, -6, -20) + bras("r", (-0.6, 0.6, -0.1), (-0.3, 0.9, 0.1), (Y, -90)) + lg),
                       (4, pousse + tete(6)), (12, pousse), (22, pile() + garde)], sec=(0,))
        clip("FrappeSautee", [(0, pile() + garde), (9, pile(10, 0, 8, 0, -0.5) + garde + tete(8)), (14, pile(-6, 0, -10, 0, 1.4) + haut),
                              (22, pile(-10, 0, -18, 0, 2.2) + haut + tete(-10)),
                              (30, pile(8, 0, 6, 0, 1.0) + bras("r", (-0.2, -0.3, 0.9), (0, -0.2, -0.95), (Y, -50)) + lg),
                              (33, pile(20, 0, 22, 0, -0.55) + bras("r", (-0.2, -0.7, -0.7), (0, -0.25, -0.95), (Y, -50)) + lg + tete(12)),
                              (44, pile(18, 0, 20, 0, -0.5) + bras("r", (-0.2, -0.7, -0.7), (0, -0.25, -0.95), (Y, -50)) + lg), (58, pile() + garde)], sec=(9, 30))
        clip("OndeEpee", [(0, pile() + garde), (6, pile(-6, 0, -8, -45, 0.0) + g((-0.9, 0.4, 0.1), (-0.6, 0.8, 0.1), -80) + lg + tete(-6)),
                          (9, pile(14, 0, 12, 10, -0.35) + g((0, -1, -0.2), (0.3, -0.95, -0.1), -80) + lg),
                          (11, pile(12, 0, 10, 45, -0.3) + g((0.9, -0.3, -0.1), (0.9, 0.3, -0.1), -80) + lg + tete(6)), (24, pile() + garde)], sec=(6,))
        bloque = pile(-3, 0, -4, 0, -0.3) + bras("r", (-0.5, -0.7, -0.3), (0.1, -0.5, 0.85), (Y, -10)) + bras("l", (0.5, -0.75, -0.2), (-0.15, -0.6, 0.6))
        bloque2 = pile(-1, 1, -2, 0, -0.33) + bras("r", (-0.5, -0.7, -0.3), (0.1, -0.5, 0.85), (Y, -10)) + bras("l", (0.5, -0.75, -0.2), (-0.15, -0.6, 0.6))
        clip("Garde", [(0, bloque), (12, bloque2 + tete(-3)), (24, bloque)])
        clip("Riposte", [(0, bloque), (2, pile(-5, 0, -8, -35) + g((-0.7, 0.2, 0.6), (-0.5, 0.3, 0.8)) + lg),
                         (5, pile(16, 0, 14, 35, -0.4) + g((0.4, -0.8, -0.3), (0.6, -0.6, -0.5)) + lg + tete(10)),
                         (10, pile(14, 0, 12, 35, -0.35) + g((0.5, -0.7, -0.35), (0.7, -0.5, -0.5)) + lg), (22, pile() + garde)], sec=(2,))
    elif PHASE == 4:
        tient = bras("r", (-0.9, -0.2, -0.4), (-0.45, -0.75, 0.45), (Y, -40)) + bras("l", (0.55, -0.5, -0.35), (0.15, -0.9, 0.3))
        cycle("Attente", tient, amp=1.4); base_bras = tient
        pointe = lambda av=8: pile(av, 0, 6, 0, -0.15) + bras("r", (-0.3, -0.9, 0.2), (-0.1, -1, 0.15), (Y, POIGNET_B)) + bras("l", (0.5, -0.7, 0.3), (0.3, -0.7, 0.6))
        leve = pile(-6, 0, -12, 0, 0.05) + bras("r", (-0.4, -0.1, 0.9), (-0.2, 0.0, 1), (Y, -40)) + bras("l", (0.5, -0.1, 0.85), (0.3, -0.2, 0.95))
        clip("Orbe", [(0, pile() + tient), (6, pile(-5, 0, -8, -20) + bras("r", (-0.8, 0.3, 0.2), (-0.5, 0.5, 0.6), (Y, -40)) + tete(-6)),
                      (10, pointe(10) + tete(6)), (16, pointe(8)), (28, pile() + tient)], sec=(6,))
        clip("Salve", [(0, pile() + tient), (9, leve + tete(-10)), (12, pointe(14) + tete(8)), (20, pointe(12)), (32, pile() + tient)], sec=(9,))
        tourne = lambda s: pile(-4, 3 * s, -8, 25 * s) + bras("r", (-0.4, -0.1, 0.9), (-0.2, 0.0, 1), (Y, -40)) + bras("l", (0.8, -0.3 * s, 0.4), (0.9, -0.4 * s, 0.2))
        clip("Spirale", [(0, tourne(1)), (12, tourne(-1)), (24, tourne(1))])
        rayon = pile(10, 0, 8, 0, -0.25) + bras("r", (-0.3, -0.9, 0.15), (-0.1, -1, 0.05), (Y, POIGNET_B)) + bras("l", (0.3, -0.9, 0.2), (0.05, -1, 0.1))
        rayon2 = pile(11, 1, 9, 2, -0.27) + bras("r", (-0.3, -0.9, 0.15), (-0.1, -1, 0.05), (Y, POIGNET_B)) + bras("l", (0.3, -0.9, 0.2), (0.05, -1, 0.1))
        clip("Rayon", [(0, rayon), (3, rayon2 + tete(2)), (6, rayon)])
        clip("Meteores", [(0, pile() + tient), (10, pile(-4, 0, -6, 0, -0.3) + tient + tete(8)), (16, pile(-10, 0, -18, 0, 0.08) + bras("r", (-0.4, -0.1, 0.9), (-0.2, 0.0, 1), (Y, -40)) + bras("l", (0.5, -0.1, 0.85), (0.3, -0.2, 0.95)) + tete(-16)),
                          (30, leve + tete(-14)), (42, pile() + tient)], sec=(10,))
        clip("Nova", [(0, pile() + tient), (9, leve + tete(-10)),
                      (12, pile(10, 0, 10, 0, -0.55) + bras("r", (-0.3, -0.7, -0.6), (-0.05, -0.3, -0.95), (Y, -40))
                       + bras("l", (0.4, -0.7, -0.5), (0.1, -0.4, -0.9)) + tete(10)),
                      (20, pile(8, 0, 8, 0, -0.5) + bras("r", (-0.3, -0.7, -0.6), (-0.05, -0.3, -0.95), (Y, -40)) + bras("l", (0.4, -0.7, -0.5), (0.1, -0.4, -0.9))),
                      (34, pile() + tient)], sec=(9,))
        clip("Piliers", [(0, pile() + tient), (6, leve + tete(-8)),
                         (10, pile(12, 0, 10, 0, -0.3) + bras("r", (-0.3, -0.8, -0.5), (-0.1, -0.8, -0.6), (Y, -80)) + bras("l", (0.6, -0.2, 0.5), (0.5, 0.1, 0.8)) + tete(8)),
                         (18, pile(10, 0, 8, 0, -0.25) + bras("r", (-0.3, -0.8, -0.5), (-0.1, -0.8, -0.6), (Y, -80)) + tete(6)), (30, pile() + tient)], sec=(6,))
    # marche / course : jambes du pack, la pile tangue d'un pied sur l'autre
    for nom in ("Marche", "Course"):
        if nom not in clips: continue
        mar = clips[nom]; m0, m1 = mar.frame_range
        k = 1.6 if nom == "Course" else 1.0
        cles = []
        for i, s in enumerate((1, 0, -1, 0, 1)):
            cles.append((round((m1 - m0) * i / 4), mar, m0 + (m1 - m0) * i / 4,
                         pile((5 + (1 if s == 0 else 0)) * k, -4 * s * k, 3 * k, 7 * s * k, -0.06 * k if s else 0.03)
                         + base_bras + tete(3 * s)))
        neuf[nom] = clip_main(arm, nom + "_dyn", cles)
    for nom, act in neuf.items():
        if nom in clips:
            clips[nom].name = nom + "_pack"
        act.name = nom
        clips[nom] = act

# ================= Construction =================
L.reset()
PAL = charger_palettes()
palettes()
tenues()
if CHEF: tenues_chef()
perso = CORPS_DE[TYPE]
tete, pieces = tete_gobelin(TYPE)
pieces += bouche(tete) + peinture(tete, PEINTURE_CHEF.get(PHASE, TYPE))
arm, meshes, acts_pack = corps(perso)
pieces += COIFFES
armes = arme(arm, TYPE) if not CHEF else []
armes += fiole(arm) if TYPE == "fioles" else []
pieces += epines() if TYPE == "epines" else []
im = sauver_atlas()
mat = bpy.data.materials.new("Gobelin"); mat.use_nodes = True
tx = mat.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = im; tx.interpolation = 'Closest'
mat.node_tree.links.new(tx.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs[0])
mat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
for p in pieces + meshes + armes:
    p.data.materials.clear(); p.data.materials.append(mat)
corps_ob = next(o for o in meshes if o.name.startswith(perso + "_Body"))
for o in meshes:
    if o is not corps_ob and o.parent_type != 'BONE': pass
if CHEF:                                         # jambes repérées : celles du bas marchent, celles du haut s'assoient
    for o in meshes:
        if "_Leg" in o.name: o.vertex_groups.new(name="_jambe").add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
coller_tete(arm, corps_ob, pieces)
mous = [o for o in meshes if o.name in bpy.data.objects and o.parent_type != 'BONE' and o is not corps_ob]
bpy.ops.object.select_all(action='DESELECT')
for o in mous: o.select_set(True)
corps_ob.select_set(True); bpy.context.view_layer.objects.active = corps_ob
bpy.ops.object.join()
corps_ob.name = "Corps"
for p in corps_ob.data.polygons: p.use_smooth = True
casque = [o for o in bpy.data.objects if o.type == 'MESH' and o is not corps_ob and o not in armes]

clips = {}
for nom, dfn in {**CLIPS_COMMUNS, **CLIPS[TYPE]}.items():
    if action(dfn[0]) is None: print("CLIP ABSENT", dfn[0]); continue
    clips[nom] = extrait(dfn[0], nom, *dfn[1:])
for n in ("Throw", "2H_Melee_Attack_Spin", "1H_Melee_Attack_Slice_Diagonal"):
    if action(n): print("DUREE", n, tuple(action(n).frame_range))
proportions(arm, [corps_ob] + casque, list(clips.values()))
if CHEF: souder_pieces(richesses(), corps_ob)
if CHEF and STATIQUE:
    export_statique(); sys.exit(0)
if CHEF:
    armes += construire_chef()
    clips.pop("Porteur")
    anims_chef(arm, clips)
    if PHASE == 1:
        for n_ in ("Attente", "Marche", "Onde", "Balayage", "Saut"): clips[n_].name += "_pack"
        anims_marteau(arm, clips)
        anims_trone(arm, clips)
    elif PHASE > 1:
        anims_dyn(arm, clips)
if TYPE == "paves":
    anciens = {n: clips[n] for n in ("Attente", "Marche", "AnnonceLancer", "Attaque", "AnnonceBalayage", "AttaqueBalayage")}
    for a in anciens.values(): a.name += "_pack"
    anims_paves(arm, clips)
haut = max((corps_ob.matrix_world @ v.co).z for v in corps_ob.data.vertices)
ECHELLE = HAUTEUR[TYPE] / haut if not CHEF else 0.529         # chefs : même échelle qu'un gobelin normal
print("HAUTEUR", round(haut, 2), "ECHELLE", round(ECHELLE, 3))
for a in list(bpy.data.actions):
    if a.name not in clips: bpy.data.actions.remove(a)
bpy.context.scene.render.fps = 24
arm.animation_data.action = clips["Attente"]
if "repos" in args:
    arm.animation_data.action = None
    for pb in arm.pose.bones: pb.matrix_basis = Matrix()
bpy.context.scene.frame_set(0)

png = next((a for a in args if a.endswith(".png")), ICI + "/gobelin_kaykit.png")
fbx = next((a for a in args if a.endswith(".fbx")), None)
mp4 = next((a for a in args if a.endswith(".mp4")), None)
print("TRIANGLES", L.triangles())
if fbx:
    bpy.ops.object.select_all(action='DESELECT')
    for o in [arm, corps_ob] + casque + armes: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, global_scale=ECHELLE,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Y', axis_up='Z',
                             bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=False,
                             add_leaf_bones=False, use_armature_deform_only=True, armature_nodetype='NULL',
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')
elif mp4:
    import lib_video as V
    V.clips(mp4, arm, list(clips.items()), centre=(0, 0, haut * 0.5), rayon=haut * 0.72)
elif "arme" in args:                          # gros plans de l'arme du chef
    ob_ = armes[0]
    pts = [ob_.matrix_world @ Vector(c) for c in ob_.bound_box]
    cen = sum(pts, Vector()) / 8
    tai = max((p - cen).length for p in pts)
    for i, yaw in enumerate((0, 90, 200)):
        L.apercu(png.replace(".png", "_a%d.png" % i), taille=600, yaw=yaw, pitch=15, cadre=(tuple(cen), tai * 1.1))
elif "zoom" in args:                          # gros plans du haut de la pile
    for i, yaw in enumerate((0, 60, 180, 300)):
        L.apercu(png.replace(".png", "_z%d.png" % i), taille=700, yaw=yaw, pitch=10, cadre=((0, 0, haut * 0.72), haut * 0.28))
elif "gros" in args:                          # deux grandes vues (face, trois quarts)
    for i, yaw in enumerate((0, 35, 180, 120)):
        L.apercu(png.replace(".png", "_%d.png" % i), taille=700, yaw=yaw, pitch=8 if i < 3 else 30, cadre=((0, 0, haut * 0.5), haut * 0.6))
elif "poses" in args:                          # planche de contrôle : 2 images par clip, collées
    imgs = []
    for nom, act in clips.items():
        arm.animation_data.action = act
        f0, f1 = act.frame_range
        for t in (0.35, 0.7):
            bpy.context.scene.frame_set(int(f0 + (f1 - f0) * t))
            chemin = png.replace(".png", "_%s_%d.png" % (nom, int(t * 100)))
            L.apercu(chemin, taille=220, yaw=35, pitch=12, cadre=((0, 0, haut * 0.5), haut * 0.75))
            imgs.append(chemin)
    tuiles = [np.array(bpy.data.images.load(c).pixels[:], np.float32).reshape(220, 220, 4) for c in imgs]
    col = 8; lig = (len(tuiles) + col - 1) // col
    grille = np.zeros((lig * 220, col * 220, 4), np.float32); grille[..., 3] = 1
    for i, t_ in enumerate(tuiles):
        r_, c_ = lig - 1 - i // col, i % col
        grille[r_ * 220:(r_ + 1) * 220, c_ * 220:(c_ + 1) * 220] = t_
    out = bpy.data.images.new("planche", col * 220, lig * 220); out.pixels = grille.ravel()
    out.filepath_raw = png; out.file_format = 'PNG'; out.save()
    for c in imgs: os.remove(c)
    print("CLIPS", list(clips))
elif "sol" in args:                            # point le plus bas du corps (manteau compris) par clip : rien sous le sol
    print("ROOT deform", arm.data.bones["root"].use_deform if "root" in arm.data.bones else "absent")
    im_ = [i for i, m in enumerate(corps_ob.data.materials) if m and m.name.startswith("Manteau")]
    vm_ = sorted({vi for p in corps_ob.data.polygons if p.material_index in im_ for vi in p.vertices})
    print("MANTEAU sommets", len(vm_))
    for nom, act in clips.items():
        arm.animation_data.action = act
        f0, f1 = act.frame_range
        bas_ = 9
        for f in range(int(f0), int(f1) + 1, 3):
            bpy.context.scene.frame_set(f)
            ev = corps_ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
            bas_ = min(bas_, min((corps_ob.matrix_world @ ev.data.vertices[i].co).z for i in vm_))
        print("SOL", nom, round(bas_, 3))
elif "sonde" in args:                          # hauteur la plus basse de l'arme et point d'impact, image par image
    arm.animation_data.action = clips["Attente"]; bpy.context.scene.frame_set(0)
    for o_ in [b_ for b_ in ("hips", "Pile", "spine", "chest", "head", "upperarm.r", "handslot.r", "foot.l") if b_ in arm.data.bones]: print("OS", o_, tuple(round(c, 2) for c in os_monde(o_)))
    print("HAUT", round(haut, 2), "ARMES", [a.name for a in armes])
    for nom, act in clips.items():
        arm.animation_data.action = act
        f0, f1 = act.frame_range
        for f in range(int(f0), int(f1) + 1, 2):
            bpy.context.scene.frame_set(f)
            pts = [(a.matrix_world @ v.co) for a in armes[:1] for v in a.data.vertices]
            main_ = arm.matrix_world @ arm.pose.bones["handslot.r"].head
            b = (max(pts, key=lambda p: (p - main_).length) if "loin" in args else max(pts, key=lambda p: p.z) if "haut" in args
                 else min(pts, key=lambda p: p.z))
            print("SONDE", nom, f, "z=%.2f" % b.z, "x=%.2f y=%.2f" % (b.x, b.y))
elif any(a.startswith("images=") for a in args):                         # images de profil d'un clip : images=Clip:f1,f2,...
    spec = next(a for a in args if a.startswith("images="))[7:]
    nom, fs = spec.split(":")
    arm.animation_data.action = clips[nom]
    for f in fs.split(","):
        bpy.context.scene.frame_set(int(f))
        L.apercu(png.replace(".png", "_%s_%s.png" % (nom, f)), taille=360, yaw=70, pitch=8, cadre=((0, -1.2, haut * 0.5), haut * 0.85))
elif "tete" in args:
    L.apercu(png, taille=340, yaw=25, pitch=8, vues=3, cadre=((0, 0, 1.55), 0.8))
else:
    L.apercu(png, taille=360, yaw=20, pitch=10, vues=4, cadre=((0, 0, haut * 0.5), haut * 0.72))
