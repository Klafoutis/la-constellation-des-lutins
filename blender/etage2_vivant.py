# Étage 2 : champignons luisants (cyan) et rat géant, en ombrage lissé.
# Usage : blender -b --factory-startup -P etage2_vivant.py -- <champignons|touffe_petite|touffe_moyenne|touffe_grande|rat>
#         apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0] if args else "champignons"
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
BLEND = next((a for a in args if a.endswith(".blend")), None)

CYAN = (5, 1)       # turquoise : clair en haut, profond en bas
CREME = (0, 3)
TERRE = (4, 0)
BRUN = (4, 0)       # brun du pelage
ROSE = (2, 2)
NOIR = L.NOIR
BLANC = L.BLANC


def peint(o, case, h0=None, h1=None, clair=0.15, sombre=0.85, angle=60):
    L.lisser(o, angle)
    L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o


_lueur = None
def lueur(o, force=0.7):
    """Le chapeau brille de sa propre couleur de palette (émission = palette)."""
    global _lueur
    if _lueur is None:
        _lueur = L.materiau().copy(); _lueur.name = "lueur"
        nt = _lueur.node_tree
        b = nt.nodes["Principled BSDF"]
        img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
        nt.links.new(img.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = force
    o.data.materials.clear(); o.data.materials.append(_lueur)


# ---------- champignons ----------

def chapeau(rayon, haut, conique, n=14):
    """Chapeau tourné : bord roulé, dôme (conique 0 = rond, 1 = pointu), dessous creusé autour du pied."""
    prof = [(rayon * 0.18, -haut * 0.05), (rayon * 0.75, -haut * 0.12), (rayon * 0.97, -haut * 0.08),
            (rayon, 0.0), (rayon * 0.93, haut * 0.3)]
    for k in range(1, 5):
        t = k / 5
        rr = rayon * 0.93 * (1 - t) ** (0.6 + conique * 0.6) if conique else rayon * 0.93 * math.cos(t * math.pi / 2)
        prof.append((max(rr, 0.001), haut * (0.3 + 0.7 * math.sin(t * math.pi / 2) ** (1 - 0.4 * conique))))
    prof.append((0, haut))
    return L.tour(prof, n, True, False)


def parametres(rnd, fin):
    """Dimensions d'un champignon : fin = pied élancé et chapeau en cloche ; sinon trapu à chapeau large."""
    if fin:
        h = rnd.uniform(0.28, 0.48); rp = rnd.uniform(0.045, 0.06)
        rc = rnd.uniform(0.12, 0.16); hc, con = rc * rnd.uniform(0.65, 0.8), rnd.uniform(0.4, 0.7)
    else:
        h = rnd.uniform(0.14, 0.24); rp = rnd.uniform(0.085, 0.11)
        rc = rnd.uniform(0.2, 0.27); hc, con = rc * rnd.uniform(0.45, 0.55), 0.0
    return h, rp, rc, hc, con


def champignon(base, rnd, prm, pench):
    """Un champignon : pied courbe (penché de pench) + chapeau orienté dans l'axe du haut du pied."""
    h, rp, rc, hc, con = prm
    a = Vector(base)
    b = a + Vector((0, 0, h)) + pench
    c = a + Vector((0, 0, h * 0.6)) + pench * 0.1
    pied = L.tube(a, c, b, rp * 1.2, rp * 0.9, n=12, pas=8)
    d = (b - c).normalized()
    ch = chapeau(rc, hc, con)
    q = d.to_track_quat('Z', 'Y')
    M = L.Matrix.Translation(b - d * hc * 0.05) @ q.to_matrix().to_4x4()
    L.bmesh.ops.transform(ch, matrix=M, verts=ch.verts)
    points = []
    for k in range(rnd.randint(2, 4) if not con else rnd.randint(1, 2)):
        t = rnd.uniform(0, 2 * math.pi); r = rc * rnd.uniform(0.3, 0.62)
        z = hc * (0.3 + 0.7 * math.cos(min(1, r / (rc * 0.93)) * math.pi / 2)) if not con else hc * (0.3 + 0.7 * (1 - r / rc))
        s = T(L.sphere(rc * rnd.uniform(0.1, 0.15), 8, 5, 1, 1, 0.45), (math.cos(t) * r, math.sin(t) * r, z + 0.002))
        L.bmesh.ops.transform(s, matrix=M, verts=s.verts)
        points.append(s)
    return pied, ch, points, b.z + hc


def touffe(nom, r, pos, taille, rnd):
    """Touffe sur une butte de terre : taille 0 petite (3), 1 moyenne (5), 2 grande (7 champignons).
    Placement sans chevauchement : les chapeaux (projetés au sol) et les pieds ne se touchent pas."""
    t = L.vide(nom, pos, r)
    nb = (3, 5, 7)[taille]
    ray = (0.32, 0.5, 0.68)[taille]
    prof = [(ray * 1.25, 0.0), (ray * 1.15, 0.04), (ray * 0.85, 0.09), (ray * 0.45, 0.12), (0, 0.13)]
    butte = L.tour(prof, 16, True, True)
    for v in butte.verts:
        a = math.atan2(v.co.y, v.co.x)
        v.co.x *= 1 + 0.1 * math.sin(a * 3 + taille); v.co.y *= 1 + 0.1 * math.cos(a * 2 + taille)
    peint(L.objet("Butte", butte, t), TERRE, 0, 0.13, clair=0.75, sombre=1.0, angle=80)
    pieds, chapeaux, pts, poses = [], [], [], []
    hmax = 0
    for i in range(nb):
        fin = (i % 2 == 1)
        prm = parametres(rnd, fin)
        h, rp, rc = prm[0], prm[1], prm[2]
        for essai in range(80):
            a = rnd.uniform(0, 2 * math.pi)
            d = 0.0 if (i == 0 and essai == 0) else ray * rnd.uniform(0.15, 0.95)
            base = Vector((math.cos(a) * d, math.sin(a) * d, 0))
            dirn = base.normalized() if d > 0.01 else Vector((1, 0, 0))
            pench = dirn * h * (rnd.uniform(0.2, 0.35) if fin else 0.08)
            haut = base + pench
            if all((haut - ph).length > (rc + rcp) * 1.02 and (base - pb).length > (rp + rpp) * 1.6
                   for pb, ph, rcp, rpp in poses):
                break
        else:
            continue
        poses.append((base, haut, rc, rp))
        z = 0.13 * (1 - (d / (ray * 1.25)) ** 2) - 0.015
        pd, ch, p, hh = champignon((base.x, base.y, z), rnd, prm, pench)
        pieds.append(pd); chapeaux.append(ch); pts += p; hmax = max(hmax, hh)
    peint(L.objet("Pieds", L.fusionner(*pieds), t), CREME, 0, hmax, clair=0.1, sombre=0.6)
    o = peint(L.objet("Chapeaux", L.fusionner(*chapeaux), t), CYAN, 0, hmax, clair=0.15, sombre=0.7); lueur(o)
    if pts:
        o = peint(L.objet("Points", L.fusionner(*pts), t), CYAN, 0, hmax, clair=0.0, sombre=0.05); lueur(o, 1.5)
    return t


# ---------- rat ----------

def ellipsoide(c, rx, ry, rz, rot=(0, 0, 0)):
    return T(L.sphere(1, 16, 10), c, rot, (rx, ry, rz))


def rat(r):
    """Rat gros comme un chien (~1 m du nez à la croupe, 0,55 m au garrot), rond, brun, ventre clair,
    grandes oreilles, pattes et queue roses, deux incisives. Regarde vers -y (vers la caméra en aperçu)."""
    corps = [
        ellipsoide((0, 0.12, 0.36), 0.27, 0.36, 0.25),          # ventre et dos
        ellipsoide((0, 0.34, 0.33), 0.25, 0.22, 0.24),          # croupe ronde
        ellipsoide((0, -0.22, 0.42), 0.2, 0.2, 0.19),           # épaules
        ellipsoide((0, -0.42, 0.47), 0.16, 0.17, 0.15),         # tête
        ellipsoide((0, -0.58, 0.43), 0.09, 0.13, 0.085, (12, 0, 0)),  # museau
        ellipsoide((0, -0.3, 0.36), 0.12, 0.1, 0.1),           # cou / joues
    ]
    for s in (-1, 1):
        corps.append(ellipsoide((s * 0.17, 0.32, 0.25), 0.1, 0.17, 0.14))   # cuisses
        corps.append(ellipsoide((s * 0.13, -0.2, 0.27), 0.07, 0.08, 0.1))   # épaules avant
        corps.append(ellipsoide((s * 0.08, -0.5, 0.42), 0.075, 0.07, 0.065))  # bajoues
    cp = L.sculpter("Corps", corps, voxel=0.012, triangles_vises=2600, parent=r, angle=70, adoucir=8)
    # pelage brun, ventre crème
    L.peindre_sculpture(cp, BRUN, 0.1, 0.72, creux=0.3, clair=0.2, sombre=0.7)
    ventre = lambda p, o: p.normal.z < -0.5 and p.center.y > -0.36
    L.peindre_faces(cp, ventre, CREME, 0.0, 0.5, clair=0.25, sombre=0.55)

    rose = []
    for s in (-1, 1):
        # pattes simples : un tube et un pied arrondi, sans doigts
        rose.append(L.tube((s * 0.13, -0.24, 0.2), (s * 0.14, -0.27, 0.1), (s * 0.13, -0.29, 0.03), 0.045, 0.035, 10, 6))
        rose.append(ellipsoide((s * 0.13, -0.33, 0.025), 0.05, 0.07, 0.028))
        rose.append(L.tube((s * 0.18, 0.36, 0.14), (s * 0.19, 0.3, 0.06), (s * 0.18, 0.24, 0.03), 0.05, 0.04, 10, 6))
        rose.append(ellipsoide((s * 0.18, 0.2, 0.025), 0.055, 0.11, 0.028))
    # queue : longue, effilée, qui traîne et remonte
    rose.append(L.tube((0, 0.52, 0.3), (0, 0.95, 0.0), (0.32, 1.35, 0.06), 0.05, 0.012, 10, 14))
    # nez et intérieur des oreilles
    rose.append(ellipsoide((0, -0.7, 0.46), 0.03, 0.025, 0.025))
    peint(L.objet("Rose", L.fusionner(*rose), r), ROSE, 0, 0.5, clair=0.1, sombre=0.45, angle=70)

    oreilles, dedans = [], []
    for s in (-1, 1):
        # grande oreille ronde, pavillon creux tourné vers l'avant et l'extérieur
        o = ellipsoide((0, 0, 0), 0.12, 0.03, 0.13)
        oreilles.append(T(o, (s * 0.14, -0.4, 0.62), (-10, 0, s * 30)))
        d = ellipsoide((0, 0, 0), 0.09, 0.015, 0.1)
        dedans.append(T(d, (s * 0.14, -0.4, 0.62), (-10, 0, s * 30)))
        # décale le pavillon rose vers l'avant de l'oreille
        L.bmesh.ops.translate(dedans[-1], verts=dedans[-1].verts, vec=Vector((s * 0.0075, -0.0155, 0)) * 1.0)
    peint(L.objet("Oreilles", L.fusionner(*oreilles), r), BRUN, 0.5, 0.75, clair=0.15, sombre=0.6, angle=70)
    peint(L.objet("Pavillons", L.fusionner(*dedans), r), ROSE, 0.5, 0.75, clair=0.05, sombre=0.3, angle=70)

    yeux = [ellipsoide((s * 0.085, -0.55, 0.53), 0.03, 0.025, 0.034) for s in (-1, 1)]
    peint(L.objet("Yeux", L.fusionner(*yeux), r), NOIR, clair=0.3, sombre=0.6, angle=80)
    dents = [T(L.arrondie(0.022, 0.014, 0.05, 0.005, 1), (s * 0.013, -0.665, 0.355)) for s in (-1, 1)]
    peint(L.objet("Dents", L.fusionner(*dents), r), BLANC, clair=0.05, sombre=0.3, angle=40)


# ---------- rat : squelette et animations ----------
import bpy
from mathutils import Matrix

FPS = 30
VUE_YAW, VUE_PITCH = (float(os.environ.get("VUE_YAW", 120)), float(os.environ.get("VUE_PITCH", 20)))


def bezier(a, c, b, t):
    a, c, b = Vector(a), Vector(c), Vector(b)
    return (1 - t) ** 2 * a + 2 * (1 - t) * t * c + t * t * b


def rat_anime():
    """Rat joint en un seul maillage, tourné vers +y (avant du jeu), squelette de 15 os, 6 animations."""
    r = L.vide("Racine")
    rat(r)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    R = Matrix.Rotation(math.pi, 4, 'Z')
    for o in meshes:
        o.parent = None
        o.data.transform(R)
    # un seul maillage (même matériau partout) : un seul rendu dans Unity
    ctx = {"active_object": meshes[0], "selected_editable_objects": meshes, "selected_objects": meshes}
    with bpy.context.temp_override(**ctx):
        bpy.ops.object.join()
    corps = meshes[0]; corps.name = "Rat"; corps.data.name = "Rat"
    bpy.data.objects.remove(r)

    # --- squelette (coordonnées tournées : tête vers +y) ---
    arm = bpy.data.armatures.new("Squelette")
    sq = bpy.data.objects.new("Squelette", arm)
    bpy.context.scene.collection.objects.link(sq)
    bpy.context.view_layer.objects.active = sq
    bpy.ops.object.mode_set(mode='EDIT')
    def os_(nom, a, b, parent=None):
        e = arm.edit_bones.new(nom); e.head = a; e.tail = b; e.roll = 0
        if parent: e.parent = arm.edit_bones[parent]
        return e
    os_("Racine", (0, -0.1, 0), (0, 0.1, 0))
    os_("Bassin", (0, -0.32, 0.33), (0, 0.0, 0.36), "Racine")
    os_("Poitrine", (0, 0.0, 0.36), (0, 0.28, 0.42), "Bassin")
    os_("Tete", (0, 0.28, 0.42), (0, 0.66, 0.45), "Poitrine")
    pts = [bezier((0, -0.5, 0.3), (0, -0.95, 0.0), (-0.32, -1.35, 0.06), t) for t in (0, 0.2, 0.42, 0.68, 1.0)]
    par = "Bassin"
    for k in range(4):
        os_("Queue%d" % (k + 1), pts[k], pts[k + 1], par); par = "Queue%d" % (k + 1)
    for s, c in ((-1, "G"), (1, "D")):
        os_("PatteAv" + c, (s * 0.13, 0.24, 0.27), (s * 0.13, 0.3, 0.03), "Poitrine")
        os_("PatteAr" + c, (s * 0.18, -0.36, 0.25), (s * 0.18, -0.2, 0.03), "Bassin")
        os_("Oreille" + c, (s * 0.1, 0.4, 0.55), (s * 0.17, 0.4, 0.74), "Tete")
    bpy.ops.object.mode_set(mode='OBJECT')

    # --- poids : les deux os les plus proches de chaque sommet (segments), lissés par la distance ---
    segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.bones if b.name != "Racine"}
    groupes = {n: corps.vertex_groups.new(name=n) for n in segs}
    def dist(p, a, b):
        ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared))
        return (p - (a + ab * t)).length
    for v in corps.data.vertices:
        ds = sorted((dist(v.co, a, b), n) for n, (a, b) in segs.items())[:2]
        w = [1 / (d + 0.015) ** 4 for d, _ in ds]; s = sum(w)
        for (d, n), wi in zip(ds, w): groupes[n].add([v.index], wi / s, 'REPLACE')
    corps.parent = sq
    m = corps.modifiers.new("Squelette", 'ARMATURE'); m.object = sq

    # --- animations ---
    sq.animation_data_create()
    pb = sq.pose.bones
    for b in pb: b.rotation_mode = 'XYZ'
    D = math.radians
    def cle(action, f, poses):
        """poses : {os: (rx, ry, rz) en degrés, ou ('loc', (x, y, z))} ; les os absents reviennent au repos."""
        for b in pb:
            b.rotation_euler = (0, 0, 0); b.location = (0, 0, 0)
        for n, v in poses.items():
            if isinstance(v, tuple) and v and v[0] == 'loc': pb[n].location = v[1]
            else: pb[n].rotation_euler = tuple(D(a) for a in v)
        for b in pb:
            b.keyframe_insert("rotation_euler", frame=f); b.keyframe_insert("location", frame=f)
    def action(nom, cles, boucle):
        a = bpy.data.actions.new(nom); a.use_fake_user = True
        sq.animation_data.action = a
        for f, poses in cles: cle(a, f, poses)
        a.frame_range = (cles[0][0], cles[-1][0])
        a.use_frame_range = True; a.use_cyclic = boucle
        return a

    def queue(t, amp=12, base=0):
        return {"Queue%d" % (k + 1): (base * (k == 0), 0, amp * math.sin(t * 2 * math.pi + k * 0.9)) for k in range(4)}
    # attente : renifle, tourne la tête, la queue ondule (boucle 2 s)
    cl = []
    for i, f in enumerate(range(0, 61, 10)):
        t = f / 60
        p = {"Tete": (8 * math.sin(t * 4 * math.pi) - 4, 0, 18 * math.sin(t * 2 * math.pi)),
             "Racine": ('loc', (0, 0, 0.008 * math.sin(t * 4 * math.pi))),
             "Oreille" + "G": (0, 0, 8 * math.sin(t * 2 * math.pi)), "OreilleD": (0, 0, -8 * math.sin(t * 2 * math.pi))}
        p.update(queue(t, 10)); cl.append((f, p))
    action("Attente", cl, True)

    def galop(nom, n, amp, bas, oreilles, z):
        cl = []
        for i in range(5):
            f = i * n // 4; t = i / 4; s = math.sin(t * 2 * math.pi); c = math.cos(t * 2 * math.pi)
            p = {"PatteAvG": (amp * s, 0, 0), "PatteAvD": (amp * math.sin(t * 2 * math.pi + 0.5), 0, 0),
                 "PatteArG": (-amp * s, 0, 0), "PatteArD": (-amp * math.sin(t * 2 * math.pi + 0.5), 0, 0),
                 "Poitrine": (6 * c, 0, 0), "Tete": (-6 * c - bas * 20, 0, 0),
                 "Racine": ('loc', (0, 0, z * abs(c) - bas * 0.07)),
                 "OreilleG": (oreilles, 0, 0), "OreilleD": (oreilles, 0, 0)}
            p.update(queue(t, 14, -10 - bas * 15)); cl.append((f, p))
        return action(nom, cl, True)
    galop("Course", 16, 35, 0, 0, 0.04)
    galop("Fuite", 12, 45, 1, -50, 0.03)          # ventre à terre, oreilles plaquées

    # morsure : se ramasse, bondit, mord, revient (0,8 s)
    action("Morsure", [
        (0, {}),
        (8, {"Racine": ('loc', (0, -0.06, -0.06)), "Tete": (-20, 0, 0), "Poitrine": (-8, 0, 0),
             "PatteAvG": (-25, 0, 0), "PatteAvD": (-25, 0, 0), "PatteArG": (20, 0, 0), "PatteArD": (20, 0, 0)}),
        (13, {"Racine": ('loc', (0, 0.3, 0.06)), "Tete": (15, 0, 0), "Poitrine": (10, 0, 0),
              "PatteAvG": (45, 0, 0), "PatteAvD": (45, 0, 0), "PatteArG": (-40, 0, 0), "PatteArD": (-40, 0, 0)}),
        (16, {"Racine": ('loc', (0, 0.32, 0.0)), "Tete": (-25, 0, 0), "Poitrine": (-5, 0, 0)}),
        (24, {})], False)

    # combat (boucle) : dressé sur les pattes arrière, griffe d'une patte puis de l'autre, mord, retombe
    dresse = {"Bassin": (55, 0, 0), "Poitrine": (5, 0, 0), "Tete": (-40, 0, 0), "PatteArG": (-55, 0, 0), "PatteArD": (-55, 0, 0),
              "Racine": ("loc", (0, 0, 0.0)), "Queue1": (-62, 0, 0), "Queue2": (8, 0, 0)}
    def avec(**k):
        p = dict(dresse); p.update({n: v for n, v in k.items()}); return p
    action("Combat", [
        (0, {}),
        (8, avec(PatteAvG=(-30, 0, 0), PatteAvD=(-30, 0, 0))),
        (14, avec(PatteAvG=(70, 0, 10), PatteAvD=(-40, 0, 0))),
        (20, avec(PatteAvG=(-40, 0, 0), PatteAvD=(70, 0, -10))),
        (26, avec(PatteAvG=(-30, 0, 0), PatteAvD=(-30, 0, 0), Tete=(-60, 0, 0), Poitrine=(-20, 0, 0))),
        (34, {"Tete": (-10, 0, 0)}),
        (40, {})], True)

    # mort : bascule sur le flanc, pattes en l'air, queue molle (1 s, reste couché)
    action("Mort", [
        (0, {}),
        (6, {"Racine": ('loc', (0, 0, 0.04)), "Tete": (20, 0, 0), "PatteAvG": (30, 0, 0), "PatteAvD": (30, 0, 0)}),
        (16, {"Racine": ("loc", (0, 0, -0.04)), "Bassin": (0, 85, 0), "Tete": (0, 0, -15), "PatteAvG": (0, 0, -40),
              "PatteAvD": (0, 0, 40), "PatteArG": (0, 0, -30), "PatteArD": (0, 0, 30), "Queue2": (0, 0, 20)}),
        (22, {"Racine": ("loc", (0, 0, -0.07)), "Bassin": (0, 92, 0), "Tete": (0, 0, -20), "PatteAvG": (-10, 0, -55),
              "PatteAvD": (-10, 0, 25), "PatteArG": (10, 0, -45), "PatteArD": (10, 0, 20), "Queue2": (0, 0, 25),
              "OreilleG": (-30, 0, 0), "OreilleD": (-30, 0, 0)}),
        (30, {"Racine": ("loc", (0, 0, -0.06)), "Bassin": (0, 90, 0), "Tete": (0, 0, -20), "PatteAvG": (-10, 0, -50),
              "PatteAvD": (-10, 0, 25), "PatteArG": (10, 0, -40), "PatteArD": (10, 0, 20), "Queue2": (0, 0, 25),
              "OreilleG": (-30, 0, 0), "OreilleD": (-30, 0, 0)})], False)
    sq.animation_data.action = bpy.data.actions["Attente"]
    return sq, corps


def planche_poses(chemin, sq, poses, taille=300, cols=6):
    """Une vue par (action, image), vue de la caméra du jeu, collées en grille."""
    import os
    sc = bpy.context.scene
    fich = []
    for i, (a, f) in enumerate(poses):
        sq.animation_data.action = bpy.data.actions[a]
        sc.frame_set(f)
        for o in [o for o in sc.objects if o.type == 'CAMERA']: bpy.data.objects.remove(o)
        p = chemin.replace(".png", "_%02d.png" % i)
        L.apercu(p, taille=taille, yaw=VUE_YAW, pitch=VUE_PITCH, cadre=((0, 0, 0.35), 1.0))
        fich.append(p)
    lignes = (len(fich) + cols - 1) // cols
    out = bpy.data.images.new("poses", taille * cols, taille * lignes)
    px = [0.2] * (taille * cols * taille * lignes * 4)
    for i, p in enumerate(fich):
        im = bpy.data.images.load(p); src = list(im.pixels)
        cx, cy = i % cols, lignes - 1 - i // cols
        for yy in range(taille):
            a = yy * taille * 4
            b = ((cy * taille + yy) * taille * cols + cx * taille) * 4
            px[b:b + taille * 4] = src[a:a + taille * 4]
    out.pixels = px
    out.filepath_raw = chemin; out.file_format = 'PNG'; out.save()
    for p in fich: os.remove(p)


def exporter_anime(chemin, sq, corps):
    bpy.ops.object.select_all(action='DESELECT')
    sq.select_set(True); corps.select_set(True)
    bpy.context.view_layer.objects.active = sq
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='Y', axis_up='Z',
                             mesh_smooth_type='FACE', add_leaf_bones=False, use_armature_deform_only=True,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')


L.reset()
r = L.vide("Racine") if NOM != "rat_anime" else None
if NOM == "champignons":
    for i, (nom, x) in enumerate((("TouffePetite", -1.7), ("TouffeMoyenne", 0.0), ("TouffeGrande", 2.1))):
        touffe(nom, r, (x, 0, 0), i, random.Random(11 + i))
elif NOM.startswith("touffe_"):
    i = ("petite", "moyenne", "grande").index(NOM[7:])
    touffe("Touffe", r, (0, 0, 0), i, random.Random(11 + i))
elif NOM == "rat":
    rat(r)
elif NOM == "rat_anime":
    sq, corps = rat_anime()
    L.bpy.context.view_layer.update()
    print("TRIANGLES", L.triangles(), "OS", len(sq.data.bones), "ACTIONS", [a.name for a in bpy.data.actions])
    if SORTIE:
        planche_poses(SORTIE, sq, [("Attente", 0), ("Attente", 20), ("Course", 0), ("Course", 4), ("Course", 8), ("Course", 12),
                                   ("Fuite", 3), ("Fuite", 9), ("Morsure", 8), ("Morsure", 13), ("Morsure", 16), ("Combat", 8),
                                   ("Combat", 14), ("Combat", 20), ("Combat", 26), ("Mort", 6), ("Mort", 16), ("Mort", 30)])
    if BLEND: L.sauver_blend(BLEND)
    if FBX: exporter_anime(FBX, sq, corps)
    raise SystemExit

L.bpy.context.view_layer.update()
print("TRIANGLES", L.triangles())
if SORTIE:
    if NOM == "rat": L.apercu(SORTIE, taille=600, vues=3, yaw=45, pitch=35, marge=0.9)
    else: L.apercu(SORTIE, taille=700, vues=2, yaw=45, pitch=40, marge=0.85)
if BLEND: L.sauver_blend(BLEND)
if FBX: L.exporter(FBX)
