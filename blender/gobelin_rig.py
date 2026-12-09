# Squelette, poids et animations communs aux gobelins de l'étage 2 (êtres vivants : vraie armature + clips exportés
# dans le FBX, joués par un Animator dans Unity).
# Les modèles sont construits face à -y (comme les statues) ; à l'habillage, tout passe par G (demi-tour autour de z)
# pour que le FBX regarde vers +z dans Unity (même réglage d'import que les autres modèles : bakeAxisConversion).
# Les rotations des poses s'écrivent dans les axes du MODÈLE, en degrés, os par os, relatives au parent :
#   +X = basculer vers l'avant (le haut part vers -y), +Y = pencher le haut vers +x (sa gauche), +Z = tourner vers +x (sa gauche).
#   Bras / jambes pendants : -X = lever vers l'avant, +X = vers l'arrière ; bras gauche (x > 0) écarté = -Y, bras droit = +Y.
import bpy, math, os
from mathutils import Vector, Matrix, Quaternion, Euler

G = Matrix.Rotation(math.pi, 4, 'Z')
GQ = G.to_quaternion()
FPS = 30


def os_gobelin(H, EP, CO, PO, HA, GE, CH, oreille_bout, k=1.0, colonne=None, pieds=None):
    """Liste (nom, tête, queue, parent) dans le repère du modèle. Le modèle regarde -y : sa droite (D) est en x < 0, sa gauche (G) en x > 0.
    k = échelle de la tête ; colonne = 4 points (bassin, ventre, torse, base du cou) ; pieds = bout de chaque pied."""
    v = Vector
    if colonne is None:
        colonne = [v((0, 0, 0.4)), v((0, -0.02, 0.5)), v((0, -0.03, 0.6)), v((0, -0.06, 0.7))]
    if pieds is None:
        pieds = {s: v((s * 0.115, -0.17, 0.03)) for s in (-1, 1)}
    c0, c1, c2, c3 = [v(p) for p in colonne]
    cou = H + v((0, 0.03, -0.1)) * k
    L = [("Racine", (0, 0, 0), (0, 0, 0.15 * k), None),
         ("Bassin", tuple(c0), tuple(c1), "Racine"),
         ("Ventre", tuple(c1), tuple(c2), "Bassin"),
         ("Torse", tuple(c2), tuple(c3), "Ventre"),
         ("Cou", tuple(c3 + v((0, 0.01, -0.02)) * k), tuple(cou), "Torse"),
         ("Tete", tuple(cou), tuple(H + v((0, 0, 0.16)) * k), "Cou")]
    for s, c in ((-1, "D"), (1, "G")):
        L += [("Oreille" + c, tuple(H + v((s * 0.14, 0.02, 0.02)) * k), tuple(oreille_bout[s]), "Tete"),
              ("Bras" + c, tuple(EP[s]), tuple(CO[s]), "Torse"),
              ("AvantBras" + c, tuple(CO[s]), tuple(PO[s]), "Bras" + c),
              ("Main" + c, tuple(PO[s]), tuple(PO[s] + v((0, -0.02, -0.09)) * k), "AvantBras" + c),
              ("Cuisse" + c, tuple(HA[s]), tuple(GE[s]), "Bassin"),
              ("Jambe" + c, tuple(GE[s]), tuple(CH[s]), "Cuisse" + c),
              ("Pied" + c, tuple(CH[s]), tuple(pieds[s]), "Jambe" + c)]
    return L


def squelette(nom, os_def):
    arm = bpy.data.armatures.new(nom)
    ob = bpy.data.objects.new(nom, arm)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, t, q, p in os_def:
        eb = arm.edit_bones.new(n)
        eb.head = G @ Vector(t); eb.tail = G @ Vector(q); eb.roll = 0
        if p: eb.parent = arm.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in ob.pose.bones: pb.rotation_mode = 'QUATERNION'
    return ob


def _dist_segment(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length


def habiller(corps, arm, os_def, regle=None, marge=0.04, forces=None):
    """Passe le maillage dans le repère d'export, crée les groupes et les poids (os le plus proche, fondu sur
    `marge` m entre os voisins). regle(position_modele) -> liste d'os permis ou None (tous)."""
    corps.data.transform(G)
    noms = [o[0] for o in os_def if o[0] != "Racine"]
    segs = {o[0]: (G @ Vector(o[1]), G @ Vector(o[2])) for o in os_def}
    groupes = {n: corps.vertex_groups.new(name=n) for n in noms}
    Gi = G.inverted()
    for v in corps.data.vertices:
        permis = (forces or {}).get(v.index) or (regle(Gi @ v.co) if regle else None) or noms
        d = {n: _dist_segment(v.co, *segs[n]) for n in permis}
        dmin = min(d.values())
        w = {n: (1 - (x - dmin) / marge) ** 2 for n, x in d.items() if x < dmin + marge}
        tot = sum(w.values())
        for n, x in w.items(): groupes[n].add([v.index], x / tot, 'REPLACE')
    corps.parent = arm
    m = corps.modifiers.new("Squelette", 'ARMATURE'); m.object = arm


def tenir(objet, arm, os_nom):
    """Accroche un objet rigide (arme) à un os, sans le déplacer (objet construit dans le repère du modèle)."""
    objet.parent = None
    mw = G @ objet.matrix_world
    objet.parent = arm; objet.parent_type = 'BONE'; objet.parent_bone = os_nom
    bpy.context.view_layer.update()
    objet.matrix_world = mw


ECHELLE_LOC = 1.0     # multiplie les déplacements (Racine, Bassin) des poses : gobelins plus grands


class Clip:
    """Une action : des poses complètes clés par clés (les os non cités reviennent au repos)."""
    def __init__(self, arm, nom, fin):
        self.arm = arm
        self.act = bpy.data.actions.new(nom); self.act.use_fake_user = True
        self.act.frame_range = (0, fin)
        arm.animation_data_create(); arm.animation_data.action = self.act
        self.repos = {pb.name: pb.bone.matrix_local.to_quaternion() for pb in arm.pose.bones}

    def pose(self, f, rot=None, loc=None, interp=None):
        rot = rot or {}; loc = loc or {}
        for pb in self.arm.pose.bones:
            r = rot.get(pb.name, (0, 0, 0))
            q = Euler([math.radians(a) for a in r], 'XYZ').to_quaternion()
            qa = GQ @ q @ GQ.inverted()
            R = self.repos[pb.name]
            pb.rotation_quaternion = R.inverted() @ qa @ R
            pb.keyframe_insert("rotation_quaternion", frame=f, group=pb.name)
            if pb.name in ("Racine", "Bassin"):
                l = Vector(loc.get(pb.name, (0, 0, 0))) * ECHELLE_LOC
                pb.location = R.inverted() @ (GQ @ l)
                pb.keyframe_insert("location", frame=f, group=pb.name)
        if interp:
            for fc in self.act.fcurves:
                for k in fc.keyframe_points:
                    if abs(k.co.x - f) < 0.01: k.interpolation = interp


# Retard de chaque os sur le mouvement du corps (images) : la tête, les avant-bras, les mains et surtout les oreilles
# suivent avec un temps de retard, ce qui casse l'effet « pose à pose » rigide.
RETARDS = {"Tete": 1, "OreilleG": 3, "OreilleD": 3, "AvantBrasG": 1, "AvantBrasD": 1, "MainG": 1, "MainD": 1,
           "PiedG": 1, "PiedD": 1}


def assouplir(arm, boucles=("Attente", "Marche")):
    """Courbes lisses (tangentes automatiques, sans plateau à chaque clé), puis retard des extrémités.
    Les clips en boucle restent bouclés ; les autres gagnent quelques images à la fin pour que tout se pose."""
    ext = max(RETARDS.values())
    for act in [a for a in bpy.data.actions if a.use_fake_user]:
        boucle = act.name in boucles
        debut, fin = int(act.frame_range[0]), int(act.frame_range[1])
        for fc in act.fcurves:
            for k in fc.keyframe_points:
                k.interpolation = 'BEZIER'
                k.handle_left_type = k.handle_right_type = 'AUTO'
            if boucle: fc.modifiers.new('CYCLES')
            fc.update()
        nouvelles = {}
        for fc in act.fcurves:
            os_ = fc.data_path.split('"')[1] if '"' in fc.data_path else ""
            r = RETARDS.get(os_, 0)
            n = fin if boucle else fin + ext
            vals = []
            for t in range(debut, n + 1):
                u = t - r
                if not boucle: u = min(max(u, debut), fin)
                vals.append(fc.evaluate(u))
            nouvelles[fc] = vals
        for fc, vals in nouvelles.items():
            for m in list(fc.modifiers): fc.modifiers.remove(m)
            fc.keyframe_points.clear()
            fc.keyframe_points.add(len(vals))
            for i, v in enumerate(vals):
                k = fc.keyframe_points[i]
                k.co = (debut + i, v); k.interpolation = 'LINEAR'
            fc.update()
        if not boucle: act.frame_range = (debut, fin + ext)


def fusion(*dicos):
    """Additionne des poses partielles {os: (x, y, z)}."""
    out = {}
    for d in dicos:
        for k, v in d.items():
            o = out.get(k, (0, 0, 0)); out[k] = tuple(a + b for a, b in zip(o, v))
    return out


def exporter(chemin, objets):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objets: o.select_set(True)
    bpy.context.scene.render.fps = FPS
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Y', axis_up='Z',
                             bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=False,
                             add_leaf_bones=False, use_armature_deform_only=False, armature_nodetype='NULL',
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')


def planche(chemin, arm, images, taille=230, colonnes=6, cadre=((0, 0, 0.5), 0.72), yaw=225, pitch=30):
    """Rendu des poses [(action, image)] en planche (le modèle regarde +y après G : yaw 225 = vu de face-côté)."""
    import lib_lutins as L
    import numpy as np
    fichiers = []
    for i, (act, f) in enumerate(images):
        arm.animation_data.action = bpy.data.actions[act]
        bpy.context.scene.frame_set(int(f))
        p = chemin.replace(".png", "_%02d.png" % i)
        L.apercu(p, taille=taille, yaw=yaw, pitch=pitch, cadre=cadre)
        fichiers.append(p)
    lignes = (len(fichiers) + colonnes - 1) // colonnes
    out = np.zeros((lignes * taille, colonnes * taille, 4), np.float32); out[..., 3] = 1
    for i, p in enumerate(fichiers):
        im = bpy.data.images.load(p)
        a = np.array(im.pixels[:], np.float32).reshape(taille, taille, 4)
        r, c = divmod(i, colonnes)
        y0 = (lignes - 1 - r) * taille
        out[y0:y0 + taille, c * taille:(c + 1) * taille] = a
        bpy.data.images.remove(im); os.remove(p)
    im = bpy.data.images.new("planche", colonnes * taille, lignes * taille)
    im.pixels = out.ravel()
    im.filepath_raw = chemin; im.file_format = 'PNG'; im.save()
