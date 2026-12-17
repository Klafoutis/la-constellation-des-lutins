# Étage 3 (anciens ateliers des gnomes, steampunk raffiné, habités il y a peu) : prototype de style de l'habillage.
#   - 6 modules de sol 2 x 2 m (surtout la dalle sobre) : pavés de pierre gris sombre, incrustations et bordures en laiton, bronze et cuivre
#     (bordure, rosace, rangées à filets de cuivre, grille de ventilation, engrenage incrusté) ;
#   - 2 modules de mur 4 x 3 m, sombres, habillés façon gnome sur les deux faces (tuyaux, plaques de laiton rivetées,
#     manomètre, engrenages) : aucun décor chevaleresque (ni blason, ni bannière, ni armure) ;
#   - une porte double gnome en métal, hublot rond partagé entre les deux battants (pivots aux charnières, comme la
#     porte double de l'étage 1 : « Battant G » charnière à gauche, « Battant D ») ;
#   - une lampe à gaz murale (globe lumineux, matériau « lueur ») qui remplace les torches.
# Style KayKit : formes épaisses, chanfreins, facettes (ombrage plat), teintes de la palette commune.
# Repère Blender : caméra du jeu en -x -y ; les pièces adossées ont le mur en +y et regardent vers -y.
# Usage : blender -b --factory-startup -P etage3_habillage.py -- <dossier fbx> [dossier aperçus]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
import bpy, bmesh
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = (args[0] if args else L.RACINE + "/unity-project/Assets/Modeles/Etage3/Habillage").replace("\\", "/")
APERCUS = args[1].replace("\\", "/") if len(args) > 1 else None

# Teintes : (case, clair, sombre) ; le dégradé suit la hauteur de la pièce.
PIERRE = ((1, 0), 0.55, 0.85)     # pierre gris sombre des pavés
JOINT = ((0, 0), 0.85, 0.95)      # joints presque noirs
LAITON = ((1, 3), 0.04, 0.3)      # laiton : jaune doré
BRONZE = ((1, 3), 0.45, 0.75)     # bronze : brun orangé
CUIVRE = ((2, 0), 0.1, 0.5)       # cuivre rose orangé
FER = ((0, 0), 0.15, 0.6)          # fer noirci (plaques, barreaux)
MUR = ((1, 0), 0.6, 0.92)         # pierre sombre des murs
VERRE = ((5, 1), 0.55, 0.9)       # verre du hublot (bleu-vert sombre)
CADRAN = ((0, 3), 0.02, 0.2)      # cadran crème
ROUGE = ((3, 2), 0.3, 0.6)        # aiguille
ACIER = ((0, 0), 0.25, 0.65)      # panneaux de tôle de la porte
GLOBE = (L.FEU, 0.0, 0.25)        # globe de la lampe (lueur jaune)


# ---------- Peinture et assemblage ----------

def piece(nom, bms, teinte, racine, h0=None, h1=None, f=None):
    """Un objet de bmeshes fusionnés, peint dans sa case. f : teinte fixe (0 clair .. 1 sombre) au lieu du dégradé."""
    ob = L.objet(nom, L.fusionner(*bms) if len(bms) > 1 else bms[0], racine)
    case, clair, sombre = teinte
    if f is not None: clair = sombre = f
    L.peindre(ob, case, h0, h1, clair, sombre)
    L.plat(ob)
    return ob


def assembler(racine, nom):
    """Fusionne les objets peints sous la racine (hors lueur) en un seul maillage : un seul rendu par module."""
    obs = [o for o in racine.children if o.type == 'MESH' and not (o.data.materials and o.data.materials[0].name == "lueur")]
    if len(obs) < 2:
        if obs: obs[0].name = obs[0].data.name = nom
        return obs[0] if obs else None
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = nom
    # Sommets confondus des pièces : fusion (moins de sommets, aucun effet sur l'ombrage plat).
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(ob.data); bm.free()
    return ob


_lueur = None
def lueur(o, force=1.6):
    """Émission = couleur de palette (matériau « lueur », remappé sur Lueur.mat dans Unity)."""
    global _lueur
    if _lueur is None or _lueur.name not in bpy.data.materials:
        _lueur = L.materiau().copy(); _lueur.name = "lueur"
        nt = _lueur.node_tree
        b = nt.nodes["Principled BSDF"]
        img = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]
        nt.links.new(img.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = force
    o.data.materials.clear(); o.data.materials.append(_lueur)
    return o


# ---------- Formes ----------

def dents(r, n, haut, ep, creux=0.82, z0=0.0):
    """Engrenage plein dans le plan xy (axe z) : n dents, rayon extérieur r, de z0 à z0 + ep. Bouchons en éventail
    (le contour est étoilé autour du centre)."""
    pts = []
    for k in range(n):
        a = 2 * math.pi * k / n
        d = 2 * math.pi / n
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


def arc(r0, r1, a0, a1, n, ep):
    """Anneau partiel (r0 intérieur, r1 extérieur) de a0 à a1 (radians) dans le plan xz, épaisseur ep le long de y."""
    bm = bmesh.new()
    anneaux = []
    for k in range(n + 1):
        a = a0 + (a1 - a0) * k / n
        c, s = math.cos(a), math.sin(a)
        anneaux.append([bm.verts.new((c * r, y, s * r)) for r, y in ((r0, -ep / 2), (r1, -ep / 2), (r1, ep / 2), (r0, ep / 2))])
    for u, v in zip(anneaux, anneaux[1:]):
        for i in range(4):
            bm.faces.new((u[i], u[(i + 1) % 4], v[(i + 1) % 4], v[i]))
    if abs(a1 - a0) < 2 * math.pi - 1e-3:
        bm.faces.new(list(reversed(anneaux[0])))
        bm.faces.new(anneaux[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def secteur(r, a0, a1, n, ep):
    """Disque partiel (éventail) dans le plan xz, épaisseur ep le long de y."""
    bm = bmesh.new()
    cs = [bm.verts.new((0, y, 0)) for y in (-ep / 2, ep / 2)]
    bords = []
    for k in range(n + 1):
        a = a0 + (a1 - a0) * k / n
        bords.append([bm.verts.new((math.cos(a) * r, y, math.sin(a) * r)) for y in (-ep / 2, ep / 2)])
    for u, v in zip(bords, bords[1:]):
        bm.faces.new((cs[0], u[0], v[0]))
        bm.faces.new((cs[1], v[1], u[1]))
        bm.faces.new((u[0], u[1], v[1], v[0]))
    bm.faces.new((cs[0], cs[1], bords[0][1], bords[0][0]))
    bm.faces.new((cs[1], cs[0], bords[-1][0], bords[-1][1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def rivet(pos, r=0.022, axe='y', signe=-1):
    """Tête de rivet bombée (prisme à 6 pans) sortant de la surface vers signe * axe."""
    bm = prisme(4, [r, 0.0], [0, r * 0.8], rot=math.pi / 4)
    rot = (0, 0, 0) if axe == 'z' else (90 if signe < 0 else -90, 0, 0)   # +90 autour de x : +z -> -y
    return T(bm, pos, rot)


def tuyau_droit(a, b, r, n=10):
    return L.membre(a, b, r, r, n)


def collier(pos, r, axe='z', h=0.05, n=10):
    """Bague de laiton autour d'un tuyau d'axe donné."""
    bm = prisme(n, [r, r], [-h / 2, h / 2])
    rot = {'z': (0, 0, 0), 'x': (0, 90, 0), 'y': (90, 0, 0)}[axe]
    return T(bm, pos, rot)


# ---------- Sols (modules 2 x 2 m, dessus des pavés à 5 cm, rien au-dessus de 6,5 cm) ----------

J = 0.028        # demi-joint entre pavés
BAS = 0.012      # dessus de la plaque des joints
HP = 0.05        # dessus des pavés
HM = 0.056       # dessus des incrustations de métal
CH = 0.012       # chanfrein


def plaque_joints(racine):
    piece("Joints", [B(2.0, 2.0, BAS, 0, centre_bas=True)], JOINT, racine, f=0.9)


def paves(racine, rnd, rects, nom="Paves"):
    """Pavés chanfreinés (x0, y0, x1, y1), teinte légèrement différente de l'un à l'autre."""
    for i, (x0, y0, x1, y1) in enumerate(rects):
        h = HP - rnd.uniform(0.0, 0.006)
        bm = B(x1 - x0 - 2 * J, y1 - y0 - 2 * J, h - BAS + 0.002, CH, centre_bas=True)
        T(bm, ((x0 + x1) / 2, (y0 + y1) / 2, BAS - 0.002))
        piece("%s_%d" % (nom, i), [bm], PIERRE, racine, f=rnd.uniform(0.62, 0.84))


def filet(x0, y0, x1, y1, haut=HM):
    """Bande de métal incrustée (dépasse à peine des pavés)."""
    return T(B(x1 - x0, y1 - y0, haut - BAS, 0.004, centre_bas=True), ((x0 + x1) / 2, (y0 + y1) / 2, BAS))


def bordure(racine, teinte=LAITON, l=0.045):
    """Bordure de laiton sur le tour du module : deux modules voisins dessinent un filet continu."""
    bms = [filet(-1, -1, 1, -1 + l), filet(-1, 1 - l, 1, 1), filet(-1, -1 + l, -1 + l, 1 - l), filet(1 - l, -1 + l, 1, 1 - l)]
    # clous de laiton aux coins
    for sx in (-1, 1):
        for sy in (-1, 1):
            bms.append(T(prisme(8, [0.05, 0.04], [0, HM + 0.006 - BAS], rot=math.pi / 8), (sx * 0.98, sy * 0.98, BAS)))
    piece("Bordure", bms, teinte, racine, f=0.12)


def quatre(rnd):
    return [(-1, -1, 0, 0), (0, -1, 1, 0), (-1, 0, 0, 1), (0, 0, 1, 1)]


def dalle_simple(r, rnd):
    """Dalle sobre (la plus fréquente, retour de Roman du 16/12 : sol trop chargé) : quatre pavés et la bordure
    de laiton seule, qui dessine la grille continue d'un module à l'autre."""
    plaque_joints(r)
    paves(r, rnd, quatre(rnd))
    bordure(r)


def dalle_bordure(r, rnd):
    """Quatre grands pavés, bordure de laiton, croisillon de bronze au milieu."""
    plaque_joints(r)
    paves(r, rnd, quatre(rnd))
    bordure(r)
    piece("Croix", [filet(-0.02, -0.98, 0.02, 0.98), filet(-0.98, -0.02, 0.98, 0.02),
                    T(prisme(8, [0.09, 0.07], [0, HM + 0.006 - BAS], rot=math.pi / 8), (0, 0, BAS))], BRONZE, r, f=0.65)


def dalle_rosace(r, rnd):
    """Quatre pavés et une rosace incrustée au centre : disque de bronze, anneau de laiton, cœur de cuivre."""
    plaque_joints(r)
    paves(r, rnd, quatre(rnd))
    bordure(r)
    piece("Rosace", [T(prisme(16, [0.36, 0.36], [0, HM - 0.002 - BAS]), (0, 0, BAS))], BRONZE, r, f=0.7)
    piece("Anneau", [T(L.tore(0.3, 0.025, 20, 4), (0, 0, HM - 0.004))], LAITON, r, f=0.1)
    rayons = [T(B(0.24, 0.03, 0.008), (math.cos(a) * 0.15, math.sin(a) * 0.15, HM), (0, 0, math.degrees(a)))
              for a in (k * math.pi / 4 for k in range(8))]
    piece("Rayons", rayons, LAITON, r, f=0.2)
    piece("Coeur", [T(prisme(8, [0.08, 0.065], [0, 0.012], rot=math.pi / 8), (0, 0, HM - 0.004))], CUIVRE, r, f=0.25)


def dalle_cuivre(r, rnd):
    """Pavés rectangulaires à joints décalés, rangées séparées par des filets de cuivre, bordure de laiton."""
    plaque_joints(r)
    rects = []
    for i in range(4):
        y0, y1 = -1 + i * 0.5, -1 + (i + 1) * 0.5
        bornes = [-1, -0.5, 0.5, 1] if i % 2 else [-1, 0, 1]
        rects += [(a, y0, b, y1) for a, b in zip(bornes, bornes[1:])]
    paves(r, rnd, rects)
    bordure(r)
    piece("Filets", [filet(-0.98, y - 0.016, 0.98, y + 0.016) for y in (-0.5, 0.0, 0.5)], CUIVRE, r, f=0.3)


def dalle_grille(r, rnd):
    """Grille de ventilation au centre (cadre de laiton, barreaux de fer, fond noir), pavés autour."""
    plaque_joints(r)
    g = 0.5
    paves(r, rnd, [(-1, -1, g, -g), (g, -1, 1, g), (-g, g, 1, 1), (-1, -g, -g, 1)])
    bordure(r)
    l = 0.06
    piece("Cadre", [filet(-g, -g, g, -g + l), filet(-g, g - l, g, g), filet(-g, -g + l, -g + l, g - l), filet(g - l, -g + l, g, g - l)]
          + [T(prisme(6, [0.022, 0.0], [0, 0.01]), (sx * (g - l / 2), sy * (g - l / 2), HM)) for sx in (-1, 1) for sy in (-1, 1)],
          LAITON, r, f=0.08)
    piece("Fond", [T(B(2 * g - 0.02, 2 * g - 0.02, 0.004, 0, centre_bas=True), (0, 0, BAS))], ((3, 0), 0.95, 0.95), r)
    barreaux = [T(B(0.035, 2 * (g - l), 0.03, 0.006, centre_bas=True), (x, 0, HM - 0.03 - 0.004))
                for x in [(-g + l) + (2 * (g - l)) * (k + 0.5) / 7 for k in range(7)]]
    barreaux.append(T(B(2 * (g - l), 0.04, 0.02, 0.005, centre_bas=True), (0, 0, HM - 0.026)))
    piece("Barreaux", barreaux, FER, r, f=0.3)


def dalle_engrenage(r, rnd):
    """Quatre pavés et un grand engrenage de bronze incrusté (moyeu de laiton, trous sombres)."""
    plaque_joints(r)
    paves(r, rnd, quatre(rnd))
    bordure(r)
    piece("Engrenage", [dents(0.52, 14, 0, HM - 0.003 - BAS, 0.86, BAS)], BRONZE, r, f=0.6)
    piece("Moyeu", [T(prisme(10, [0.13, 0.11], [0, 0.009]), (0, 0, HM - 0.003)),
                    T(L.tore(0.36, 0.018, 24, 4), (0, 0, HM - 0.004))], LAITON, r, f=0.1)
    trous = [T(prisme(8, [0.07, 0.07], [0, 0.003]), (math.cos(a) * 0.24, math.sin(a) * 0.24, HM - 0.002))
             for a in (k * 2 * math.pi / 5 + 0.3 for k in range(5))]
    trous.append(T(prisme(6, [0.035, 0.035], [0, 0.003]), (0, 0, HM + 0.006)))
    piece("Trous", trous, ((3, 0), 0.9, 0.9), r)


# ---------- Murs (4 m de long sur x, 3 m de haut, faces vers -y et +y, habillées toutes les deux) ----------

LM, HMU, EM = 4.0, 3.0, 0.3   # longueur, hauteur, épaisseur du cœur


def face_mur(face, rnd, variante, sy):
    """Habillage d'une face (sy = -1 : face -y, +1 : face +y). Renvoie {teinte: [bmeshes]}."""
    y = sy * EM / 2
    out = {MUR: [], FER: [], LAITON: [], CUIVRE: [], BRONZE: [], CADRAN: [], ROUGE: []}
    # Soubassement et corniche
    out[FER].append(T(B(LM, 0.06, 0.32, 0.015, centre_bas=True), (0, y + sy * 0.03, 0)))
    out[LAITON].append(T(B(LM, 0.08, 0.05, 0.01), (0, y + sy * 0.04, 0.34)))
    out[FER].append(T(B(LM, 0.07, 0.16, 0.015), (0, y + sy * 0.035, 2.9)))
    out[LAITON].append(T(B(LM, 0.09, 0.045, 0.01), (0, y + sy * 0.045, 2.79)))
    # Grandes plaques de fer rivetées
    plaques = [(-1.0, 1.8), (1.0, 1.8)] if variante == "A" else [(-1.35, 1.2), (0.0, 1.2), (1.35, 1.2)]
    for cx, w in plaques:
        out[FER].append(T(B(w - 0.1, 0.04, 2.25, 0.012), (cx, y + sy * 0.02, 1.53)))
        for zz in (0.5, 2.55):
            for k in range(int(w / 0.3)):
                x = cx - (w - 0.2) / 2 + (k + 0.5) * (w - 0.2) / int(w / 0.3)
                out[LAITON].append(rivet((x, y + sy * 0.04, zz), 0.022, 'y', sy))
    if variante == "A":
        # Tuyaux de cuivre : deux montants à gauche, un retour horizontal vers le manomètre
        yt = y + sy * 0.12
        for x in (-1.75, -1.55):
            out[CUIVRE].append(tuyau_droit((x, yt, 0.32), (x, yt, 2.55), 0.055))
            for zz in (0.75, 1.55, 2.3):
                out[LAITON].append(collier((x, yt, zz), 0.07))
                out[FER].append(T(B(0.05, 0.12, 0.05), (x, y + sy * 0.06, zz)))
        out[CUIVRE].append(L.tube((-1.55, yt, 2.55), (-1.55, yt, 2.65), (-1.4, yt, 2.65), 0.055, 0.055, 10, 4))
        out[CUIVRE].append(tuyau_droit((-1.4, yt, 2.65), (0.5, yt, 2.65), 0.055))
        out[CUIVRE].append(tuyau_droit((0.5, yt, 2.65), (0.5, yt, 2.5), 0.055))
        out[LAITON].append(collier((0.5, yt, 2.65), 0.075, "x"))
        out[CUIVRE].append(tuyau_droit((0.5, yt, 2.5), (0.5, yt, 2.18), 0.045))
        out[LAITON].append(collier((-0.6, yt, 2.65), 0.07, 'x'))
        # Robinet à volant sur le montant de gauche
        out[LAITON].append(T(L.tore(0.1, 0.018, 12, 4), (-1.75, yt + sy * 0.12, 1.15), (90, 0, 0)))
        out[FER].append(T(prisme(6, [0.03, 0.03], [0, 0.12]), (-1.75, yt, 1.15), (-90 * sy, 0, 0)))
        # Manomètre : boîtier de laiton, cadran crème, aiguille rouge, graduations
        ym = y + sy * 0.1
        out[LAITON].append(T(prisme(16, [0.25, 0.25, 0.22], [0, 0.1, 0.13]), (0.5, y, 1.95), (-90 * sy, 0, 0)))
        out[CADRAN].append(T(prisme(16, [0.19, 0.19], [0, 0.135]), (0.5, y, 1.95), (-90 * sy, 0, 0)))
        out[ROUGE].append(T(B(0.03, 0.02, 0.16), (0.5 + 0.05, y + sy * 0.145, 1.95 + 0.04), (0, 35 * sy, 0)))
        for k in range(7):
            a = math.radians(-120 + k * 40)
            out[FER].append(T(B(0.015, 0.01, 0.045), (0.5 + math.sin(a) * 0.15, y + sy * 0.14, 1.95 + math.cos(a) * 0.15), (0, -math.degrees(a) * sy, 0)))
        # Boîte de vannes à droite (retour de Roman du 17/12 : des engrenages au mur ne servent à rien) : le tuyau du
        # manomètre y descend, deux volants règlent la pression, une conduite repart dans le sol.
        out[FER].append(T(B(0.62, 0.16, 0.78, 0.02), (1.35, y + sy * 0.08, 1.2)))
        out[LAITON].append(T(B(0.66, 0.18, 0.05, 0.01), (1.35, y + sy * 0.09, 1.61)))
        for sx in (-1, 1):
            for sz in (-1, 1):
                out[LAITON].append(rivet((1.35 + sx * 0.26, y + sy * 0.165, 1.2 + sz * 0.32), 0.02, 'y', sy))
        for cz in (1.38, 1.02):
            out[LAITON].append(T(L.tore(0.1, 0.018, 12, 4), (1.35, y + sy * 0.25, cz), (90, 0, 0)))
            out[FER].append(T(prisme(6, [0.03, 0.03], [0, 0.1]), (1.35, y + sy * 0.16, cz), (-90 * sy, 0, 0)))
            out[ROUGE].append(T(B(0.05, 0.02, 0.05, 0.005), (1.35, y + sy * 0.26, cz)))
        out[CUIVRE].append(tuyau_droit((1.35, yt, 2.55), (1.35, yt, 1.62), 0.045))
        out[CUIVRE].append(L.tube((0.5, yt, 2.65), (1.35, yt, 2.65), (1.35, yt, 2.55), 0.05, 0.05, 10, 4))
        out[CUIVRE].append(tuyau_droit((1.35, yt, 0.8), (1.35, yt, 0.3), 0.05))
        out[LAITON].append(collier((1.35, yt, 2.2), 0.065))
        out[LAITON].append(collier((1.35, yt, 0.55), 0.065))
        # Plaque de laiton rivetée (plaque d'atelier, sans aucun blason)
        out[LAITON].append(T(B(0.6, 0.03, 0.34, 0.01), (-0.55, y + sy * 0.055, 1.45)))
        out[BRONZE].append(T(B(0.48, 0.02, 0.05), (-0.55, y + sy * 0.07, 1.5)))
        out[BRONZE].append(T(B(0.34, 0.02, 0.04), (-0.55, y + sy * 0.07, 1.4)))
        for sx in (-1, 1):
            for sz in (-1, 1):
                out[FER].append(rivet((-0.55 + sx * 0.25, y + sy * 0.07, 1.45 + sz * 0.12), 0.018, 'y', sy))
    else:
        # Variante sobre : un tuyau horizontal bas, une vanne, une bouche de vapeur
        yt = y + sy * 0.12
        out[CUIVRE].append(tuyau_droit((-1.95, yt, 0.62), (1.95, yt, 0.62), 0.05))
        for x in (-1.3, 0.0, 1.3):
            out[LAITON].append(collier((x, yt, 0.62), 0.065, 'x'))
            out[FER].append(T(B(0.05, 0.12, 0.05), (x + 0.12, y + sy * 0.06, 0.62)))
        out[LAITON].append(T(L.tore(0.11, 0.02, 12, 4), (0.65, yt + sy * 0.11, 0.62), (90, 0, 0)))
        out[FER].append(T(prisme(6, [0.03, 0.03], [0, 0.11]), (0.65, yt, 0.62), (-90 * sy, 0, 0)))
        # Bouche de ventilation ronde en haut, cerclée de laiton
        # (à gauche : le milieu du module reste libre pour la lampe à gaz)
        out[LAITON].append(T(prisme(14, [0.3, 0.3, 0.26], [0, 0.06, 0.09]), (-1.1, y, 2.05), (-90 * sy, 0, 0)))
        out[FER].append(T(prisme(14, [0.24, 0.24], [0, 0.095]), (-1.1, y, 2.05), (-90 * sy, 0, 0)))
        for k in range(5):
            out[LAITON].append(T(B(0.44, 0.03, 0.035), (-1.1, y + sy * 0.1, 2.05 - 0.16 + k * 0.08)))
    return out


def mur(r, rnd, variante):
    """Module de mur : cœur de pierre sombre en gros blocs, habillé sur les deux faces."""
    blocs = []
    for i, (z0, z1) in enumerate(((0.0, 0.75), (0.75, 1.5), (1.5, 2.25), (2.25, 3.0))):
        decal = 0.5 if i % 2 else 0.0
        bornes = sorted({-2.0, 2.0} | {x for x in (-1.5 + decal, -0.5 + decal, 0.5 + decal, 1.5 + decal) if -2 < x < 2})
        for a, b in zip(bornes, bornes[1:]):
            bm = B(b - a - 0.02, EM, z1 - z0 - 0.02, 0.02)
            blocs.append(T(bm, ((a + b) / 2, 0, (z0 + z1) / 2)))
    piece("Blocs", blocs, MUR, r, 0, HMU)
    tout = {}
    for sy in (-1, 1):
        for t, l in face_mur("face", rnd, variante, sy).items(): tout.setdefault(t, []).extend(l)
    for t, l in tout.items():
        if l: piece("p", l, t, r, 0, HMU)


def mur_a(r, rnd): mur(r, rnd, "A")
def mur_b(r, rnd): mur(r, rnd, "B")


# ---------- Porte double ----------

PL, PH, PE = 1.22, 2.4, 0.14   # largeur d'un battant, hauteur, épaisseur
HUB_Z, HUB_R = 1.62, 0.3       # hublot : centre (sur le bord commun des deux battants) et rayon


def battant(nom, s, racine):
    """Battant dont la charnière est à l'origine de l'objet ; il s'étend vers s * x (s = +1 : Battant G)."""
    o = L.vide(nom, (-s * PL, 0, 0), racine)
    bm = {FER: [], LAITON: [], VERRE: [], ACIER: []}
    def X(x): return s * x
    # Tôle en deux panneaux (bas et haut), avec le cadre de laiton par-dessus
    bm[FER].append(T(B(PL - 0.01, PE, PH - 0.02, 0.012, centre_bas=True), (X(PL / 2), 0, 0.01)))
    for z0, z1 in ((0.12, 1.02), (1.12, 2.3)):
        for sy in (-1, 1):
            bm[ACIER].append(T(B(PL - 0.34, 0.025, z1 - z0, 0.01, centre_bas=True), (X(PL / 2 - 0.06), sy * (PE / 2 + 0.01), z0)))
    ef = PE + 0.04
    for x0, x1, z0, z1 in ((0.0, PL, 0.0, 0.1), (0.0, PL, PH - 0.1, PH), (0.0, 0.1, 0.1, PH - 0.1), (PL - 0.06, PL, 0.1, PH - 0.1),
                           (0.0, PL, 1.02, 1.12)):
        bm[LAITON].append(T(B(x1 - x0, ef, z1 - z0, 0.012, centre_bas=True), (X((x0 + x1) / 2), 0, z0)))
    # Rivets sur le cadre et la traverse
    for sy in (-1, 1):
        yv = sy * (ef / 2)
        for k in range(6):
            x = 0.12 + k * (PL - 0.24) / 5
            for z in (0.05, 1.07, PH - 0.05):
                bm[FER].append(rivet((X(x), yv, z), 0.02, 'y', sy))
    # Hublot : demi-anneau de laiton et demi-vitre, centrés sur le bord commun (x = PL)
    a0, a1 = (math.pi / 2, 3 * math.pi / 2) if s > 0 else (-math.pi / 2, math.pi / 2)
    bm[LAITON].append(T(arc(HUB_R - 0.02, HUB_R + 0.07, a0, a1, 10, PE + 0.07), (X(PL), 0, HUB_Z)))
    bm[VERRE].append(T(secteur(HUB_R - 0.01, a0, a1, 10, PE + 0.02), (X(PL), 0, HUB_Z)))
    for k in range(5):
        a = a0 + (a1 - a0) * (k + 0.5) / 5
        for sy in (-1, 1):
            bm[FER].append(rivet((X(PL) + math.cos(a) * (HUB_R + 0.025), sy * (PE / 2 + 0.035), HUB_Z + math.sin(a) * (HUB_R + 0.025)), 0.016, 'y', sy))
    # Charnières (nœuds de laiton) et poignée-levier
    for z in (0.35, 1.2, 2.05):
        bm[LAITON].append(prisme(8, [0.05, 0.05], [z - 0.13, z + 0.13], rot=math.pi / 8))
        bm[FER].append(T(B(0.22, PE + 0.05, 0.08, 0.01), (X(0.1), 0, z)))
    for sy in (-1, 1):
        yp = sy * (PE / 2 + 0.06)
        bm[LAITON].append(T(B(0.06, 0.04, 0.36, 0.01), (X(PL - 0.17), sy * (PE / 2 + 0.02), 1.0)))
        bm[LAITON].append(L.membre((X(PL - 0.17), yp, 0.86), (X(PL - 0.17), yp, 1.14), 0.025, 0.025, 6))
    # Le battant est modélisé autour de sa charnière (repère de l'objet).
    for t, l in bm.items():
        ob = piece(nom + "_p", l, t, None, 0, PH)
        ob.parent = o
    return o


def porte(r, rnd):
    battant("Battant G", +1, r)
    battant("Battant D", -1, r)


# ---------- Lampe à gaz murale (remplace les torches) ----------

def lampe_gaz(r, rnd):
    """Applique de laiton (platine au mur en +y), bras coudé, robinet, globe de verre lumineux, chapeau.
    Origine : bas de la platine contre le mur ; le globe est à ~0,48 m au-dessus, 0,3 m devant le mur."""
    lai, fer, vi = [], [], []
    lai.append(T(prisme(8, [0.09, 0.09, 0.07], [0, 0.03, 0.045], rot=math.pi / 8), (0, 0.0, 0.18), (90, 0, 0)))
    lai.append(L.tube((0, -0.04, 0.18), (0, -0.3, 0.16), (0, -0.3, 0.3), 0.025, 0.025, 8, 6))
    lai.append(prisme(10, [0.07, 0.085, 0.07], [0.0, 0.03, 0.06]))           # coupelle sous le globe
    lai[-1] = T(lai[-1], (0, -0.3, 0.3))
    vi.append(T(prisme(10, [0.06, 0.11, 0.12, 0.1, 0.06], [0.0, 0.06, 0.12, 0.2, 0.26]), (0, -0.3, 0.36)))
    lai.append(T(prisme(10, [0.075, 0.075, 0.05, 0.03], [0.0, 0.025, 0.06, 0.1]), (0, -0.3, 0.61)))  # chapeau
    lai.append(T(L.tore(0.035, 0.008, 8, 4), (0, -0.3, 0.73), (90, 0, 0)))
    fer.append(T(B(0.07, 0.025, 0.025), (0.045, -0.2, 0.18)))                 # clé du robinet
    # Tige scellée dans le mur (cachée) : le dos du modèle est posé sur la face des murs habillés (épaisseur 0,6) ;
    # la platine tombe alors contre les plaques de fer du mur.
    fer.append(L.membre((0, 0.0, 0.18), (0, 0.18, 0.18), 0.02, 0.02, 4))
    fer.append(rivet((0, -0.045, 0.24), 0.014, 'y', -1))
    fer.append(rivet((0, -0.045, 0.12), 0.014, 'y', -1))
    piece("Laiton", lai, LAITON, r, 0, 0.75)
    piece("Fer", fer, FER, r, 0, 0.75)
    lueur(piece("Globe", vi, GLOBE, r, 0.36, 0.62))


# Sols : remplacés le 17/12 par le pavé de pierre (etage1_sol.py, mode « etage3 », modules Sol3_Pave_*) ;
# les fonctions des dalles de métal ci-dessus ne sont plus exportées.
MODELES = {
    "Mur3_A": mur_a,
    "Mur3_B": mur_b,
    "Porte3_Double": porte,
    "Lampe3_Gaz": lampe_gaz,
}


def principal():
    os.makedirs(SORTIE, exist_ok=True)
    if APERCUS: os.makedirs(APERCUS, exist_ok=True)
    for i, (nom, f) in enumerate(MODELES.items()):
        L.reset()
        global _lueur
        _lueur = None
        L._mat = None
        r = L.vide(nom)
        f(r, random.Random(31 + i))
        bpy.context.view_layer.update()
        if nom.startswith("Porte"):
            for b in list(r.children):
                assembler(b, b.name + " (maillage)")
        else:
            assembler(r, nom)
        bpy.context.view_layer.update()
        print("MODELE", nom, "TRIANGLES", L.triangles())
        if APERCUS: L.apercu(APERCUS + "/" + nom + ".png", taille=420, vues=2, yaw=45, pitch=40, marge=1.05)
        L.exporter(SORTIE + "/" + nom + ".fbx")


principal()
