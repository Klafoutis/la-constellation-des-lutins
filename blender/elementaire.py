# Petit élémentaire de feu (étage 1) : une flamme vivante, ronde et souple, sur deux petites jambes qui courent.
# Peu détaillé, tout en courbes : une cage basse subdivisée (corps + trois langues), yeux bleu clair.
# Le mouvement fluide (ondulation de la flamme) est fait dans Unity par un shader qui déforme les sommets ;
# l'aperçu montre trois instants de cette ondulation avec les jambes en pleine course.
# Repère Blender : z en haut, face vers -y, pieds en z = 0. Hauteur ~0.9 m.
# Hiérarchie pour le jeu : Elementaire_Feu > Flamme (pivot au sol) > Corps, Yeux ; JambeG / JambeD (pivot à la hanche).
# Usage : blender -b --factory-startup -P elementaire.py -- apercu.png [sortie.fbx]
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, sphere, adoucie as S
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/elementaire.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
HANCHE = 0.13

def flamme_cage():
    """Cage basse : un gros bas arrondi, puis une couronne de langues de hauteurs différentes et une grande pointe
    centrale recourbée vers l'arrière. Subdivisée deux fois : tout reste souple et rond."""
    bm = L.bmesh.new()
    n = 8
    def anneau(z, r, dy=0.0, ry=0.9):
        return [bm.verts.new((math.sin(2 * math.pi * k / n) * r, -math.cos(2 * math.pi * k / n) * r * ry + dy, z)) for k in range(n)]
    anneaux = [anneau(0.12, 0.16), anneau(0.2, 0.25), anneau(0.36, 0.27, 0.01), anneau(0.5, 0.2, 0.04)]
    # couronne : sommets alternés hauts (langues) et bas (creux), sur deux étages pour que les langues tiennent
    # à la subdivision ; langues plus hautes à l'arrière
    def couronne(h_l, r_l, h_c, r_c, dy):
        a = []
        for k in range(n):
            t = 2 * math.pi * k / n
            langue = k % 2 == 0
            h = h_l * (1 + 0.12 * (1 - math.cos(t)) / 2) if langue else h_c
            r = r_l if langue else r_c
            a.append(bm.verts.new((math.sin(t) * r, -math.cos(t) * r * 0.9 + dy, h)))
        return a
    anneaux.append(couronne(0.64, 0.19, 0.56, 0.13, 0.06))
    haut = couronne(0.8, 0.17, 0.58, 0.04, 0.09)
    anneaux.append(haut)
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    bm.faces.new(list(reversed(anneaux[0])))
    pointe = bm.verts.new((0, 0.14, 0.98))
    for k in range(n): bm.faces.new((haut[k], haut[(k + 1) % n], pointe))
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return S(bm, 2)

def onduler(bm, phase):
    """Ondulation de la flamme (la même que fera le shader dans Unity) : plus forte vers le haut."""
    for v in bm.verts:
        h = max(0.0, v.co.z - 0.25)
        v.co.x += 0.09 * h * math.sin(phase + v.co.z * 7)
        v.co.y += 0.05 * h * math.cos(phase * 1.3 + v.co.z * 5)
    return bm

def construire(x, phase=None, course=0.0):
    racine = L.vide("Elementaire_Feu", (x, 0, 0))
    fl = L.vide("Flamme", (0, 0, 0), racine)
    corps = flamme_cage()
    if phase is not None: onduler(corps, phase)
    ob = L.objet("Corps", corps, fl); L.lisser(ob, 180)
    L.peindre(ob, L.FEU, 0.1, 0.92, clair=0.995, sombre=0.05)
    ob.data.materials.clear(); ob.data.materials.append(L.materiau_feu(0.25))
    bleu = L.lumineux("yeux", (0.35, 0.8, 1.0), 2.0)
    for s in (-1, 1):
        o = L.objet("Oeil" + ("G" if s < 0 else "D"), T(sphere(0.036, 10, 6, 0.8, 0.45, 1.35), (s * 0.08, -0.235, 0.36)), fl)
        o.data.materials.append(bleu); L.lisser(o, 180)
    # petites jambes trapues : une cuisse courte et un pied rond, pivot à la hanche
    for s in (-1, 1):
        j = L.vide("Jambe" + ("G" if s < 0 else "D"), (s * 0.085, 0, HANCHE), racine)
        jambe = L.fusionner(L.tube((0, 0, 0.03), (0, -0.005, -0.04), (0, -0.01, -0.09), 0.045, 0.036, 10, 6),
                            T(sphere(0.05, 12, 7, 0.95, 1.35, 0.7), (0, -0.03, -0.1)))
        oj = L.objet("Pied" + ("G" if s < 0 else "D"), jambe, j); L.lisser(oj, 180)
        j.rotation_euler.x = math.radians(course * s)
        L.peindre(oj, L.FEU, 0.1, 0.92, clair=0.995, sombre=0.05)
        oj.data.materials.clear(); oj.data.materials.append(L.materiau_feu(0.25))
    if phase is not None: fl.rotation_euler.x = math.radians(-8)     # penchée en avant dans la course
    return racine

L.reset()
if FBX:
    construire(0)
    L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=0.85)
    L.exporter(FBX)
else:
    for i, (ph, c) in enumerate(((0.0, 35), (2.1, 0), (4.2, -35))):
        construire((i - 1) * 0.68, ph, c)
    L.apercu(SORTIE, taille=360, vues=1, yaw=10, pitch=12, cadre=((0, 0, 0.5), 0.75))
print("TRIANGLES", L.triangles())
