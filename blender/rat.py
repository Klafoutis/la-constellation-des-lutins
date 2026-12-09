# Rat de l'étage 2 (arène de paris, élevage) : cartoon, gros comme un chien (~0,9 m sans la queue), rond et gris,
# grandes oreilles et longue queue roses, deux incisives. Squelette + clips (même chaîne que les gobelins :
# gobelin_rig), peint sur la palette des décors (Palette.mat dans Unity).
# Clips : Attente (renifle), Course, Fuite (ventre à terre, oreilles plaquées), Morsure, Combat (dressé, griffe et mord,
# en boucle : début de l'arène), Mort (bascule sur le flanc, pattes en l'air).
# Usage : blender -b --factory-startup -P rat.py -- apercu.png [poses|verifier|clip=Nom] [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import lib_lutins as L
from lib_lutins import transformer as T, sphere, membre, prisme
from mathutils import Vector
import gobelin_rig as R
from gobelin_base import pieds_au_sol, au_sol, verifier

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/rat.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
GRIS, GRIS_CLAIR, ROSE, NOIR, BLANC = (7, 3), (0, 1), (2, 2), L.NOIR, L.BLANC

L.reset()
lots = {}
def P(case, bm, cl=0.2, so=0.8, os=None):
    """os : os permis pour toute la pièce (pièce qui ne doit pas suivre les pattes, ex. le ventre)."""
    lots.setdefault((case, cl, so, os), []).append(bm); return bm

# --- corps rond, ventre clair ---
P(GRIS, T(sphere(0.3, 16, 12, 0.85, 1.4, 0.88), (0, 0.06, 0.4)), 0.15, 0.85, ("Bassin", "Torse"))
P(GRIS_CLAIR, T(sphere(0.24, 14, 8, 0.8, 1.3, 0.6), (0, 0.02, 0.27)), 0.5, 0.9, ("Bassin", "Torse"))
# --- tête, museau, nez, yeux, oreilles, incisives ---
H = Vector((0, -0.42, 0.5))
P(GRIS, T(sphere(0.17, 14, 10, 0.95, 1.15, 0.9), H), 0.15, 0.7)
P(GRIS, membre(H + Vector((0, -0.12, -0.03)), H + Vector((0, -0.3, -0.07)), 0.1, 0.045, 10), 0.15, 0.6)
P(ROSE, T(sphere(0.035, 8, 6), H + Vector((0, -0.32, -0.065))), 0.3, 0.6)
for s in (-1, 1):
    P(NOIR, T(sphere(0.032, 10, 8, 1, 0.8, 1.15), H + Vector((s * 0.085, -0.13, 0.05))), 0.3, 0.9)
    P(BLANC, T(sphere(0.01, 6, 4), H + Vector((s * 0.075, -0.155, 0.07))), 0.1, 0.2)                 # reflet
    P(ROSE, T(sphere(0.1, 12, 8, 1.0, 0.25, 1.0), H + Vector((s * 0.12, 0.04, 0.15)), (0, s * -25, s * 15)), 0.2, 0.55)
    P(GRIS, T(sphere(0.115, 12, 8, 1.0, 0.2, 1.05), H + Vector((s * 0.12, 0.055, 0.15)), (0, s * -25, s * 15)), 0.2, 0.6)
    P(BLANC, T(L.boite(0.032, 0.014, 0.07, 0.004), H + Vector((s * 0.018, -0.29, -0.13))), 0.05, 0.2)
# --- pattes : avant fines, arrière en gros jambons ; pieds roses ---
AV = {s: (Vector((s * 0.16, -0.22, 0.3)), Vector((s * 0.17, -0.26, 0.14)), Vector((s * 0.17, -0.3, 0.03))) for s in (-1, 1)}
AR = {s: (Vector((s * 0.2, 0.26, 0.32)), Vector((s * 0.22, 0.2, 0.15)), Vector((s * 0.21, 0.26, 0.03))) for s in (-1, 1)}
for s in (-1, 1):
    a, b, c = AV[s]
    P(GRIS, L.tube(tuple(a), tuple(b), tuple(c), 0.06, 0.04, 8, 6), 0.3, 0.8)
    P(ROSE, T(sphere(0.05, 8, 6, 0.9, 1.4, 0.5), c + Vector((0, -0.04, -0.005))), 0.3, 0.6)
    a, b, c = AR[s]
    P(GRIS, T(sphere(0.15, 12, 8, 0.7, 1.1, 1.0), a + Vector((0, 0, 0.02))), 0.2, 0.85, ("Bassin", "PatteAr" + ("D" if s < 0 else "G")))
    P(GRIS, L.tube(tuple(a), tuple(b), tuple(c), 0.07, 0.045, 8, 6), 0.3, 0.8)
    P(ROSE, T(sphere(0.055, 8, 6, 0.9, 1.7, 0.5), c + Vector((0, -0.06, -0.005))), 0.3, 0.6)
# --- longue queue rose ---
QUEUE = [Vector((0, 0.45, 0.33)), Vector((0, 0.7, 0.22)), Vector((0, 0.95, 0.16)), Vector((0, 1.2, 0.2))]
pts = QUEUE
P(ROSE, L.tube(tuple(pts[0]), tuple(pts[1] + Vector((0, 0, -0.06))), tuple(pts[2]), 0.05, 0.03, 8, 8), 0.3, 0.7)
P(ROSE, L.tube(tuple(pts[2]), tuple((pts[2] + pts[3]) / 2 + Vector((0.02, 0, -0.03))), tuple(pts[3]), 0.03, 0.006, 6, 6), 0.3, 0.7)

obs = []
for (case, cl, so, os_permis), bms in lots.items():
    o = L.objet("p", L.fusionner(*bms)); L.peindre(o, case, clair=cl, sombre=so); obs.append(o)
    if os_permis: o.vertex_groups.new(name="F:" + ",".join(os_permis)).add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True)
bpy.context.view_layer.objects.active = obs[0]
bpy.ops.object.join()
corps = bpy.context.view_layer.objects.active
corps.name = "Corps"
L.lisser(corps, 40)
forces = {}
for vg in [g for g in corps.vertex_groups if g.name.startswith("F:")]:
    for vt in corps.data.vertices:
        if any(gr.group == vg.index for gr in vt.groups): forces[vt.index] = vg.name[2:].split(",")
for vg in [g for g in corps.vertex_groups if g.name.startswith("F:")]: corps.vertex_groups.remove(vg)

# ================= Squelette, poids =================
v = Vector
os_ = [("Racine", (0, 0, 0), (0, 0, 0.15), None),
       ("Bassin", (0, 0.3, 0.4), (0, 0.02, 0.43), "Racine"),
       ("Torse", (0, 0.02, 0.43), (0, -0.3, 0.46), "Bassin"),
       ("Tete", (0, -0.32, 0.47), (0, -0.72, 0.43), "Torse"),
       ("Queue1", tuple(QUEUE[0]), tuple(QUEUE[1]), "Bassin"),
       ("Queue2", tuple(QUEUE[1]), tuple(QUEUE[2]), "Queue1"),
       ("Queue3", tuple(QUEUE[2]), tuple(QUEUE[3]), "Queue2")]
for s, c in ((-1, "D"), (1, "G")):
    os_ += [("Oreille" + c, tuple(H + v((s * 0.08, 0.04, 0.08))), tuple(H + v((s * 0.15, 0.06, 0.25))), "Tete"),
            ("PatteAv" + c, tuple(AV[s][0]), tuple(AV[s][1]), "Torse"),
            ("PiedAv" + c, tuple(AV[s][1]), tuple(AV[s][2] + v((0, -0.08, 0))), "PatteAv" + c),
            ("PatteAr" + c, tuple(AR[s][0]), tuple(AR[s][1]), "Bassin"),
            ("PiedAr" + c, tuple(AR[s][1]), tuple(AR[s][2] + v((0, -0.1, 0))), "PatteAr" + c)]
arm = R.squelette("Rat", os_)
def regle(p):
    if p.z > H.z + 0.04 and abs(p.x) > 0.06 and p.y > H.y - 0.05 and p.y < H.y + 0.15: return ["OreilleD" if p.x < 0 else "OreilleG", "Tete"]
    if (p - H).length < 0.2 or p.y < H.y - 0.1: return ["Tete"]
    return None
R.habiller(corps, arm, os_, regle, 0.06, forces)
R.RETARDS.update({"Tete": 1, "OreilleG": 3, "OreilleD": 3, "Queue1": 1, "Queue2": 3, "Queue3": 5, "PiedAvG": 1, "PiedAvD": 1})

# ================= Clips (30 i/s) =================
# Axes (modèle face à -y) : tête/torse +X = vers le bas ; pattes +X = vers l'arrière ; queue +X = vers le haut ;
# +Z = tourner vers sa gauche (x > 0).
def queue(x, z):
    return {"Queue1": (x, 0, z), "Queue2": (x * 0.8, 0, z * 1.2), "Queue3": (x * 0.6, 0, z * 1.5)}

c = R.Clip(arm, "Attente", 60)            # renifle, tourne la tête, queue qui ondule
c.pose(0, R.fusion(queue(-5, 8), {"Tete": (6, 0, 0)}))
c.pose(10, R.fusion(queue(-5, -6), {"Tete": (-12, 0, 14), "OreilleG": (0, 15, 0)}), {"Bassin": (0, 0, 0.01)})
c.pose(14, R.fusion(queue(-5, -8), {"Tete": (-6, 0, 16)}))
c.pose(18, R.fusion(queue(-5, -8), {"Tete": (-12, 0, 16)}))
c.pose(32, R.fusion(queue(-5, 10), {"Tete": (4, 0, -18), "OreilleD": (0, -15, 0), "Torse": (0, 0, -5)}))
c.pose(46, R.fusion(queue(-5, 4), {"Tete": (12, 0, -4), "PatteAvG": (-15, 0, 0), "PiedAvG": (20, 0, 0)}))
c.pose(60, R.fusion(queue(-5, 8), {"Tete": (6, 0, 0)}))

def galop(n, ampl, oreilles=0, couche=0.0):
    """Galop (boucle de n images) : pattes avant et arrière en opposition, dos qui se plie et s'étire."""
    c = R.Clip(arm, "Course" if oreilles == 0 else "Fuite", n)
    etire = {"PatteAvG": (-ampl, 0, 0), "PatteAvD": (-ampl * 0.8, 0, 0), "PiedAvG": (-10, 0, 0), "PiedAvD": (-10, 0, 0),
             "PatteArG": (ampl, 0, 0), "PatteArD": (ampl * 0.8, 0, 0), "PiedArG": (15, 0, 0), "PiedArD": (15, 0, 0),
             "Torse": (6, 0, 0), "Bassin": (-6, 0, 0), "Tete": (-6, 0, 0)}
    groupe = {"PatteAvG": (ampl * 0.9, 0, 0), "PatteAvD": (ampl, 0, 0), "PiedAvG": (25, 0, 0), "PiedAvD": (25, 0, 0),
              "PatteArG": (-ampl, 0, 0), "PatteArD": (-ampl * 0.9, 0, 0), "PiedArG": (-30, 0, 0), "PiedArD": (-30, 0, 0),
              "Torse": (-8, 0, 0), "Bassin": (10, 0, 0), "Tete": (8, 0, 0)}
    ext = {"OreilleG": (oreilles, -oreilles * 0.5, 0), "OreilleD": (oreilles, oreilles * 0.5, 0)}
    c.pose(0, R.fusion(etire, queue(8, 6), ext), {"Racine": (0, 0, couche + 0.04)})
    c.pose(n // 4, R.fusion(etire, queue(4, -2), ext), {"Racine": (0, 0, couche + 0.1)})
    c.pose(n // 2, R.fusion(groupe, queue(-4, -6), ext), {"Racine": (0, 0, couche)})
    c.pose(3 * n // 4, R.fusion(groupe, queue(2, 2), ext), {"Racine": (0, 0, couche + 0.05)})
    c.pose(n, R.fusion(etire, queue(8, 6), ext), {"Racine": (0, 0, couche + 0.04)})
galop(12, 40)
galop(10, 50, oreilles=40, couche=-0.06)

c = R.Clip(arm, "Morsure", 18)            # se ramasse, bondit la gueule en avant, revient
recul = {"Torse": (-14, 0, 0), "Bassin": (6, 0, 0), "Tete": (-22, 0, 0), "PatteAvG": (20, 0, 0), "PatteAvD": (20, 0, 0),
         "PatteArG": (-20, 0, 0), "PatteArD": (-20, 0, 0), "PiedArG": (-15, 0, 0), "PiedArD": (-15, 0, 0), "OreilleG": (30, 0, 0), "OreilleD": (30, 0, 0)}
bond = {"Torse": (10, 0, 0), "Tete": (18, 0, 0), "PatteAvG": (-55, 0, 0), "PatteAvD": (-50, 0, 0),
        "PatteArG": (35, 0, 0), "PatteArD": (35, 0, 0), "PiedArG": (25, 0, 0), "PiedArD": (25, 0, 0), "OreilleG": (-10, 0, 0), "OreilleD": (-10, 0, 0)}
c.pose(0, {})
c.pose(5, R.fusion(recul, queue(10, 0)), {"Racine": (0, 0.06, -0.03)})
c.pose(8, R.fusion(bond, queue(-10, 0)), {"Racine": (0, -0.22, 0.06)})
c.pose(11, R.fusion(bond, {"Tete": (10, 0, 0)}, queue(-6, 0)), {"Racine": (0, -0.22, 0.02)})
c.pose(18, {})

c = R.Clip(arm, "Combat", 36)              # dressé sur les pattes arrière : griffe, mord, retombe (boucle)
dresse = {"Racine": (-50, 0, 0), "Torse": (-8, 0, 0), "Tete": (35, 0, 0), "PatteArG": (-45, 0, 0), "PatteArD": (-45, 0, 0),
          "PiedArG": (-10, 0, 0), "PiedArD": (-10, 0, 0), "PatteAvG": (-60, -20, 0), "PatteAvD": (-60, 20, 0),
          "OreilleG": (25, 0, 0), "OreilleD": (25, 0, 0), "Queue1": (40, 0, 0), "Queue2": (-20, 0, 0), "Queue3": (-15, 0, 0)}
c.pose(0, R.fusion(recul, queue(10, 5)), {"Racine": (0, 0.04, -0.02)})
c.pose(6, dresse, {"Racine": (0, 0.22, 0.12)})
c.pose(10, R.fusion(dresse, {"PatteAvG": (-40, 0, 0), "PatteAvD": (30, 0, 0), "Tete": (-15, 0, 15)}), {"Racine": (0, 0.22, 0.12)})
c.pose(14, R.fusion(dresse, {"PatteAvG": (40, 0, 0), "PatteAvD": (-40, 0, 0), "Tete": (-15, 0, -15)}), {"Racine": (0, 0.22, 0.12)})
c.pose(20, R.fusion(dresse, {"Torse": (25, 0, 0), "Tete": (25, 0, 0)}), {"Racine": (0, 0.16, 0.1)})
c.pose(26, R.fusion(bond, queue(-8, -10)), {"Racine": (0, -0.12, 0.02)})
c.pose(36, R.fusion(recul, queue(10, 5)), {"Racine": (0, 0.04, -0.02)})

c = R.Clip(arm, "Mort", 30)                # sursaute, bascule sur le flanc, pattes raides en l'air
c.pose(0, {})
c.pose(4, R.fusion(recul, {"Tete": (-35, 0, 0)}, queue(30, 0)), {"Racine": (0, 0.05, 0.08)})
flanc = {"Racine": (0, 85, 0), "Tete": (10, 0, 10), "PatteAvG": (-30, 0, 0), "PatteAvD": (-25, 0, 0), "PatteArG": (-20, 0, 0),
         "PatteArD": (-15, 0, 0), "PiedAvG": (-20, 0, 0), "PiedArG": (-25, 0, 0), "OreilleG": (20, 0, 0), "OreilleD": (20, 0, 0),
         "Queue1": (-10, 0, 20), "Queue2": (0, 0, 20), "Queue3": (0, 0, 25)}
c.pose(12, flanc, {"Racine": (0, 0, 0.05)})
c.pose(16, R.fusion(flanc, {"PatteAvG": (-15, 0, 0), "PatteArG": (-15, 0, 0)}), {"Racine": (0, 0, 0.05)})
c.pose(22, R.fusion(flanc, {"PatteAvG": (5, 0, 0), "PatteArG": (5, 0, 0)}), {"Racine": (0, 0, 0.05)})
c.pose(30, flanc, {"Racine": (0, 0, 0.05)})

print("TRIANGLES", L.triangles())
R.assouplir(arm, boucles=("Attente", "Course", "Fuite", "Combat"))
pieds_au_sol(arm, corps, ("Attente", "Course", "Fuite", "Morsure"))
au_sol(arm, corps, ("Mort", "Combat"))
if FBX:
    R.exporter(FBX, [arm, corps])
elif "verifier" in args:
    verifier(arm, corps)
elif "poses" in args:
    R.planche(SORTIE, arm, [("Attente", 10), ("Course", 0), ("Course", 6), ("Fuite", 5), ("Morsure", 5), ("Morsure", 8),
                            ("Combat", 6), ("Combat", 10), ("Combat", 26), ("Mort", 4), ("Mort", 12), ("Mort", 30)],
              cadre=((0, 0.1, 0.5), 1.0))
else:
    clip = next((a[5:] for a in args if a.startswith("clip=")), None)
    if clip:
        act = bpy.data.actions[clip]
        R.planche(SORTIE, arm, [(clip, f) for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1, 3)],
                  cadre=((0, 0.2, 0.4), 0.9), yaw=270, pitch=15)
    else:
        arm.animation_data.action = None
        for pb in arm.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
        L.apercu(SORTIE, taille=420, yaw=225, pitch=35, vues=2, cadre=((0, 0, 0.35), 0.85))
