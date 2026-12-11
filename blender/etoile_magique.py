# L'étoile volée par le magicien (boss de l'étage 1) : étoile à 5 branches en cristal taillé, facettes vives, plus deux
# anneaux magiques fins gravés de runes qui tournent autour d'elle (animés dans Unity par EtoileMagicien, qui ajoute
# le halo de lumière et les étincelles). Elle est sertie dans le thorax du dragon, puis flotte au-dessus de la main du
# magicien.
# Objets exportés : « Etoile » (centre à l'origine, face -y, ~0,5 m de large), « Anneau1 », « Anneau2 ».
# Repère Blender : z en haut. Matériaux : « etoile » (or lumineux), « anneau » (magie dorée pâle).
# Usage : blender -b --factory-startup -P etoile_magique.py -- apercu.png [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import lib_lutins as L
from mathutils import Vector as V

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/etoile_magique.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
L.reset()


def cristal(r_ext=0.26, r_int=0.11, ep=0.085, branches=5):
    """Étoile taillée : chaque branche a une arête vive devant et derrière, le cœur est bombé (deux pointes)."""
    bm = bmesh.new()
    n = branches
    pointes, creux, aretes = [], [], []
    for k in range(n):
        a = math.pi / 2 + 2 * math.pi * k / n
        b = a + math.pi / n
        pointes.append(bm.verts.new((math.cos(a) * r_ext, 0, math.sin(a) * r_ext)))
        creux.append(bm.verts.new((math.cos(b) * r_int, 0, math.sin(b) * r_int)))
        aretes.append([bm.verts.new((math.cos(a) * r_ext * 0.45, s * ep * 0.62, math.sin(a) * r_ext * 0.45)) for s in (-1, 1)])
    coeur = [bm.verts.new((0, s * ep, 0)) for s in (-1, 1)]
    for k in range(n):
        g = creux[k - 1]; d = creux[k]; p = pointes[k]
        for f in (0, 1):
            a_ = aretes[k][f]
            bm.faces.new((p, g, a_)); bm.faces.new((p, a_, d))
            bm.faces.new((coeur[f], a_, g)); bm.faces.new((coeur[f], d, a_))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def anneau(rayon, epaisseur, runes, seg=48):
    """Anneau plat (ruban) avec de petites runes en relief sur sa face."""
    bm = L.tore(rayon, epaisseur, seg, 4)
    L.transformer(bm, (0, 0, 0), (0, 0, 0), (1, 1, 0.35))
    for k in range(runes):
        a = 2 * math.pi * k / runes
        c = V((math.cos(a) * rayon, math.sin(a) * rayon, 0))
        forme = k % 3
        if forme == 0:   # trait
            r = L.boite(epaisseur * 0.9, epaisseur * 3.2, epaisseur * 0.9)
        elif forme == 1:  # losange
            r = L.boite(epaisseur * 2.0, epaisseur * 2.0, epaisseur * 0.9)
            L.transformer(r, (0, 0, 0), (0, 0, 45))
        else:             # petite étoile
            r = L.etoile(epaisseur * 1.8, epaisseur * 0.8, epaisseur * 0.6)
            L.transformer(r, (0, 0, 0), (90, 0, 0))
        L.transformer(r, c, (0, 0, math.degrees(a)))
        bm = L.fusionner(bm, r)
    return bm


or_ = L.lumineux("etoile", (1.0, 0.82, 0.38), 4.0)
pale = L.lumineux("anneau", (1.0, 0.9, 0.6), 2.5)

e = L.objet("Etoile", cristal())
e.data.materials.append(or_)
a1 = L.objet("Anneau1", anneau(0.42, 0.012, 15))
a1.data.materials.append(pale)
a2 = L.objet("Anneau2", anneau(0.5, 0.01, 21))
a2.data.materials.append(pale)
for o in (e, a1, a2):
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = False

print("TRIANGLES", L.triangles())
if FBX:
    L.exporter(FBX, [e, a1, a2])
else:
    a1.rotation_euler = (math.radians(70), 0, 0); a2.rotation_euler = (math.radians(-60), math.radians(35), 0)
    L.apercu(SORTIE, taille=360, yaw=25, pitch=15, cadre=((0, 0, 0), 0.6))
