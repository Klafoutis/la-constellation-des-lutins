# Bibliothèque commune : modélisation low poly façon KayKit, UV sur la palette KayKit, rendu d'aperçu, export FBX.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler

import os as _os

# Blender 5 : les courbes d'une action sont rangées par « slot » (Action.fcurves n'existe plus). On redonne
# Action.fcurves (courbes du premier slot) pour que les scripts écrits pour Blender 4 marchent sur les deux versions.
if not hasattr(bpy.types.Action, "fcurves"):
    class _AucuneCourbe(list):
        def find(self, *a, **k): return None
    def _courbes(act):
        from bpy_extras import anim_utils
        for slot in act.slots:
            cb = anim_utils.action_get_channelbag_for_slot(act, slot)
            if cb is not None: return cb.fcurves
        return _AucuneCourbe()
    bpy.types.Action.fcurves = property(_courbes)

RACINE =_os.path.dirname(_os.path.dirname(_os.path.abspath(__file__))).replace("\\", "/")
KIT = RACINE + "/unity-project/Assets/ThirdParty/KayKit_Dungeon/"
TEX = _os.environ.get("PALETTE_LUTINS") or RACINE + "/unity-project/Assets/Modeles/palette_lutins.png"  # KayKit + nos teintes

# Cases de la palette (colonne, ligne) : 8 x 4 cases de 128 x 256 px, dégradé clair en haut, sombre en bas.
PIERRE = (1, 0)        # gris bleuté des murs
PIERRE_SOMBRE = (0, 0)  # gris foncé des murs
PIERRE_CHAUDE = (5, 0)  # gris chaud du sol
NOIR = (3, 0)
BOIS = (4, 0)
MOUSSE = (5, 3)         # mousse terne (palette maison)
LICHEN = (6, 3)
MOUSSE2 = (6, 1)
FEU = (7, 2)            # jaune -> orange -> rouge
OR = (5, 2)
BLANC = (0, 1)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    return sc


_mat = None
def materiau():
    global _mat
    if _mat and _mat.name in bpy.data.materials: return _mat
    m = bpy.data.materials.new("texture")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = bpy.data.images.load(TEX)
    img.interpolation = 'Closest'
    nt.links.new(img.outputs[0], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    _mat = m
    return m


def lumineux(nom, couleur, force=3.0):
    m = bpy.data.materials.get(nom) or bpy.data.materials.new(nom)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*couleur, 1)
    b.inputs["Emission Color"].default_value = (*couleur, 1)
    b.inputs["Emission Strength"].default_value = force
    return m


def lier(ob, parent):
    ob.parent = parent
    return ob


def objet(nom, bm, parent=None):
    me = bpy.data.meshes.new(nom)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nom, me)
    bpy.context.scene.collection.objects.link(ob)
    if parent: ob.parent = parent
    return ob


def vide(nom, pos=(0, 0, 0), parent=None):
    ob = bpy.data.objects.new(nom, None)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = pos
    if parent: ob.parent = parent
    ob.empty_display_size = 0.2
    return ob


# ---------- Formes de base (bmesh, en local, puis placées) ----------

def prisme(n, rayons, hauteurs, rx=1.0, ry=1.0, rot=0.0, decal=None):
    """Empilement d'anneaux à n côtés : rayons[i] à la hauteur hauteurs[i]. Bouts fermés.
    decal[i] = (dx, dy) optionnel pour chaque anneau."""
    bm = bmesh.new()
    anneaux = []
    for i, (r, h) in enumerate(zip(rayons, hauteurs)):
        dx, dy = decal[i] if decal else (0, 0)
        if r <= 0.0005:
            anneaux.append([bm.verts.new((dx, dy, h))])
            continue
        a = []
        for k in range(n):
            t = rot + 2 * math.pi * k / n
            a.append(bm.verts.new((dx + math.cos(t) * r * rx, dy + math.sin(t) * r * ry, h)))
        anneaux.append(a)
    for a, b in zip(anneaux, anneaux[1:]):
        if len(a) == 1 and len(b) == 1: continue
        if len(a) == 1:
            for k in range(n): bm.faces.new((a[0], b[k], b[(k + 1) % n]))
        elif len(b) == 1:
            for k in range(n): bm.faces.new((a[k], b[0], a[(k + 1) % n]))
        else:
            for k in range(n): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    if len(anneaux[0]) > 2: bm.faces.new(list(reversed(anneaux[0])))
    if len(anneaux[-1]) > 2: bm.faces.new(anneaux[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def boite(sx, sy, sz, chanfrein=0.0, haut_reduit=(1.0, 1.0), centre_bas=False):
    """Boîte sx*sy*sz (centrée, ou posée sur z=0), dessus réduit (fx, fy) pour un tronc, arêtes chanfreinées."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        if v.co.z > 0:
            v.co.x *= haut_reduit[0]; v.co.y *= haut_reduit[1]
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
        if centre_bas: v.co.z += sz / 2
    if chanfrein > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=chanfrein, segments=1, affect='EDGES', profile=0.5)
    return bm


def sphere(r, seg=8, anneaux=6, sx=1, sy=1, sz=1, moitie=False):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=anneaux, radius=r)
    if moitie:
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -1e-4], context='VERTS')
        bord = [e for e in bm.edges if e.is_boundary]
        if bord: bmesh.ops.holes_fill(bm, edges=bord)
    for v in bm.verts:
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
    return bm


def transformer(bm, pos=(0, 0, 0), rot=(0, 0, 0), echelle=None):
    m = Matrix.Translation(Vector(pos)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
    if echelle: m = m @ Matrix.Diagonal((*echelle, 1))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    return bm


def fusionner(*bms):
    out = bmesh.new()
    for b in bms:
        me = bpy.data.meshes.new("_t"); b.to_mesh(me); b.free()
        out.from_mesh(me); bpy.data.meshes.remove(me)
    return out


# ---------- UV sur la palette ----------

def peindre(ob, case, h0=None, h1=None, clair=0.12, sombre=0.88, bord=False):
    """Toutes les faces de ob dans la case (col, ligne) ; le dégradé suit la hauteur (z monde) entre h0 et h1."""
    peindre_faces(ob, None, case, h0, h1, clair, sombre, bord)


def peindre_faces(ob, filtre, case, h0=None, h1=None, clair=0.12, sombre=0.88, bord=False):
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    if not me.materials: me.materials.append(materiau())
    uv = me.uv_layers.active.data
    mw = ob.matrix_world
    zs = [(mw @ v.co).z for v in me.vertices]
    if h0 is None: h0 = min(zs)
    if h1 is None: h1 = max(zs)
    col, lig = case
    # zone principale de la case : 0..108 px de large ; la bande claire de droite (108..128) sert aux bords
    u0 = (col * 128 + (112 if bord else 20)) / 1024
    u1 = (col * 128 + (124 if bord else 100)) / 1024
    for p in me.polygons:
        if filtre and not filtre(p, ob): continue
        for li in p.loop_indices:
            vi = me.loops[li].vertex_index
            z = zs[vi]
            t = 0.5 if h1 - h0 < 1e-6 else (z - h0) / (h1 - h0)
            t = min(1, max(0, t))
            f = sombre + (clair - sombre) * t     # 0 = haut de la case (clair)
            v = 1 - (lig * 256 + 10 + f * 236) / 1024
            u = (u0 + u1) / 2
            uv[li].uv = (u, v)


def plat(ob):
    for p in ob.data.polygons: p.use_smooth = False


# ---------- Mousse et fissures (version dormante) ----------

def mousse(ob, graine=1, seuil=0.6, case=MOUSSE, echelle=3.0, aire_max=0.006):
    """Peint en mousse les faces tournées vers le haut, par plaques continues (bruit). Les grandes faces planes
    (cape, pavois) sont laissées nues : la mousse y dessinerait des carrés."""
    from mathutils import noise
    decal = Vector((graine * 7.3, graine * 3.1, graine * 5.7))
    mw = ob.matrix_world
    n3 = mw.to_3x3()
    me = ob.data
    def score(c, nz):
        b = noise.noise(c * echelle + decal) + 0.5 * noise.noise(c * echelle * 2.7 + decal)
        return nz * 0.85 + b * 0.9
    def f(p, o):
        if p.area > aire_max: return False
        nz = (n3 @ p.normal).normalized().z
        return sum(score(mw @ me.vertices[i].co, nz) > seuil for i in p.vertices) * 2 > len(p.vertices)
    peindre_faces(ob, f, case, clair=0.5, sombre=0.97)


# ---------- Rendu d'aperçu ----------

def apercu(chemin, cible=None, taille=420, yaw=45, pitch=40, vues=1, marge=1.15, cadre=None):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    if hasattr(sc.eevee, "use_gtao"): sc.eevee.use_gtao = True
    if hasattr(sc.eevee, "gtao_distance"): sc.eevee.gtao_distance = 0.3
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = taille * vues
    sc.render.resolution_y = taille
    sc.render.film_transparent = False
    if not (sc.world and sc.world.name == "w"):
        w = bpy.data.worlds.new("w"); sc.world = w
        w.use_nodes = True
        w.node_tree.nodes["Background"].inputs[0].default_value = (0.08, 0.08, 0.1, 1)
        w.node_tree.nodes["Background"].inputs[1].default_value = 1.2
        sun = bpy.data.objects.new("soleil", bpy.data.lights.new("soleil", 'SUN'))
        sun.data.energy = 3.5
        sun.rotation_euler = (math.radians(50), 0, math.radians(30))
        sc.collection.objects.link(sun)
    obs = [o for o in sc.objects if o.type == 'MESH']
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre = (mn + mx) / 2
    rayon = (mx - mn).length / 2 * marge
    if cadre: centre, rayon = Vector(cadre[0]), cadre[1]
    # Plusieurs vues côte à côte : on duplique la scène ? Plus simple : une caméra par vue, rendus collés.
    import os
    fichiers = []
    for i in range(vues):
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        sc.collection.objects.link(cam)
        cam.data.type = 'ORTHO'
        cam.data.ortho_scale = rayon * 2
        y = math.radians(yaw + i * 360 / vues if vues > 1 else yaw)
        p = math.radians(pitch)
        # repère Blender : la caméra du jeu regarde vers +x +z Unity = +x +y Blender, depuis -x -y
        d = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p)))
        cam.location = centre - Vector((d.x, d.y, -d.z)) * max(10, rayon * 3)
        cam.data.clip_end = max(100, rayon * 8)
        cam.rotation_euler = (-(cam.location - centre)).to_track_quat('-Z', 'Y').to_euler()
        sc.camera = cam
        sc.render.resolution_x = taille
        f = chemin.replace(".png", "_%d.png" % i) if vues > 1 else chemin
        sc.render.filepath = f
        bpy.ops.render.render(write_still=True)
        fichiers.append(f)
    if vues > 1:
        imgs = [bpy.data.images.load(f) for f in fichiers]
        out = bpy.data.images.new("planche", taille * vues, taille)
        px = [0.0] * (taille * vues * taille * 4)
        for i, im in enumerate(imgs):
            src = list(im.pixels)
            for yy in range(taille):
                a = yy * taille * 4
                b = (yy * taille * vues + i * taille) * 4
                px[b:b + taille * 4] = src[a:a + taille * 4]
        out.pixels = px
        out.filepath_raw = chemin; out.file_format = 'PNG'; out.save()
        for f in fichiers: os.remove(f)


# ---------- Export ----------

def exporter(chemin, objets=None):
    # Dans Unity, les modèles doivent regarder vers +z : on tourne toute la scène de 180° autour de z (les objets
    # n'ont que des translations, donc on tourne les positions et les maillages), puis on revient après l'export.
    R = Matrix.Rotation(math.pi, 4, 'Z')
    def tourner():
        for o in bpy.context.scene.objects:
            if o.rotation_euler.x or o.rotation_euler.y or o.rotation_euler.z:
                print("ATTENTION rotation non nulle sur", o.name)
            o.location = (-o.location.x, -o.location.y, o.location.z)
        for me in {o.data for o in bpy.context.scene.objects if o.type == 'MESH'}:
            me.transform(R)
    tourner()
    bpy.ops.object.select_all(action='DESELECT')
    for o in (objets or bpy.context.scene.objects):
        if o.type in ('MESH', 'EMPTY'): o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Y', axis_up='Z',
                             bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    tourner()


def triangles():
    return sum(sum(p.loop_total - 2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')


def membre(a, b, r0, r1, n=6, rot=0.0, aplati=1.0):
    """Tronc à n côtés de a vers b (rayons r0 -> r1), bouts fermés."""
    a = Vector(a); b = Vector(b)
    bm = prisme(n, [r0, r1], [0, (b - a).length], ry=aplati, rot=rot)
    q = (b - a).to_track_quat('Z', 'Y')
    bmesh.ops.transform(bm, matrix=Matrix.Translation(a) @ q.to_matrix().to_4x4(), verts=bm.verts)
    return bm


def etoile(r_ext, r_int, epaisseur, branches=5):
    bm = bmesh.new()
    bas, haut = [], []
    for k in range(branches * 2):
        r = r_ext if k % 2 == 0 else r_int
        t = math.pi / 2 + math.pi * k / branches
        bas.append(bm.verts.new((math.cos(t) * r, 0, math.sin(t) * r)))
    c0 = bm.verts.new((0, 0, 0)); c1 = bm.verts.new((0, -epaisseur, 0))
    for v in list(bas): haut.append(bm.verts.new((v.co.x * 0.8, -epaisseur * 0.6, v.co.z * 0.8)))
    m = len(bas)
    for k in range(m):
        bm.faces.new((bas[k], bas[(k + 1) % m], haut[(k + 1) % m], haut[k]))
        bm.faces.new((haut[k], haut[(k + 1) % m], c1))
        bm.faces.new((bas[(k + 1) % m], bas[k], c0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


# ---------- Sculpture : fusion des volumes (remaillage voxel) puis réduction en facettes ----------

def tore(R, r, seg=16, seg2=6):
    bm = bmesh.new()
    anneaux = []
    for i in range(seg):
        t = 2 * math.pi * i / seg
        a = []
        for j in range(seg2):
            p = 2 * math.pi * j / seg2
            a.append(bm.verts.new(((R + r * math.cos(p)) * math.cos(t), (R + r * math.cos(p)) * math.sin(t), r * math.sin(p))))
        anneaux.append(a)
    for i in range(seg):
        a, b = anneaux[i], anneaux[(i + 1) % seg]
        for j in range(seg2):
            bm.faces.new((a[j], b[j], b[(j + 1) % seg2], a[(j + 1) % seg2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def sculpter(nom, bms, voxel=0.012, triangles_vises=2500, parent=None, trous=None, adoucir=3, angle=60, detente=0.3):
    """Fusionne les volumes en une seule masse (remaillage voxel), retire les trous (booléens), puis refait un
    maillage de quads réguliers qui suivent les formes (QuadriFlow) : propre en ombrage lissé."""
    ob = objet(nom, fusionner(*bms), parent)
    m = ob.modifiers.new("remesh", 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; m.use_smooth_shade = False
    if adoucir:
        a = ob.modifiers.new("adoucir", 'SMOOTH'); a.factor = 0.5; a.iterations = adoucir
    for i, t in enumerate(trous or []):
        tr = objet(nom + "_trou%d" % i, t); tr.hide_render = True; tr.display_type = 'WIRE'
        b = ob.modifiers.new("trou%d" % i, 'BOOLEAN'); b.operation = 'DIFFERENCE'; b.object = tr; b.solver = 'EXACT'
    appliquer(ob)
    for o in [o for o in bpy.data.objects if o.name.startswith(nom + "_trou")]: bpy.data.objects.remove(o)
    # nettoyage (QuadriFlow exige une surface fermée aux normales cohérentes)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=voxel * 0.05)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data); bm.free()
    quads(ob, triangles_vises // 2)
    if detente:
        r = ob.modifiers.new("detente", 'SMOOTH'); r.factor = detente; r.iterations = 1
        appliquer(ob)
    lisser(ob, angle)
    return ob


def quads(ob, faces):
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
        bpy.ops.object.quadriflow_remesh(target_faces=faces, use_preserve_sharp=True, use_preserve_boundary=True,
                                         use_mesh_symmetry=False, seed=1)


def appliquer(ob):
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    ob.modifiers.clear()
    ancien = ob.data; ob.data = me; bpy.data.meshes.remove(ancien)


def peindre_sculpture(ob, case, h0, h1, creux=0.35, clair=0.08, sombre=0.92):
    """Une seule case de la palette : dégradé par la hauteur, assombri dans les creux (lecture des volumes)."""
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    me.materials.clear(); me.materials.append(materiau())
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.normal_update()
    cav = []
    for v in bm.verts:
        s = 0.0; k = 0
        for e in v.link_edges:
            o = e.other_vert(v); d = (o.co - v.co)
            if d.length > 1e-6: s += v.normal.dot(d.normalized()); k += 1
        cav.append(s / k if k else 0)
    bm.free()
    mw = ob.matrix_world
    col, lig = case
    u = (col * 128 + 60) / 1024
    uv = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            vi = me.loops[li].vertex_index
            z = (mw @ me.vertices[vi].co).z
            t = min(1, max(0, (z - h0) / (h1 - h0)))
            f = sombre + (clair - sombre) * t + max(-0.15, min(0.4, cav[vi] * 1.6)) * creux
            f = min(1, max(0, f))
            uv[li].uv = (u, 1 - (lig * 256 + 10 + f * 236) / 1024)


def chaine(points, rayons, seg=8):
    """Suite de boules (tresse, chaîne) : une boule par point."""
    return fusionner(*[transformer(sphere(r, seg, max(4, seg // 2)), p) for p, r in zip(points, rayons)])


def lisser(ob, angle=50):
    """Ombrage lissé (aucun triangle en plus) ; les arêtes plus vives que l'angle restent nettes."""
    for p in ob.data.polygons: p.use_smooth = True
    if hasattr(ob.data, "use_auto_smooth"):                     # Blender 3
        ob.data.use_auto_smooth = True
        ob.data.auto_smooth_angle = math.radians(angle)
    else:                                                     # Blender 4.1+ : arêtes vives marquées par l'angle
        ob.data.set_sharp_from_angle(angle=math.radians(angle))


# ---------- Modélisation par pièces propres (ombrage lissé) ----------

def adoucie(bm, niveaux=1):
    """Subdivision Catmull-Clark appliquée (cage basse -> forme ronde et propre)."""
    ob = objet("_sub", bm)
    m = ob.modifiers.new("s", 'SUBSURF'); m.levels = niveaux; m.render_levels = niveaux
    appliquer(ob)
    out = bmesh.new(); out.from_mesh(ob.data)
    bpy.data.objects.remove(ob)
    return out


def arrondie(sx, sy, sz, rayon=0.03, segments=2, haut_reduit=(1.0, 1.0), centre_bas=False):
    """Boîte aux arêtes arrondies (biseau à plusieurs segments) : nette et propre en ombrage lissé."""
    return boite(sx, sy, sz, 0, haut_reduit, centre_bas) if rayon <= 0 else _biseau(boite(sx, sy, sz, 0, haut_reduit, centre_bas), rayon, segments)


def _biseau(bm, rayon, segments):
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=rayon, segments=segments, affect='EDGES', profile=0.5,
                    clamp_overlap=True)
    return bm


def groupe(nom, bms, parent=None, angle=35):
    bm = fusionner(*bms)
    # les zones planes n'ont pas besoin de tant de faces : fusion des faces coplanaires (aucun effet sur l'ombrage)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(0.5), verts=bm.verts, edges=bm.edges)
    ob = objet(nom, bm, parent)
    lisser(ob, angle)
    return ob


def occlusion(obs, rayons=14, distance=0.35):
    """Occlusion ambiante par sommet (lancers de rayons sur tout le modèle) : {objet: [0..1 par sommet]}."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get()
    bpy.context.view_layer.update()
    tris = []
    for o in obs:
        mw = o.matrix_world
        me = o.data
        me.calc_loop_triangles()
        tris += [[mw @ me.vertices[i].co for i in t.vertices] for t in me.loop_triangles]
    verts = [v for t in tris for v in t]
    bvh = BVHTree.FromPolygons(verts, [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(tris))], epsilon=0.0)
    rnd = random.Random(7)
    dirs = []
    while len(dirs) < rayons:
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        if 0.1 < d.length <= 1: dirs.append(d.normalized())
    res = {}
    for o in obs:
        mw = o.matrix_world; n3 = mw.to_3x3().inverted().transposed()
        vals = []
        for v in o.data.vertices:
            p = mw @ v.co; n = (n3 @ v.normal).normalized()
            occ = 0; tot = 0
            for d in dirs:
                if d.dot(n) < 0: d = -d
                tot += 1
                hit = bvh.ray_cast(p + n * 0.004, d, distance)
                if hit[0] is not None: occ += 1 - hit[3] / distance
            vals.append(occ / max(1, tot))
        res[o] = vals
    return res


def peindre_pierre(obs, case, h0, h1, force_ao=0.9, clair=0.06, sombre=0.85):
    """Une seule case de pierre pour tout le modèle : dégradé par la hauteur, assombri par l'occlusion."""
    ao = occlusion(obs)
    col, lig = case
    u = (col * 128 + 60) / 1024
    for o in obs:
        me = o.data
        if not me.uv_layers: me.uv_layers.new(name="UVMap")
        me.materials.clear(); me.materials.append(materiau())
        uv = me.uv_layers.active.data; mw = o.matrix_world
        for p in me.polygons:
            for li in p.loop_indices:
                vi = me.loops[li].vertex_index
                z = (mw @ me.vertices[vi].co).z
                t = min(1, max(0, (z - h0) / (h1 - h0)))
                f = sombre + (clair - sombre) * t + ao[o][vi] * force_ao
                f = min(0.99, max(0.01, f))
                uv[li].uv = (u, 1 - (lig * 256 + 10 + f * 236) / 1024)


def trouer(ob, coupes):
    """Retire des volumes (morceaux cassés, fissures) d'un objet : booléens exacts."""
    temp = []
    for i, c in enumerate(coupes):
        tr = objet(ob.name + "_coupe%d" % i, c); tr.hide_render = True; temp.append(tr)
        b = ob.modifiers.new("c%d" % i, 'BOOLEAN'); b.operation = 'DIFFERENCE'; b.object = tr; b.solver = 'EXACT'
    if coupes: appliquer(ob)
    for t in temp: bpy.data.objects.remove(t)


def _boite_englobante(bm):
    xs = [v.co for v in bm.verts]
    return (Vector((min(p.x for p in xs), min(p.y for p in xs), min(p.z for p in xs))),
            Vector((max(p.x for p in xs), max(p.y for p in xs), max(p.z for p in xs))))


def couper_pieces(bms, coupes):
    """Booléens pièce par pièce (chaque pièce est un volume fermé ; sur un groupe de pièces qui se chevauchent,
    le booléen exact casserait tout). Les coupes sont dans le même repère que les pièces."""
    if not coupes: return bms
    boites = [_boite_englobante(c) for c in coupes]
    out = []
    for bm in bms:
        mn, mx = _boite_englobante(bm)
        touchees = [i for i, (a, b) in enumerate(boites) if not (b.x < mn.x or a.x > mx.x or b.y < mn.y or a.y > mx.y or b.z < mn.z or a.z > mx.z)]
        if not touchees: out.append(bm); continue
        ob = objet("_piece", bm)
        temp = []
        for i in touchees:
            c = coupes[i].copy()
            tr = objet("_coupe", c); temp.append(tr)
            m = ob.modifiers.new("c", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = tr; m.solver = 'EXACT'
        appliquer(ob)
        nb = bmesh.new(); nb.from_mesh(ob.data)
        bpy.data.objects.remove(ob)
        for t in temp: bpy.data.objects.remove(t)
        if len(nb.verts): out.append(nb)
    return out


def touffes(obs, graine=1, plaques=9, echelle=2.5, case=MOUSSE, taille=(0.1, 0.16), ecart=0.3, pente=0.55, bruit=0.05):
    """Mousse en volume : des plaques organiques faites de coussinets qui se chevauchent, posées sur les surfaces
    tournées vers le haut (épaules, casque, rebords), qui coulent un peu sur les flancs. Chaque coussinet épouse la
    surface (lancer de rayon) et rejoint l'objet touché (il suit ses mouvements)."""
    from mathutils.bvhtree import BVHTree
    from mathutils import noise
    bpy.context.view_layer.update()
    arbres = []
    for o in obs:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        arbres.append((o, BVHTree.FromBMesh(bm))); bm.free()
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts)))
    ztop = max(p.z for p in pts) + 1
    rnd = random.Random(graine)
    decal = Vector((graine * 3.7, graine * 1.3, graine * 2.9))

    def tirer(origine, direction, portee=5.0):
        best = None
        for o, t in arbres:
            h = t.ray_cast(origine, direction, portee)
            if h[0] is not None and (best is None or h[3] < best[3]): best = (o, h[0], h[1], h[3])
        return best

    def poser(p, n, o, r, aplat=0.4):
        b = sphere(r, 8, 4, 1, rnd.uniform(0.75, 1.0), aplat, moitie=True)
        # bord irrégulier : chaque sommet du pourtour avance ou recule un peu
        for v in b.verts:
            if v.co.z < 1e-4:
                k = 1 + 0.25 * noise.noise(v.co * 20 + decal)
                v.co.x *= k; v.co.y *= k
        q = n.to_track_quat('Z', 'Y')
        rot = Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z')
        bmesh.ops.transform(b, matrix=Matrix.Translation(p - n * r * 0.1) @ q.to_matrix().to_4x4() @ rot, verts=b.verts)
        b.transform(o.matrix_world.inverted())
        par_objet[o].append(b)

    par_objet = {o: [] for o in obs}
    centres = []
    essais = 0
    while len(centres) < plaques and essais < 4000:
        essais += 1
        x = rnd.uniform(mn.x, mx.x); y = rnd.uniform(mn.y, mx.y)
        h = tirer(Vector((x, y, ztop)), Vector((0, 0, -1)))
        if not h or h[2].z < pente: continue
        if noise.noise(h[1] * echelle + decal) < bruit: continue
        if any((h[1] - c).length < ecart for c in centres): continue
        centres.append(h[1])
        # une plaque : un gros coussinet au centre, d'autres autour, plus petits vers le bord
        taille_p = rnd.uniform(*taille)
        for k in range(rnd.randint(9, 15)):
            ang = rnd.uniform(0, 6.28); dist = rnd.uniform(0, taille_p * 1.3) * (k / 15) ** 0.5 if k else 0
            q = h[1] + Vector((math.cos(ang) * dist, math.sin(ang) * dist, 0))
            hh = tirer(q + Vector((0, 0, 0.4)), Vector((0, 0, -1)), 0.8)
            if not hh or hh[2].z < 0.2: continue
            poser(hh[1], hh[2], hh[0], taille_p * rnd.uniform(0.6, 1.0) * (1 - dist / (taille_p * 2.2)), 0.3)
        # coulée : la mousse descend sur le flanc le plus proche, en coussinets de plus en plus petits
        if rnd.random() < 0.6:
            ang = rnd.uniform(0, 6.28); d = Vector((math.cos(ang), math.sin(ang), 0))
            p = h[1]
            for k in range(4):
                p = p + d * taille_p * 0.5 + Vector((0, 0, -0.06))
                hh = tirer(p + d * 0.3 + Vector((0, 0, 0.05)), -d, 0.6)
                if not hh: break
                poser(hh[1], hh[2], hh[0], taille_p * (0.75 - k * 0.13), 0.25)
                p = hh[1]
    for o, l in par_objet.items():
        if not l: continue
        t = objet(o.name + "_Mousse", fusionner(*l), o.parent)
        t.matrix_parent_inverse = o.matrix_parent_inverse
        t.location = o.location; t.rotation_euler = o.rotation_euler
        lisser(t, 80)
        peindre(t, case, clair=0.3, sombre=0.95)


def tube(a, c, b, r0, r1, n=12, pas=8):
    """Cylindre courbé de a à b (courbe de Bézier passant près de c), rayon r0 -> r1, bouts fermés et arrondis."""
    a, c, b = Vector(a), Vector(c), Vector(b)
    pts = [(1 - t) ** 2 * a + 2 * (1 - t) * t * c + t * t * b for t in (i / pas for i in range(pas + 1))]
    bm = bmesh.new()
    anneaux = []
    haut = Vector((0, 0, 1))
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, pas)] - pts[max(i - 1, 0)]).normalized()
        x = d.cross(haut if abs(d.dot(haut)) < 0.9 else Vector((1, 0, 0))).normalized()
        y = d.cross(x)
        r = r0 + (r1 - r0) * i / pas
        anneaux.append([bm.verts.new(p + (x * math.cos(2 * math.pi * k / n) + y * math.sin(2 * math.pi * k / n)) * r) for k in range(n)])
    for u, v in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], v[(k + 1) % n], v[k]))
    for anneau, dirn, r in ((anneaux[0], -(pts[1] - pts[0]).normalized(), r0), (anneaux[-1], (pts[-1] - pts[-2]).normalized(), r1)):
        centre = sum((v.co for v in anneau), Vector()) / n
        bout = bm.verts.new(centre + dirn * r * 0.5)
        for k in range(n): bm.faces.new((anneau[k], anneau[(k + 1) % n], bout))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def mousse_peau(obs, graine=1, seuil=0.55, pente=0.3, echelle=3.0, epaisseur=0.014, exclure=(), case=MOUSSE, finesse=1):
    """Mousse qui épouse les formes : une fine peau prise sur la surface même du modèle (zones tournées vers le haut,
    choisies par un bruit doux), légèrement décollée, dont l'épaisseur s'annule sur les bords (bords fondus).
    exclure : [(centre, rayon)] en coordonnées monde, zones sans mousse (joyau, yeux...)."""
    from mathutils import noise
    decal = Vector((graine * 3.7, graine * 1.3, graine * 2.9))
    bpy.context.view_layer.update()
    for o in obs:
        mw = o.matrix_world; n3 = mw.to_3x3()
        bm = bmesh.new(); bm.from_mesh(o.data)
        bm.normal_update()
        def score(v):
            p = mw @ v.co
            if any((p - Vector(c)).length < r for c, r in exclure): return -9
            nz = (n3 @ v.normal).normalized().z
            if nz < pente - 0.25: return -9
            b = noise.noise(p * echelle + decal) + 0.5 * noise.noise(p * echelle * 2.3 + decal)
            return nz * 0.8 + b
        # on garde les faces candidates, affinées pour un contour plus doux
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(score(v) > seuil - 0.2 for v in f.verts)], context='FACES')
        if not bm.faces: bm.free(); continue
        for _ in range(finesse):
            bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=1, use_grid_fill=True, smooth=0.0)
        bm.normal_update()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(score(v) > seuil for v in f.verts)
                                   or (n3 @ f.normal).normalized().z < pente - 0.1], context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        if not bm.faces: bm.free(); continue
        bord = {v for e in bm.edges if e.is_boundary for v in e.verts}
        # épaisseur : nulle sur le bord, pleine au cœur (deux anneaux de transition)
        anneau1 = {o2 for v in bord for e in v.link_edges for o2 in [e.other_vert(v)] if o2 not in bord}
        for v in bm.verts:
            k = 0.0 if v in bord else (0.5 if v in anneau1 else 1.0)
            v.co += v.normal * (epaisseur * k * (0.75 + 0.5 * noise.noise((mw @ v.co) * 9 + decal)) + 0.002)
        me = bpy.data.meshes.new(o.name + "_Mousse"); bm.to_mesh(me); bm.free()
        t = bpy.data.objects.new(o.name + "_Mousse", me)
        bpy.context.scene.collection.objects.link(t)
        t.parent = o.parent; t.matrix_parent_inverse = o.matrix_parent_inverse
        t.location = o.location; t.rotation_euler = o.rotation_euler
        lisser(t, 70)
        peindre(t, case, clair=0.3, sombre=0.95)


def materiau_feu(force=0.9):
    """Palette + émission par la même palette : le feu brille de ses propres couleurs."""
    m = bpy.data.materials.get("feu")
    if m: return m
    m = materiau().copy(); m.name = "feu"
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
    nt.links.new(img.outputs[0], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = force
    return m


def tour(profil, n=16, fermer_bas=True, fermer_haut=True, ry=1.0):
    """Pièce tournée : profil = [(rayon, z), ...] de bas en haut ; rayon 0 = pôle."""
    bm = bmesh.new()
    anneaux = []
    for r, z in profil:
        if r <= 0: anneaux.append([bm.verts.new((0, 0, z))])
        else: anneaux.append([bm.verts.new((math.cos(2 * math.pi * k / n) * r, math.sin(2 * math.pi * k / n) * r * ry, z)) for k in range(n)])
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n):
            if len(u) == 1: bm.faces.new((u[0], w[(k + 1) % n], w[k]))
            elif len(w) == 1: bm.faces.new((u[k], u[(k + 1) % n], w[0]))
            else: bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    if fermer_bas and len(anneaux[0]) > 1: bm.faces.new(list(reversed(anneaux[0])))
    if fermer_haut and len(anneaux[-1]) > 1: bm.faces.new(anneaux[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def flamme(r=0.25, h=0.8, n=8, niveaux=2, dos=0.14):
    """Flamme souple (même dessin que l'élémentaire) : bas rond, couronne de langues sur deux étages, pointe
    recourbée vers +y. Base en z = 0, hauteur ~h."""
    bm = bmesh.new()
    k_r, k_h = r / 0.27, h / 0.98
    def anneau(z, rr, dy=0.0):
        return [bm.verts.new((math.sin(2 * math.pi * k / n) * rr * k_r, (-math.cos(2 * math.pi * k / n) * rr * 0.9 + dy) * k_r, z * k_h))
                for k in range(n)]
    def couronne(h_l, r_l, h_c, r_c, dy):
        a = []
        for k in range(n):
            t = 2 * math.pi * k / n
            langue = k % 2 == 0
            hh = h_l * (1 + 0.12 * (1 - math.cos(t)) / 2) if langue else h_c
            rr = r_l if langue else r_c
            a.append(bm.verts.new((math.sin(t) * rr * k_r, (-math.cos(t) * rr * 0.9 + dy) * k_r, hh * k_h)))
        return a
    an = [anneau(0.0, 0.16), anneau(0.08, 0.25), anneau(0.24, 0.27, 0.01), anneau(0.38, 0.2, 0.04),
          couronne(0.52, 0.19, 0.44, 0.13, 0.06 * dos / 0.14), couronne(0.68, 0.17, 0.46, 0.04, 0.09 * dos / 0.14)]
    for u, w in zip(an, an[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    bm.faces.new(list(reversed(an[0])))
    p = bm.verts.new((0, dos * k_r, 0.86 * k_h))
    for k in range(n): bm.faces.new((an[-1][k], an[-1][(k + 1) % n], p))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return adoucie(bm, niveaux)


def mousse_nappes(cible, nappes, graine=1, epaisseur=0.014, case=MOUSSE, boite=None, segs=36, rangs=7, facettes=False, coulure=9.0):
    """Mousse pour les blocs à grandes faces planes : des nappes au contour souple (bruit sur le rayon) posées sur le
    dessus, qui débordent et coulent sur les flancs (pliées sur l'arête puis plaquées sur la surface).
    nappes : [((x, y), rayon)] ; boite = (demi_x, demi_y, z_dessus) du bloc, repère de l'objet cible."""
    from mathutils import noise
    hx, hy, zt = boite
    bms = []
    for i, ((cx, cy), R) in enumerate(nappes):
        bm = bmesh.new()
        decal = Vector((graine * 3.1 + i * 7.7, graine * 1.7, i * 2.3))
        centre = bm.verts.new((cx, cy, zt))
        anneaux = []
        for j in range(1, rangs + 1):
            rho = j / rangs
            a = []
            for k in range(segs):
                t = 2 * math.pi * k / segs
                d = Vector((math.cos(t), math.sin(t), 0))
                rr = R * (1 + 0.38 * noise.noise(d * 1.3 + decal) + 0.15 * noise.noise(d * 3.1 + decal)) * rho
                x, y = cx + d.x * rr, cy + d.y * rr
                o = min(coulure, max(abs(x) - hx, abs(y) - hy, 0.0))                      # débord : la nappe coule sur le flanc
                x = max(-hx, min(hx, x)); y = max(-hy, min(hy, y))
                v = bm.verts.new((x, y, zt - o))
                a.append(v)
            anneaux.append(a)
        for k in range(segs): bm.faces.new((centre, anneaux[0][k], anneaux[0][(k + 1) % segs]))
        for u, w in zip(anneaux, anneaux[1:]):
            for k in range(segs): bm.faces.new((u[k], w[k], w[(k + 1) % segs], u[(k + 1) % segs]))
        bms.append(bm)
    bm = fusionner(*bms)
    ob = objet(cible.name + "_Mousse", bm, cible.parent)
    m = ob.modifiers.new("plaque", 'SHRINKWRAP'); m.target = cible; m.wrap_method = 'NEAREST_SURFACEPOINT'
    m.offset = 0.003
    appliquer(ob)
    # épaisseur : nulle au bord, pleine au centre
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.normal_update()
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        if v.is_boundary: continue
        k = 1.0 if all(not e.other_vert(v).is_boundary for e in v.link_edges) else 0.45
        v.co += v.normal * epaisseur * k * (1.0 if facettes else 0.75 + 0.5 * noise.noise(v.co * 9))
    bm.to_mesh(ob.data); bm.free()
    if facettes: plat(ob)
    else: lisser(ob, 70)
    peindre(ob, case, clair=0.3, sombre=0.95)
    return ob


def sauver_blend(chemin):
    """Fichier .blend autonome : sans les murs d'aperçu, palette empaquetée dedans."""
    for o in [o for o in bpy.context.scene.objects if o.name.startswith("Contexte")]: bpy.data.objects.remove(o)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=chemin, compress=True)
