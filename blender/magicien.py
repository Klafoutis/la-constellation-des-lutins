# Magicien de l'étage 1 (boss, phase 2) : frère mal-aimé de la magicienne, caché dans le dragon de pierre.
# Style imposé par Roman : celui des personnages KayKit (Character Pack Adventurers, CC0). On part donc du mage KayKit
# (maillage, squelette et animations, domaine public) et on en fait notre magicien :
#  - sans chapeau, sans chignon : longs cheveux noirs bleutés (grosse masse pleine dans le dos, deux mèches devant) ;
#  - manteau et cape bleu nuit, ceinture d'argent, étoiles et constellations brodées d'argent (géométrie) ;
#  - dague fine (celle du pack, recolorée) dans la main droite ; l'étoile volée flotte au-dessus de la main gauche
#    (objet « Etoile », placé et animé dans Unity par EtoileMagicien) ;
#  - clips choisis et renommés pour le combat (Attente, Course, Sol, Invocation, Dague1-3, Apparition, Mort).
# Le pack (git clone https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) est attendu dans
# KAYKIT (variable d'environnement) ou dans ../../kaykit/adv par rapport à ce dossier.
# Usage : blender -b --factory-startup -P magicien.py -- apercu.png [visage|candidats] [sortie.fbx|sortie.mp4]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
import lib_lutins as L
from lib_lutins import transformer as T, sphere, tube
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ECHELLE = 0.64
ICI = os.path.dirname(os.path.abspath(__file__))
SORTIE = next((a for a in args if a.endswith(".png")), ICI + "/magicien.png")
KAYKIT = os.environ.get("KAYKIT") or os.path.join(os.path.dirname(os.path.dirname(ICI)), "kaykit", "adv")
PACK = KAYKIT + "/addons/kaykit_character_pack_adventures"
ATLAS = os.path.dirname(ICI) + "/unity-project/Assets/Modeles/Etage1/Magicien_Atlas.png"

L.reset()
bpy.ops.import_scene.gltf(filepath=PACK + "/Characters/gltf/Mage.glb")
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
arm.name = "Magicien"
baguette = bpy.data.objects["1H_Wand"]
attache = (baguette.parent_bone, baguette.matrix_parent_inverse.copy(), baguette.location.copy(),
           baguette.rotation_mode, baguette.rotation_quaternion.copy(), baguette.rotation_euler.copy())
for n in ("Mage_Hat", "1H_Wand", "2H_Staff", "Spellbook", "Spellbook_open", "Icosphere"):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
mat = bpy.data.materials["mage_texture"]
tex = mat.node_tree.nodes["Image Texture"].image
CORPS = ["Mage_Head", "Mage_Body", "Mage_ArmLeft", "Mage_ArmRight", "Mage_LegLeft", "Mage_LegRight", "Mage_Cape"]


def case_uv(col, lig, k=0.05, cote=0.35):
    """UV dans une case de la palette KayKit (8 x 4) : k = 0 haut (clair) -> 1 bas (sombre)."""
    return ((col + cote) / 8, 1 - (lig + 0.04 + k * 0.92) / 4)


# ================= Palette : on recolore les cases du mage (dégradés conservés) =================
px = np.array(tex.pixels[:], np.float32).reshape(tex.size[1], tex.size[0], 4)


def recolorer(col, lig, clair, sombre):
    """Remplace la teinte d'une case en gardant ses nuances (dégradé, bande claire) : luminance -> clair..sombre."""
    W, Hh = tex.size[0] // 8, tex.size[1] // 4
    y0 = tex.size[1] - (lig + 1) * Hh                      # ligne 0 = haut de l'image = bas du tableau Blender
    bloc = px[y0:y0 + Hh, col * W:(col + 1) * W, :3]
    lum = bloc @ np.array([0.3, 0.59, 0.11], np.float32)
    t = (lum - lum.min()) / max(lum.max() - lum.min(), 1e-4)
    px[y0:y0 + Hh, col * W:(col + 1) * W, :3] = np.array(sombre) + t[..., None] * (np.array(clair) - np.array(sombre))


recolorer(0, 1, (0.23, 0.28, 0.55), (0.04, 0.05, 0.14))      # manteau : bleu nuit
recolorer(2, 1, (0.26, 0.2, 0.5), (0.06, 0.04, 0.15))        # cape : violet nuit
recolorer(1, 0, (0.16, 0.18, 0.32), (0.015, 0.017, 0.05))    # cheveux : noir bleuté
recolorer(5, 0, (0.92, 0.94, 0.99), (0.42, 0.45, 0.55))      # ceinture : argent
recolorer(2, 2, (0.55, 0.62, 0.95), (0.12, 0.14, 0.35))      # bourse : bleu
recolorer(3, 2, (0.32, 0.2, 0.26), (0.08, 0.05, 0.07))       # bottes : cuir sombre
tex.pixels = px.ravel()
tex.filepath_raw = ATLAS; tex.file_format = 'PNG'; tex.save()


# ================= Tête : plus de chignon, longs cheveux =================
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



def peindre(ob, col, lig, z0, z1):
    """UV des nouvelles pièces : une case, dégradé par la hauteur (clair en haut)."""
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            z = (ob.matrix_world @ me.vertices[me.loops[li].vertex_index].co).z
            uv[li].uv = case_uv(col, lig, min(1, max(0, (z1 - z) / (z1 - z0))))
    me.materials.clear(); me.materials.append(mat)


def lier_os(ob, poids):
    """Groupes de sommets : poids(position) -> {os: poids}."""
    for v in ob.data.vertices:
        for n, w in poids(ob.matrix_world @ v.co).items():
            if w <= 1e-3: continue
            g = ob.vertex_groups.get(n) or ob.vertex_groups.new(name=n)
            g.add([v.index], w, 'REPLACE')


def joindre(cible, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    cible.select_set(True)
    bpy.context.view_layer.objects.active = cible
    bpy.ops.object.join()


def cases(ile, lay):
    return {(int(l[lay].uv.x * 8), int((1 - l[lay].uv.y) * 4)) for v in ile for l in v.link_loops}


def garder_iles(ob, garder):
    """Ne garde que les îles de sommets (pièces séparées) pour lesquelles garder(ile, cases, mw) est vrai."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    lay = bm.loops.layers.uv.active
    mw = ob.matrix_world
    for ile in iles(bm):
        if not garder(ile, cases(ile, lay), [mw @ v.co for v in ile]):
            bmesh.ops.delete(bm, geom=ile, context='VERTS')
    bm.to_mesh(ob.data); bm.free()


def est_sourcil(c, ps):
    return c == {(1, 0)} and max(p.z for p in ps) < 1.8 and min(p.y for p in ps) < -0.29 and min(p.z for p in ps) > 1.6


# tête du mage : visage, oreilles et sourcils gardés ; casque de cheveux, raie et chignon retirés
tete = bpy.data.objects["Mage_Head"]
garder_iles(tete, lambda ile, c, ps: not ((1, 1) in c or ((1, 0) in c and not est_sourcil(c, ps))))

# cheveux du voleur KayKit (même tête de base) : casque plein qui couvre tout le crâne, carré jusqu'à la mâchoire,
# mèches devant le visage ; on les allonge dans le dos pour en faire de longs cheveux.
avant = set(bpy.data.objects); actions = set(bpy.data.actions)
bpy.ops.import_scene.gltf(filepath=PACK + "/Characters/gltf/Rogue.glb")
source = next(o for o in bpy.data.objects if o not in avant and o.name.startswith("Rogue_Head"))
cheveux = bpy.data.objects.new("Cheveux", source.data.copy())
sc.collection.objects.link(cheveux)
cheveux.matrix_world = source.matrix_world.copy()
for o in [o for o in bpy.data.objects if o not in avant and o is not cheveux]: bpy.data.objects.remove(o)
for x in [x for x in bpy.data.actions if x not in actions]: bpy.data.actions.remove(x)
cheveux.vertex_groups.clear()
garder_iles(cheveux, lambda ile, c, ps: c == {(1, 0)} and not est_sourcil(c, ps))
me = cheveux.data
me.transform(cheveux.matrix_world); cheveux.matrix_world = Matrix()
me.materials.clear(); me.materials.append(mat)
HAUT, LONGUEUR = 1.62, 1.8                       # au-dessous de HAUT, le dos s'étire (bas du carré 1,17 -> ~0,82)


def lisse(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


for v in me.vertices:
    s = lisse(-0.14, 0.08, v.co.y)               # 0 devant (mèches du visage), 1 dans le dos
    if v.co.z < HAUT:
        dz = (HAUT - v.co.z) * (LONGUEUR - 1) * s
        v.co.z -= dz
        v.co.y += dz * 0.12                      # suit la pente du dos et de la cape
lier_os(cheveux, lambda p: {"head": max(lisse(1.0, 1.4, p.z), 1 - lisse(-0.14, 0.08, p.y)) ,
                            "chest": 1 - max(lisse(1.0, 1.4, p.z), 1 - lisse(-0.14, 0.08, p.y))})
joindre(tete, [cheveux])


# ================= Broderies d'argent : étoiles et constellations sur le manteau et la cape =================
def broder(cible, motifs, liens, depuis):
    """motifs : [(x, z, rayon, branches)] posés par un rayon venant de `depuis` (+1 : derrière, -1 : devant)."""
    dg = bpy.context.evaluated_depsgraph_get()
    arbre = BVHTree.FromObject(cible, dg)
    mw = cible.matrix_world; mi = mw.inverted()
    pieces, centres = [], []
    for x, z, r, b in motifs:
        o = mi @ Vector((x, depuis * 2.0, z)); d = mi.to_3x3() @ Vector((0, -depuis, 0))
        p, n, _, _ = arbre.ray_cast(o, d)
        if p is None: centres.append(None); continue
        p = mw @ p; n = (mw.to_3x3() @ n).normalized()
        if n.y * depuis < 0: n = -n
        e = L.etoile(r, r * (0.45 if b == 5 else 0.3), 0.006, b)          # étoile dans le plan xz, face -y
        q = Vector((0, -1, 0)).rotation_difference(n)
        bmesh.ops.transform(e, matrix=Matrix.Translation(p + n * 0.004) @ q.to_matrix().to_4x4(), verts=e.verts)
        pieces.append(e); centres.append((p, n))
    for a, b in liens:                                  # fils d'argent entre les étoiles d'une constellation
        if centres[a] is None or centres[b] is None: continue
        (pa, na), (pb, nb) = centres[a], centres[b]
        n = (na + nb).normalized()
        cote = (pb - pa).cross(n).normalized() * 0.006
        fil = bmesh.new()
        vs = [fil.verts.new(p) for p in (pa + n * 0.003 - cote, pb + n * 0.003 - cote, pb + n * 0.003 + cote, pa + n * 0.003 + cote)]
        f = fil.faces.new(vs)
        fil.normal_update()
        if f.normal.dot(n) < 0: f.normal_flip()
        pieces.append(fil)
    ob = L.objet("Broderie", L.fusionner(*pieces))
    me = ob.data; me.uv_layers.new(name="UVMap")
    for l in me.uv_layers.active.data: l.uv = case_uv(3, 0, 0.02)
    me.materials.append(mat)
    return ob


corps = bpy.data.objects["Mage_Body"]
cape = bpy.data.objects["Mage_Cape"]
devant_ = broder(corps, [(-0.27, 1.06, 0.045, 5), (0.3, 1.12, 0.03, 4), (0.21, 0.98, 0.022, 4),
                         (-0.31, 0.6, 0.032, 4), (-0.18, 0.5, 0.045, 5), (-0.05, 0.56, 0.026, 4),
                         (0.17, 0.62, 0.03, 4), (0.3, 0.5, 0.04, 5)],
                 [(3, 4), (4, 5), (6, 7)], -1)
kd = KDTree(len(corps.data.vertices))                   # poids : ceux du sommet du manteau le plus proche
for v in corps.data.vertices: kd.insert(corps.matrix_world @ v.co, v.index)
kd.balance()
noms = {g.index: g.name for g in corps.vertex_groups}
for v in devant_.data.vertices:
    _, i, _ = kd.find(devant_.matrix_world @ v.co)
    for g in corps.data.vertices[i].groups:
        gr = devant_.vertex_groups.get(noms[g.group]) or devant_.vertex_groups.new(name=noms[g.group])
        gr.add([v.index], g.weight, 'REPLACE')
joindre(corps, [devant_])
dos = broder(cape, [(-0.28, 1.02, 0.05, 5), (-0.12, 0.88, 0.03, 4), (0.05, 0.95, 0.038, 4), (0.22, 0.8, 0.055, 5),
                    (0.12, 0.6, 0.03, 4), (-0.2, 0.45, 0.045, 5), (-0.02, 0.32, 0.028, 4), (0.27, 0.3, 0.035, 4),
                    (-0.33, 0.72, 0.022, 4)],
            [(0, 1), (1, 2), (2, 3), (3, 4), (5, 6), (6, 7)], 1)
joindre(cape, [dos])

# ================= Dague du pack (main droite), recolorée dans notre palette =================
avant = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=PACK + "/Assets/gltf/dagger.gltf")
dg_ = next(o for o in bpy.data.objects if o not in avant and o.type == 'MESH')
for o in [o for o in bpy.data.objects if o not in avant and o is not dg_]: bpy.data.objects.remove(o)
dg_.name = "Dague"
img = dg_.data.materials[0].node_tree.nodes["Image Texture"].image
rog = np.array(img.pixels[:], np.float32).reshape(img.size[1], img.size[0], 4)
uvd = dg_.data.uv_layers.active.data
for p in dg_.data.polygons:                    # chaque face : lame d'argent ou poignée bleu nuit selon sa couleur
    u = sum(uvd[l].uv.x for l in p.loop_indices) / p.loop_total; v = sum(uvd[l].uv.y for l in p.loop_indices) / p.loop_total
    c = rog[min(int(v * img.size[1]), img.size[1] - 1), min(int(u * img.size[0]), img.size[0] - 1), :3]
    lum = float(c @ np.array([0.3, 0.59, 0.11]))
    case = (3, 0) if lum > 0.45 else (0, 1)
    k = 0.1 if lum > 0.6 else 0.6
    for l in p.loop_indices: uvd[l].uv = case_uv(*case, k)
dg_.data.materials.clear(); dg_.data.materials.append(mat)
dg_.parent = arm; dg_.parent_type = 'BONE'; dg_.parent_bone = attache[0]
dg_.matrix_parent_inverse = attache[1]; dg_.location = attache[2]
dg_.rotation_mode = attache[3]; dg_.rotation_quaternion = attache[4]; dg_.rotation_euler = attache[5]
dg_.scale = (0.55, 0.55, 0.72)                  # plus fine que celle du voleur

# ================= Étoile volée (placée dans Unity au-dessus de la main gauche) =================
a = L.etoile(0.12, 0.054, 0.045); b = L.etoile(0.12, 0.054, 0.045)
bmesh.ops.transform(b, matrix=Matrix.Diagonal((1, -1, 1, 1)), verts=b.verts); bmesh.ops.reverse_faces(b, faces=b.faces)
etoile = L.objet("Etoile", L.fusionner(a, b))
etoile.data.uv_layers.new(name="UVMap")
for l in etoile.data.uv_layers.active.data: l.uv = case_uv(0, 3, 0.1)     # jaune doré de la palette
etoile.data.materials.append(mat)
cst = etoile.constraints.new("COPY_LOCATION"); cst.target = arm; cst.subtarget = "hand.l"
etoile.location = (0, 0, 0.3)
cst.use_offset = True

# ================= Clips du combat =================
CLIPS = {"Attente": "Idle", "Course": "Running_A", "Sol": "Spellcast_Shoot", "Invocation": "Spellcast_Raise",
         "Dague1": "1H_Melee_Attack_Slice_Diagonal", "Dague2": "1H_Melee_Attack_Slice_Horizontal",
         "Dague3": "1H_Melee_Attack_Stab", "Apparition": "Lie_StandUp", "Mort": "Death_A"}
garder = {}
for nom, src in CLIPS.items():
    act = bpy.data.actions.get(src + "_Rig")
    if act is None: print("CLIP ABSENT", src); continue
    act = act.copy(); act.name = nom; act.use_fake_user = True
    garder[nom] = act
sc.render.fps = 24

# ================= Silhouette élancée (Roman) : jambes et buste allongés, corps affiné, tête un peu réduite =================
JAMBES, BUSTE, TETE, FIN = 1.3, 1.12, 0.92, 0.9     # étirements verticaux, réduction de la tête, finesse du corps
Z_HANCHE, Z_COU = 0.55, 1.25


def lisse_(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def etirer(p):
    """Position de repos -> position élancée (mêmes formes KayKit, proportions changées)."""
    z = p.z
    if z < Z_HANCHE: nz = z * JAMBES
    elif z < Z_COU: nz = Z_HANCHE * JAMBES + (z - Z_HANCHE) * BUSTE
    else: nz = Z_HANCHE * JAMBES + (Z_COU - Z_HANCHE) * BUSTE + (z - Z_COU) * TETE
    k = FIN + (TETE - FIN) * lisse_(1.2, 1.35, z)   # largeur : corps affiné, tête réduite (raccord au cou)
    return Vector((p.x * k, p.y * k, nz))


for n in CORPS:
    ob = bpy.data.objects[n]; mw = ob.matrix_world; mi = mw.inverted()
    for v in ob.data.vertices: v.co = mi @ etirer(mw @ v.co)
    if n == "Mage_Body":                         # manteau plus long : l'ourlet descend vers les genoux
        bas = Z_HANCHE * JAMBES
        for v in ob.data.vertices:
            p = mw @ v.co
            if p.z < bas: p.z = bas - (bas - p.z) * 1.6; v.co = mi @ p
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
mw = arm.matrix_world; mi = mw.inverted()
for b in arm.data.edit_bones:
    b.head = mi @ etirer(mw @ b.head); b.tail = mi @ etirer(mw @ b.tail)
bpy.ops.object.mode_set(mode='OBJECT')
for act in garder.values():                      # déplacements du bassin (sauts, chutes) à l'échelle des jambes
    for fc in act.fcurves:
        if fc.data_path in ('pose.bones["hips"].location', 'pose.bones["root"].location'):
            for k in fc.keyframe_points:
                k.co.y *= JAMBES; k.handle_left.y *= JAMBES; k.handle_right.y *= JAMBES


def poser(act, f):
    arm.animation_data.action = act
    sc.frame_set(int(f))


# ================= Sorties =================
fbx = next((a for a in args if a.endswith(".fbx")), None)
mp4 = next((a for a in args if a.endswith(".mp4")), None)
print("TRIANGLES", L.triangles())
if fbx:
    etoile.constraints.clear(); etoile.location = (0, 0, 0)
    for x in list(bpy.data.actions):
        if x.name not in garder: bpy.data.actions.remove(x)
    arm.animation_data.action = garder["Attente"]
    bpy.ops.object.select_all(action='DESELECT')
    for o in [arm, dg_, etoile] + [bpy.data.objects[n] for n in CORPS]: o.select_set(True)
    # KayKit mesure 2,2 m : ramené à ~1,55 m (un peu plus grand qu'un lutin, 1,2 m)
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, global_scale=ECHELLE,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Y', axis_up='Z',
                             bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=False,
                             add_leaf_bones=False, use_armature_deform_only=True, armature_nodetype='NULL',
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')
elif mp4:
    import lib_video as V
    V.clips(mp4, arm, [(n, garder[n]) for n in CLIPS if n in garder], centre=(0, 0, 1.18), rayon=1.45,
            controle=[30, 75, 125, 170, 215, 255, 300, 350, 400] if "controle" in args else None)
else:
    poser(garder["Attente"], 0)
    if "cheveux" in args:
        L.apercu(SORTIE, taille=420, yaw=30, pitch=25, vues=4, cadre=((0, 0.05, 1.7), 0.75))
    elif "visage" in args:
        L.apercu(SORTIE, taille=480, yaw=15, pitch=6, cadre=((0, -0.1, 1.84), 0.62))
    else:
        L.apercu(SORTIE, taille=360, yaw=20, pitch=10, vues=4, cadre=((0, 0, 1.22), 1.4))
