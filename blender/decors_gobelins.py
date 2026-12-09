# Décors faits par les gobelins (étage 2), style KayKit (facettes, chanfreins francs) : ils ne construisent qu'en bois.
# Bois mélangé : planches neuves claires et vieux bois sombre, clous de fer.
# Usage : blender -b --factory-startup -P decors_gobelins.py -- <nom> apercu.png [sortie.fbx]
#   nom : panneau | panneau_petit | etai | plancher | barricade | pile | torche | feu_pierres | feu_tonneau
#   série ancienne (bois massif, ferrures) : panneau_ancien | panneau_petit_ancien | etai_ancien | plancher_ancien |
#   barricade_ancien | pile_ancien | torche_ancien
# Repère Blender : z en haut, posé en z = 0 ; les panneaux muraux sont plaqués contre un mur en y = 0 (côté -y visible).
# Les feux ont un objet « Flammes » à part (animé dans Unity) : flammes des braseros de l'étage 1 (feu_pierres, torche)
# et variante en langues fines (feu_tonneau).
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme, membre, tore
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0]
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)
# Matériaux : nom de l'objet -> (case de la palette, haut du dégradé, bas du dégradé).
# Deux teintes de bois proches (neuf un peu plus clair) ; bois ancien : brun sombre et brun gris patiné.
MATS = {"BoisClair": ((1, 1), 0.75, 1.0), "BoisSombre": (L.BOIS, 0.1, 0.45),
        "BoisAncien": ((7, 0), 0.1, 0.5), "BoisPatine": ((7, 0), 0.35, 0.8),
        "Corde": ((1, 3), 0.6, 0.9), "Fer": (L.PIERRE_SOMBRE, 0.2, 0.8), "Rouille": ((2, 0), 0.3, 0.8),
        "Rats": ((2, 0), 0.45, 0.95), "Queues": ((2, 2), 0.3, 0.6), "Pierres": (L.PIERRE, 0.15, 0.75),
        "Charbons": (L.NOIR, 0.3, 0.9)}
CLAIR, SOMBRE, CORDE, FER, ROUILLE, ROTI, QUEUE = "BoisClair", "BoisSombre", "Corde", "Fer", "Rouille", "Rats", "Queues"
ANCIEN = NOM.endswith("_ancien")
if ANCIEN: CLAIR, SOMBRE = "BoisAncien", "BoisPatine"
rnd = random.Random(7)

# --- pièces : chaque matériau = un objet (bois clair, bois sombre, fer, corde…) ---
lots = {}
def ajoute(case, bm): lots.setdefault(case, []).append(bm); return bm
def bois(bm, clair=None):
    return ajoute(CLAIR if (rnd.random() < 0.5 if clair is None else clair) else SOMBRE, bm)

def planche(longueur, largeur, ep, pos, rot=(0, 0, 0), clair=None, bout_casse=False):
    """Planche le long de z (debout), un peu irrégulière ; bout_casse : extrémité en biseau."""
    bm = B(largeur, ep, longueur, 0.008, (1.0, 1.0), True)
    if bout_casse:
        for v in bm.verts:
            if v.co.z > longueur * 0.9: v.co.z -= (v.co.x / largeur + 0.5) * longueur * 0.12
    return bois(T(bm, pos, rot), clair)

def clou(pos, rot=(0, 0, 0)):
    ajoute(FER, T(B(0.035, 0.035, 0.02, 0.006), pos, rot))

def corde(a, b, r=0.022):
    ajoute(CORDE, membre(a, b, r, r, 6))

def ligature(c, axe_z=True, r=0.07):
    """Tour de corde (tore) autour d'un point."""
    ajoute(CORDE, T(tore(r, 0.02, 10, 4), c, (0, 0, 0) if axe_z else (90, 0, 0)))

def rat(pos, rot=(0, 0, 0), echelle=1.0):
    """Rat rôti : corps fuselé, museau, oreilles rondes, queue rose ; pattes repliées. Axe du corps selon x."""
    e = echelle
    pieces = [T(L.sphere(0.09 * e, 8, 6, 1.6, 0.85, 0.8), (0, 0, 0)),
              membre((0.13 * e, 0, 0.0), (0.24 * e, 0, -0.015 * e), 0.055 * e, 0.012 * e, 6),
              T(L.sphere(0.03 * e, 6, 4, 1, 0.4, 1), (0.13 * e, 0.04 * e, 0.05 * e)),
              T(L.sphere(0.03 * e, 6, 4, 1, 0.4, 1), (0.13 * e, -0.04 * e, 0.05 * e))]
    corps = L.fusionner(*pieces)
    ajoute(ROTI, T(corps, pos, rot))
    q = membre((-0.13 * e, 0, 0), (-0.32 * e, 0, -0.05 * e), 0.018 * e, 0.006 * e, 5)
    ajoute(QUEUE, T(q, pos, rot))

def flammes_braseros(pos, r=0.3, h=0.9):
    return [T(L.flamme(r, h), pos), T(L.flamme(r * 0.6, h * 0.58, niveaux=1, dos=0.1), (pos[0] + r * 0.72, pos[1] + 0.04, pos[2]), (0, 0, 40)),
            T(L.flamme(r * 0.58, h * 0.53, niveaux=1, dos=0.1), (pos[0] - r * 0.7, pos[1] + 0.05, pos[2]), (0, 0, -50))]

def flammes_langues(pos, r=0.3, h=0.9):
    """Variante : bouquet de langues fines et penchées (feu plus nerveux)."""
    out = []
    for i in range(7):
        a = 2 * math.pi * i / 7 + rnd.uniform(-0.3, 0.3)
        d = rnd.uniform(0.25, 0.75) * r if i else 0.0
        hh = h * (1.0 if i == 0 else rnd.uniform(0.45, 0.75))
        f = L.flamme(r * (0.42 if i == 0 else 0.3), hh, niveaux=1, dos=0.18)
        out.append(T(f, (pos[0] + math.cos(a) * d, pos[1] + math.sin(a) * d, pos[2]),
                     (math.cos(a) * 14 * (d > 0), -math.sin(a) * 14 * (d > 0), rnd.uniform(0, 360))))
    return out

def finir(racine, feux=None, base=(0, 0, 0), h=0.9):
    """feux : flammes construites autour de l'origine, placées en base (objet Feu > Flammes, animé dans Unity)."""
    for nom, bms in lots.items():
        o = L.objet(nom, L.fusionner(*bms), racine); L.plat(o)
        case, cl, so = MATS[nom]
        L.peindre(o, case, clair=cl, sombre=so)
    if feux:
        f = L.vide("Feu", base, racine)
        o = L.objet("Flammes", L.fusionner(*feux), f); L.lisser(o, 180); L.bpy.context.view_layer.update()
        L.peindre(o, L.FEU, base[2], base[2] + h, clair=0.995, sombre=0.05)
        o.data.materials.clear(); o.data.materials.append(L.materiau_feu(0.25))

# ================= Série ancienne : bois massif, ferrures, proportions de conte (rénovations de gnome) =================
def rivet(pos, rot=(0, 0, 0), r=0.035):
    ajoute(FER, T(prisme(6, [r, r * 0.7, 0.0], [0, 0.018, 0.026]), pos, rot))

def volute(pos, rot=(0, 0, 0)):
    """Petite boucle de fer forgé au bout d'une penture."""
    ajoute(FER, T(tore(0.05, 0.016, 8, 4), pos, (90 + rot[0], rot[1], rot[2])))

def poutre(longueur, larg, ep, bombe=0.0, evase=1.0, courbe=0.0, bout="droit", bout_bas="droit", n=6,
           releve=0.0, symetrique=False, onde=False):
    """Madrier le long de z (de 0 à longueur), section larg x ep. bombe : ventre (fraction) ; evase : largeur du haut
    / largeur du bas ; courbe : flèche en x (fraction de la longueur) ; onde : courbe en S ; releve : bouts relevés
    (en x, pour une pièce couchée) ; symetrique : l'évasement part du milieu vers les deux bouts ; bout / bout_bas :
    droit, pointe ou rond."""
    ts = [i / n for i in range(n + 1)]
    def largeur(t):
        e = 1 + (evase - 1) * (abs(2 * t - 1) if symetrique else t)
        return larg * e * (1 + bombe * math.sin(math.pi * t))
    def dx(t):
        d = courbe * longueur * (math.sin(2 * math.pi * t) if onde else math.sin(math.pi * t))
        return d + releve * longueur * (2 * t - 1) ** 4
    k = ep / larg
    rayons = [largeur(t) / math.sqrt(2) for t in ts]
    hauteurs = [t * longueur for t in ts]
    decal = [(dx(t), 0) for t in ts]
    def capuchon(forme, t_bout, sens):
        r0 = largeur(t_bout) / math.sqrt(2)
        z0 = t_bout * longueur
        if forme == "pointe": return [(r0 * 0.02, z0 + sens * larg * 0.55)]
        if forme == "rond": return [(r0 * 0.8, z0 + sens * larg * 0.2), (r0 * 0.4, z0 + sens * larg * 0.36)]
        return []
    haut = capuchon(bout, 1.0, 1)
    bas = capuchon(bout_bas, 0.0, -1)
    rayons = [r_ for r_, _ in reversed(bas)] + rayons + [r_ for r_, _ in haut]
    hauteurs = [z for _, z in reversed(bas)] + hauteurs + [z for _, z in haut]
    decal = [decal[0]] * len(bas) + decal + [decal[-1]] * len(haut)
    return prisme(4, rayons, hauteurs, rx=1.0, ry=k, rot=math.pi / 4, decal=decal)

L.reset()

if NOM in ("panneau", "panneau_petit"):
    # Planches verticales clouées sur deux traverses, bouchant un trou de mur (plaquées contre y = 0, vues depuis -y).
    grand = NOM == "panneau"
    r = L.vide("Panneau" if grand else "PanneauPetit")
    n, larg, haut = (6, 0.26, 1.9) if grand else (4, 0.24, 1.1)
    x0 = -(n - 1) * larg / 2
    for i in range(n):
        lg = haut * rnd.uniform(0.85, 1.05)
        planche(lg, larg * 0.95, 0.05, (x0 + i * larg + rnd.uniform(-0.02, 0.02), -0.05, rnd.uniform(0.0, 0.12)),
                (0, rnd.uniform(-3, 3), 0), bout_casse=rnd.random() < 0.4)
    for z in ((0.3, haut * 0.8) if grand else (0.25, haut * 0.75)):
        tr = B(n * larg + 0.15, 0.05, 0.16, 0.008)
        bois(T(tr, (rnd.uniform(-0.05, 0.05), -0.1, z + 0.06), (0, rnd.uniform(-6, 6), 0)), clair=False)
        for i in range(n): clou((x0 + i * larg, -0.13, z + 0.06))
    if grand:   # écharpe en diagonale
        bois(T(B(0.16, 0.05, math.hypot(n * larg, haut * 0.5) * 0.95, 0.008), (0, -0.15, haut * 0.55), (0, 58, 0)), clair=True)
    finir(r)

elif NOM == "etai":
    # Étai contre un mur fissuré : poteau, chapeau sous une poutre plaquée au mur, jambe de force, cales au pied.
    r = L.vide("Etai")
    h = 2.6
    bois(T(B(0.2, 0.2, h, 0.02, (1, 1), True), (0, -0.35, 0), (0, 0, 0)), clair=False)                  # poteau
    bois(T(B(1.6, 0.22, 0.2, 0.02), (0, -0.2, h + 0.1)), clair=False)                                    # chapeau
    for s in (-1, 1):                                                                                     # jambes de force
        bois(membre((0, -0.35, h - 0.75), (s * 0.68, -0.32, h + 0.02), 0.06, 0.06, 4, rot=math.pi / 4), clair=True)
        clou((s * 0.62, -0.45, h - 0.02), (90, 0, 0))
    bois(T(B(0.5, 0.35, 0.12, 0.015, (1, 1), True), (0, -0.35, 0)), clair=True)                         # semelle
    for s in (-1, 1): bois(T(B(0.12, 0.3, 0.08, 0.01, (1, 1), True), (s * 0.18, -0.35, 0.12), (0, s * 12, 0)), clair=False)  # cales
    for c in ((0, -0.24, h - 0.3), (0.3, -0.24, h + 0.1), (-0.3, -0.24, h + 0.1)): clou(c, (90, 0, 0))
    ligature((0, -0.35, 1.9), r=0.13)
    finir(r)

elif NOM == "plancher":
    # Plancher de fortune jeté sur un trou du sol : 2 m x 1.6 m, planches de travers, clous, une planche cassée.
    r = L.vide("Plancher")
    for i in range(7):
        y = -0.72 + i * 0.24
        lg = rnd.uniform(1.8, 2.1)
        p = B(lg, 0.22, 0.05, 0.008, (1, 1), True)
        if i == 4:      # planche fendue : deux morceaux
            p = B(lg * 0.45, 0.22, 0.05, 0.008, (1, 1), True)
            bois(T(p, (-lg * 0.27, y, 0.06), (0, -4, rnd.uniform(-3, 3))))
            p = B(lg * 0.4, 0.22, 0.05, 0.008, (1, 1), True)
            bois(T(p, (lg * 0.3, y, 0.05), (0, 3, rnd.uniform(-3, 3))))
            continue
        bois(T(p, (rnd.uniform(-0.08, 0.08), y, 0.06), (0, 0, rnd.uniform(-3, 3))))
        for x in (-0.8, 0.8): clou((x, y, 0.115))
    for x in (-0.8, 0.8): bois(T(B(0.16, 1.75, 0.07, 0.01, (1, 1), True), (x, 0, 0.0)), clair=False)   # lambourdes
    finir(r)

elif NOM == "barricade":
    # Barricade : deux chevalets en X reliés par des planches clouées en travers (~2 m x 1.1 m).
    r = L.vide("Barricade")
    for x in (-0.8, 0.8):
        for s in (-1, 1):
            bois(T(B(0.12, 0.12, 1.35, 0.012, (1, 1), True), (x, s * 0.28, 0), (s * 28, 0, 0)), clair=False)
        ligature((x, 0, 0.62), False, 0.1)
    for z, a in ((0.55, 4), (0.85, -6), (1.05, 3)):
        bois(T(B(2.3, 0.05, 0.22, 0.008), (rnd.uniform(-0.1, 0.1), -0.08, z), (0, a, 0)))
        for x in (-0.8, 0.8): clou((x, -0.11, z), (90, 0, 0))
    planche(1.0, 0.22, 0.05, (0.2, -0.14, 0.15), (0, 35, 0), clair=True, bout_casse=True)
    finir(r)

elif NOM == "pile":
    # Pile de planches et de poutres en attente, avec un marteau et des clous éparpillés.
    r = L.vide("Pile")
    z = 0.0
    for i in range(5):
        lg = rnd.uniform(1.6, 2.0)
        for k in range(3 if i % 2 == 0 else 2):
            bois(T(B(lg, 0.22, 0.05, 0.008, (1, 1), True), (rnd.uniform(-0.1, 0.1), -0.25 + k * 0.24 + (0.12 if i % 2 else 0), z),
                   (0, 0, rnd.uniform(-5, 5))))
        z += 0.055
    for s in (-1, 1): bois(T(B(0.12, 0.8, 0.1, 0.012, (1, 1), True), (s * 0.6, 0, -0.1)), clair=False)
    ajoute(FER, T(B(0.06, 0.16, 0.06, 0.01), (0.35, -0.55, 0.03)))                                       # tête du marteau
    bois(T(B(0.035, 0.035, 0.34, 0.008), (0.35, -0.38, 0.03), (90, 0, 0)), clair=False)                 # manche
    for i in range(6): clou((rnd.uniform(-0.6, 0.6), rnd.uniform(-0.55, -0.4), 0.01), (0, 0, rnd.uniform(0, 90)))
    finir(r)

elif NOM == "torche":
    # Torche sur pied : trépied de trois bâtons liés par une corde, pot de feu en fer posé au sommet (~1.7 m).
    r = L.vide("Torche")
    sommet = Vector((0, 0, 1.45))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.3
        pied = Vector((math.cos(a) * 0.45, math.sin(a) * 0.45, 0))
        haut = sommet + (sommet - pied).normalized() * 0.22
        bois(membre(tuple(pied), tuple(haut), 0.045, 0.035, 6, rot=rnd.uniform(0, 1)), clair=k == 1)
    ligature(sommet + Vector((0, 0, -0.08)), r=0.075)
    ligature(sommet + Vector((0, 0, -0.16)), r=0.085)
    ajoute(FER, prisme(8, [0.1, 0.2, 0.24, 0.24, 0.2], [1.5, 1.56, 1.66, 1.74, 1.74], rot=math.pi / 8))      # pot
    ajoute(ROUILLE, T(tore(0.235, 0.025, 8, 4), (0, 0, 1.73), (0, 0, 22.5)))
    ajoute("Charbons", prisme(8, [0.2, 0.12, 0.0], [1.7, 1.76, 1.78], rot=math.pi / 8))                       # braises
    finir(r, flammes_braseros((0, 0, 0), 0.2, 0.62), (0, 0, 1.72), 0.62)

elif NOM == "feu_pierres":
    # Feu de camp : cercle de pierres, bûches en tipi, broche sur deux fourches avec trois rats qui rôtissent.
    r = L.vide("FeuPierres")
    for k in range(10):
        a = 2 * math.pi * k / 10
        c = L.bmesh.new(); L.bmesh.ops.create_icosphere(c, subdivisions=1, radius=rnd.uniform(0.12, 0.16))
        ajoute("Pierres", T(c, (math.cos(a) * 0.55, math.sin(a) * 0.55, 0.06), (rnd.uniform(0, 30), 0, rnd.uniform(0, 90)), (1.2, 1, 0.75)))
    for k in range(5):
        a = 2 * math.pi * k / 5
        bois(membre((math.cos(a) * 0.38, math.sin(a) * 0.38, 0.02), (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.42), 0.055, 0.04, 6), clair=False)
    ajoute("Charbons", prisme(8, [0.36, 0.2, 0.0], [0.0, 0.05, 0.07]))
    for s in (-1, 1):       # fourches
        x = s * 0.78
        bois(membre((x, 0, 0), (x, 0, 0.78), 0.035, 0.03, 6), clair=False)
        bois(membre((x, 0, 0.7), (x + s * 0.12, 0, 0.92), 0.025, 0.02, 5), clair=False)
        bois(membre((x, 0, 0.7), (x - s * 0.1, 0, 0.9), 0.025, 0.02, 5), clair=False)
    bois(membre((-0.95, 0, 0.8), (0.95, 0, 0.8), 0.022, 0.022, 6), clair=True)                          # broche
    bois(membre((0.95, 0, 0.8), (0.95, -0.18, 0.8), 0.02, 0.02, 5), clair=True)                          # manivelle
    for i, x in enumerate((-0.38, 0.0, 0.38)):
        rat((x, 0, 0.8), (rnd.uniform(-20, 20) + i * 120, 0, 0), 1.25)
    finir(r, flammes_braseros((0, 0, 0), 0.3, 0.75), (0, 0, 0.08), 0.75)

elif NOM == "feu_tonneau":
    # Feu dans un demi-tonneau de fer rouillé ; rats embrochés sur des bâtons plantés en biais autour.
    r = L.vide("FeuTonneau")
    ajoute(FER, prisme(12, [0.36, 0.42, 0.44, 0.42], [0.0, 0.2, 0.38, 0.55]))
    for z in (0.08, 0.45): ajoute(ROUILLE, T(tore(0.43 if z < 0.3 else 0.44, 0.03, 12, 4), (0, 0, z)))
    for k in range(6):                     # gros rivets
        a = 2 * math.pi * k / 6
        ajoute(ROUILLE, T(B(0.06, 0.06, 0.06, 0.012), (math.cos(a) * 0.45, math.sin(a) * 0.45, 0.45), (0, 0, math.degrees(a))))
    ajoute("Charbons", prisme(12, [0.38, 0.25, 0.0], [0.5, 0.55, 0.57]))
    for k in range(4):
        a = 2 * math.pi * k / 4 + 0.4
        d = Vector((math.cos(a), math.sin(a), 0))
        bas = d * 0.85
        haut = d * 0.42 + Vector((0, 0, 1.05))
        bois(membre(tuple(bas), tuple(haut), 0.025, 0.018, 5), clair=k % 2 == 0)
        p = bas + (haut - bas) * 0.72
        dirn = (haut - bas).normalized()
        yaw = math.degrees(math.atan2(dirn.y, dirn.x))
        pitch = -math.degrees(math.asin(dirn.z))
        rat(tuple(p), (0, pitch, yaw), 1.1)
    finir(r, flammes_langues((0, 0, 0), 0.32, 0.85), (0, 0, 0.52), 0.85)

elif NOM in ("panneau_ancien", "panneau_petit_ancien"):
    # Panneau de gros madriers bombés à bouts pointus ou arrondis, plus hauts au centre (silhouette en arc), un peu
    # en éventail, entre deux montants tordus coiffés d'une boule ; pentures de fer à volutes, gros rivets ronds.
    grand = NOM == "panneau_ancien"
    r = L.vide("PanneauAncien" if grand else "PanneauPetitAncien")
    n, larg, haut = (6, 0.32, 1.9) if grand else (4, 0.32, 1.15)
    x0 = -(n - 1) * larg / 2
    for i in range(n):
        u = (i - (n - 1) / 2) / ((n - 1) / 2)                   # -1 .. 1
        h = haut * (1.12 - 0.22 * u * u) * rnd.uniform(0.95, 1.03)
        pm = poutre(h, larg * rnd.uniform(0.92, 1.0), 0.1, bombe=0.12, evase=rnd.uniform(0.85, 1.1),
                    courbe=rnd.uniform(-0.03, 0.03), bout=("pointe", "rond")[i % 2])
        bois(T(pm, (x0 + i * larg, -0.06, 0.0), (0, -u * 4, 0)), clair=i % 3 == 1)
    for s_ in (-1, 1):                     # montants tordus et boules
        xm = s_ * (n * larg / 2 + 0.12)
        bois(T(poutre(haut * 1.05, 0.22, 0.22, bombe=0.2, courbe=s_ * 0.05), (xm, -0.08, 0)), clair=False)
        bois(T(L.sphere(0.15, 8, 6), (xm + s_ * haut * 1.05 * 0.05 * 0.3, -0.08, haut * 1.05 + 0.1)), clair=False)
    for z in ((0.35, haut * 0.68) if grand else (0.3, haut * 0.66)):
        ajoute(FER, T(B(n * larg + 0.3, 0.03, 0.12, 0.01), (0, -0.125, z), (0, rnd.uniform(-2, 2), 0)))
        for s_ in (-1, 1): volute((s_ * (n * larg / 2 + 0.2), -0.125, z + 0.06))
        for i in range(n): rivet((x0 + i * larg, -0.14, z), (90, 0, 0), 0.045)
    finir(r)

elif NOM == "etai_ancien":
    # Étai de conte : poteau ventru et un peu penché sur une grosse pierre ronde, chapeau aux bouts relevés,
    # contrefiches courbes, gros collier de fer à volutes.
    r = L.vide("EtaiAncien")
    h = 2.6
    c = L.bmesh.new(); L.bmesh.ops.create_icosphere(c, subdivisions=1, radius=0.32)
    ajoute("Pierres", T(c, (0, -0.4, 0.1), (0, 0, 20), (1.1, 1.1, 0.6)))
    bois(T(poutre(h - 0.2, 0.32, 0.32, bombe=0.25, evase=0.8, courbe=0.04), (0, -0.4, 0.18)), clair=False)
    chap = poutre(2.4, 0.3, 0.3, bombe=0.15, evase=0.7, courbe=0.0, bout="rond", bout_bas="rond", releve=-0.08, symetrique=True)
    bois(T(chap, (-1.2, -0.4, h + 0.08), (0, 90, 0)), clair=True)
    for s_ in (-1, 1):
        a = Vector((s_ * 0.12, -0.4, h - 0.85)); b = Vector((s_ * 0.85, -0.4, h + 0.02))
        m = (a + b) / 2 + Vector((s_ * -0.12, 0, 0.16))
        bois(L.tube(tuple(a), tuple(m), tuple(b), 0.1, 0.08, 6, 6), clair=True)
        rivet((s_ * 0.8, -0.52, h + 0.05), (90, 0, 0), 0.05)
    ajoute(FER, T(tore(0.24, 0.045, 8, 4), (0, -0.4, 1.45)))
    for s_ in (-1, 1): volute((s_ * 0.3, -0.4, 1.45), (90, 0, 0))
    finir(r)

elif NOM == "plancher_ancien":
    # Plancher posé sur un trou : gros madriers à bouts arrondis, un peu cintrés, de longueurs inégales, sur un cadre
    # de poutres tordues ; une trappe à anneau de fer, gros rivets ronds.
    r = L.vide("PlancherAncien")
    for i in range(6):
        y = -0.72 + i * 0.29
        lg = rnd.uniform(1.95, 2.3)
        pm = poutre(lg, 0.28, 0.09, bombe=0.08, evase=rnd.uniform(0.85, 1.15), courbe=rnd.uniform(-0.03, 0.03), bout="rond", bout_bas="rond")
        bois(T(pm, (-lg / 2 + rnd.uniform(-0.08, 0.08), y, 0.13), (0, 90, 0)), clair=i % 3 == 0)
        for x in (-0.85, 0.85): rivet((x, y, 0.18), r=0.04)
    for s_ in (-1, 1):
        bois(T(poutre(2.0, 0.2, 0.16, bombe=0.15, courbe=s_ * 0.04), (s_ * 0.85, -1.0, 0.0), (-90, 0, 0)), clair=False)
    ajoute(FER, T(tore(0.08, 0.018, 10, 4), (0.3, -0.14, 0.2)))                                        # anneau de trappe
    ajoute(FER, T(B(0.12, 0.08, 0.02, 0.005), (0.3, -0.06, 0.18)))
    finir(r)

elif NOM == "barricade_ancien":
    # Cheval de frise : grosse poutre ventrue traversée de pieux courbes et effilés, croisés en X, bagues de fer.
    r = L.vide("BarricadeAncien")
    bois(T(poutre(2.6, 0.3, 0.3, bombe=0.25, evase=0.75, bout="rond", bout_bas="rond", symetrique=True), (-1.3, 0, 0.62), (0, 90, 0)), clair=True)
    for i, x in enumerate((-0.9, -0.3, 0.3, 0.9)):
        for s_ in (-1, 1):
            ang = math.radians(rnd.uniform(44, 56))
            d = Vector((0, s_ * math.sin(ang), math.cos(ang)))
            c = Vector((x + s_ * 0.07, 0, 0.62))
            a, b = c - d * 0.75, c + d * 0.95
            m = (a + b) / 2 + Vector((rnd.uniform(-0.08, 0.08), 0, 0.08))
            bois(L.tube(tuple(a), tuple(m), tuple(b), 0.065, 0.006, 6, 6), clair=False)
        ajoute(FER, T(tore(0.19, 0.035, 8, 4), (x + 0.2, 0, 0.62), (0, 90, 0)))
    finir(r)

elif NOM == "pile_ancien":
    # Pile de grosses poutres ventrues aux bouts arrondis, sur deux traverses, tenue par une sangle de fer à volutes.
    r = L.vide("PileAncien")
    for s_ in (-1, 1): bois(T(poutre(1.1, 0.2, 0.14, bombe=0.15, bout="rond", bout_bas="rond", symetrique=True), (s_ * 0.7, -0.55, 0.07), (-90, 0, 0)), clair=False)
    rangs = [(-0.32, 0.0, 0.32), (-0.16, 0.16), (0.0,)]
    for k, ys in enumerate(rangs):
        for y in ys:
            lg = rnd.uniform(1.9, 2.3)
            pm = poutre(lg, 0.28, 0.26, bombe=0.2, evase=rnd.uniform(0.8, 1.15), courbe=rnd.uniform(-0.02, 0.02), bout="rond", bout_bas="rond")
            bois(T(pm, (-lg / 2, y, 0.27 + k * 0.25), (0, 90, 0)), clair=rnd.random() < 0.4)
    ajoute(FER, T(tore(0.48, 0.03, 12, 4), (0.45, 0, 0.5), (0, 90, 0), (1, 1.0, 1.15)))
    volute((0.45, -0.5, 0.75), (0, 0, 90))
    finir(r)

elif NOM == "torche_ancien":
    # Torche de conte : poteau effilé qui ondule, trois pieds en racines, corbeille de fer à pointes recourbées.
    r = L.vide("TorcheAncien")
    bois(T(poutre(1.75, 0.22, 0.22, bombe=0.1, evase=0.6, courbe=0.06, onde=True), (0, 0, 0.05)), clair=True)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        d = Vector((math.cos(a), math.sin(a), 0))
        bois(L.tube(tuple(Vector((0, 0, 0.45))), tuple(d * 0.25 + Vector((0, 0, 0.15))), tuple(d * 0.55), 0.09, 0.03, 6, 6), clair=False)
    ajoute(FER, T(tore(0.12, 0.03, 8, 4), (0.03, 0, 1.55)))
    ajoute(FER, prisme(8, [0.06, 0.24, 0.3, 0.3], [1.74, 1.82, 1.96, 2.0], rot=math.pi / 8))           # corbeille
    for k in range(8):
        a = 2 * math.pi * k / 8 + math.pi / 8
        p0 = Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, 1.99))
        o = Vector((math.cos(a), math.sin(a), 0))
        ajoute(FER, L.tube(tuple(p0), tuple(p0 + o * 0.1 + Vector((0, 0, 0.08))), tuple(p0 + o * 0.08 + Vector((0, 0, 0.18))), 0.022, 0.006, 4, 4))
    ajoute("Charbons", prisme(8, [0.27, 0.15, 0.0], [1.95, 2.01, 2.03], rot=math.pi / 8))
    finir(r, flammes_braseros((0, 0, 0), 0.24, 0.72), (0, 0, 1.97), 0.72)

else:
    raise SystemExit("nom inconnu : " + NOM)

print("TRIANGLES", L.triangles())
if SORTIE: L.apercu(SORTIE, taille=380, vues=2, yaw=35, marge=1.0)
if FBX: L.exporter(FBX)
