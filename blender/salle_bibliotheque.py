# Étage 2, salle du boss : l'ancienne bibliothèque des gnomes, pillée par les gobelins (Roman, 16/12).
# Lore : gnomes (3e étage) et gobelins (2e étage) cohabitaient ; les 4 chefs gobelins ont chassé les gnomes et
# détruit l'escalier ; seuls les chefs savent qu'une porte et un escalier secrets, cachés dans cette bibliothèque,
# montent dans la tour.
# Style : bois sombre des gnomes rehaussé de laiton (engrenages, rivets, rampes), livres de toutes les couleurs ;
# par-dessus, le bazar des gobelins (planches miel, livres brûlés, piles de livres en guise de meubles).
# Modèles :
# - Rayonnage_Mezzanine (4 m) / Rayonnage_Mezzanine_2 (2 m) : rayonnage haut + mezzanine en planches (décorative)
#   + rampe de laiton + second rayonnage sur la mezzanine ; dos contre le mur (z = 0), face vers -z, ~1,9 m de fond.
# - Porte_Secrete : module de 4 m dont le bas est un passage de pierre fermé par un rayonnage pivotant (vide
#   « Battant » à la charnière) ; derrière, Escalier_Secret (alcôve de 4 x 8 m qui monte dans le noir).
# - Rayonnage_Bas : meuble bas de 2 m (murs bas côté caméra).
# - Etagere_Renversee : rayonnage double de 3 m tombé, livres répandus (obstacle).
# - Pile_Livres_A/B/C : piles de livres (cassables d'un coup dans le jeu).
# - Feu_Eteint : feu de livres consumé (cendres, livres calcinés, braises « Braises » qui rougeoient, fumée dans
#   le jeu).
# - Trone_Livres : trône de livres empilés où les chefs sont assis au début.
# - Pupitre_Grimoire : lutrin de laiton, grimoire ouvert aux runes violettes (« Runes ») et râtelier vide : le bâton
#   de la phase 4 vient de là.
# - Table_Gobelins : plateau de planches sur des piles de livres, chopes, os, chandelle.
# - Globe_Gnome : planétaire de laiton renversé (obstacle).
# - Echelle_Gnome : échelle roulante appuyée à la mezzanine.
# - Pages_Sol : pages arrachées éparpillées ; Page : une page (particules du jeu) ; Livre_Lecture : livre ouvert.
# Repère : coordonnées Unity locales du modèle (x, z ; y = hauteur) via U() ; l'exporteur tourne de 180°.
# Usage : blender -b --factory-startup -P salle_bibliotheque.py -- <dossier_fbx> [Nom] [apercu]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
from mathutils import Vector, Matrix, noise

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DOSSIER = args[0] if args else None
APERCU = "apercu" in args
SEUL = next((a for a in args[1:] if a != "apercu"), None)

# Cases de la palette (col, ligne)
BOIS_GNOME = (4, 0)      # brun rouge sombre
LAITON = (5, 2)          # or / laiton
CUIVRE = (1, 3)          # bronze orangé
PIERRE = L.PIERRE
PLANCHE = (7, 3)         # bois gobelin (miel)
PAPIER = (0, 3)          # crème
NOIR = L.NOIR
CENDRE = (0, 0)          # gris foncé
FER = (2, 1)
ARCANE = (3, 1)          # violet
CUIR = (2, 0)
TISSU_ROUGE = (3, 2)
LIVRES = [(3, 2), (2, 3), (4, 3), (3, 1), (1, 3), (0, 2), (6, 2), (4, 1)]

# matériau de chaque groupe : (case, clair, sombre, dégradé sur la hauteur)
STYLE = {
    "Bois": (BOIS_GNOME, 0.35, 0.97, True), "Laiton": (LAITON, 0.08, 0.7, True), "Cuivre": (CUIVRE, 0.2, 0.8, True),
    "Pierre": (PIERRE, 0.08, 0.85, True), "PierreSombre": (L.PIERRE_SOMBRE, 0.1, 0.9, True), "Planches": (PLANCHE, 0.15, 0.75, True), "Papier": (PAPIER, 0.0, 0.35, False),
    "Suie": (NOIR, 0.55, 0.95, False), "Cendre": (CENDRE, 0.2, 0.7, False), "Braises": (L.FEU, 0.55, 0.85, False),
    "Fer": (FER, 0.3, 0.9, True), "Runes": (ARCANE, 0.0, 0.25, False), "Cuir": (CUIR, 0.4, 0.9, False),
    "Tissu": (TISSU_ROUGE, 0.3, 0.8, False), "Os": ((0, 1), 0.15, 0.6, False), "Cire": ((0, 1), 0.05, 0.35, False),
    "Flamme": (L.FEU, 0.05, 0.5, False), "Globe": ((2, 3), 0.15, 0.6, False),
}
for i, c in enumerate(LIVRES): STYLE["Livres_%d" % i] = (c, 0.35, 0.75, False)


def U(x, z, h=0.0):
    """Coordonnées Unity locales -> Blender (avant la rotation de l'exporteur)."""
    return Vector((-x, -z, h))


class Pieces(dict):
    def __missing__(self, k):
        self[k] = []
        return self[k]

    def ajouter(self, nom, bm):
        self[nom].append(bm)
        return bm

    def deplacer(self, pos, rot=(0, 0, 0)):
        """Tourne puis déplace toutes les pièces (pos en coordonnées Unity, rot en degrés Blender)."""
        for l in self.values():
            for bm in l: T(bm, (0, 0, 0), rot); T(bm, pos)
        return self

    def verser(self, autre):
        for k, l in autre.items(): self[k].extend(l)


def finir(p, parent, nom_parent=""):
    """Un objet par groupe de matériau."""
    obs = []
    for nom, bms in p.items():
        if not bms: continue
        case, clair, sombre, degrade = STYLE[nom]
        o = L.objet(nom, L.fusionner(*bms), parent)
        L.plat(o)
        zs = [(o.matrix_world @ v.co).z for v in o.data.vertices]
        if degrade: L.peindre(o, case, min(zs), max(zs), clair=clair, sombre=sombre)
        else: L.peindre(o, case, clair=(clair + sombre) / 2, sombre=(clair + sombre) / 2 + 0.001)
        obs.append(o)
    return obs


def boite_u(sx, sz, sy, x, z, h, rot=(0, 0, 0), chanfrein=0.0):
    """Boîte sx (le long de x) * sz (le long de z) * sy (hauteur), posée sur h, centrée en (x, z) Unity."""
    return T(B(sx, sz, sy, chanfrein, centre_bas=True), U(x, z, h), rot)


def rivet(x, z, h, r=0.022):
    return T(L.sphere(r, 6, 4), U(x, z, h))


def engrenage(r, dents=10, ep=0.04, creux=0.78, trou=0.3):
    """Roue dentée à plat dans le plan xz Unity (axe le long de z), centrée sur l'origine."""
    bm = L.bmesh.new()
    n = dents * 4
    ext, inte = [], []
    for k in range(n):
        a = 2 * math.pi * k / n
        rr = r if (k % 4) in (1, 2) else r * creux
        ext.append((math.cos(a) * rr, math.sin(a) * rr))
        inte.append((math.cos(a) * r * trou, math.sin(a) * r * trou))
    av = [bm.verts.new((x, -ep / 2, y)) for x, y in ext]
    ar = [bm.verts.new((x, ep / 2, y)) for x, y in ext]
    iv = [bm.verts.new((x, -ep / 2, y)) for x, y in inte]
    ir = [bm.verts.new((x, ep / 2, y)) for x, y in inte]
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new((av[k], av[j], ar[j], ar[k]))
        bm.faces.new((iv[j], iv[k], ir[k], ir[j]))
        bm.faces.new((av[j], av[k], iv[k], iv[j]))
        bm.faces.new((ar[k], ar[j], ir[j], ir[k]))
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


# ---------------------------------------------------------------- livres

def livre(p, rnd, x, z, h, w, hh, d, lacet=0.0, roulis=0.0, couleur=None, suie=False, pages=True):
    """Un livre debout : épaisseur w (le long de x), hauteur hh, profondeur d (le long de z), dos tourné vers -z.
    Couverture colorée + tranche de papier (bloc crème un peu en retrait, côté opposé au dos)."""
    c = couleur if couleur is not None else rnd.randrange(len(LIVRES))
    nom = "Suie" if suie else "Livres_%d" % c
    rot = (0, roulis, lacet)
    def placer(bm):
        T(bm, (0, 0, 0), rot)
        return T(bm, U(x, z, h))
    p.ajouter(nom, placer(T(B(w, d, hh, centre_bas=True), (0, 0, 0))))
    # bloc de pages : dépasse un peu à l'arrière (on le voit quand le livre est couché ou tombé)
    if pages: p.ajouter("Papier", placer(T(B(w * 0.8, d * 0.9, hh * 0.92, centre_bas=True), (0, -d * 0.06, hh * 0.04))))
    if hh > 0.26 and rnd.random() < 0.25 and not suie:        # nervures dorées sur le dos
        for k in (0.25, 0.72):
            p.ajouter("Laiton", placer(T(B(w * 1.04, 0.012, 0.014, centre_bas=True), (0, d / 2 + 0.002, hh * k))))


def rangee(p, rnd, xa, xb, z_front, h, hmax, prof=0.26, trous=0.12, couches=0.08, penches=0.1):
    """Rangée de livres sur une planche (de xa à xb, dessus de la planche à h, hauteur libre hmax)."""
    x = xa + 0.01
    while x < xb - 0.06:
        r = rnd.random()
        if r < trous:                                            # trou (livres volés / brûlés)
            vide = rnd.uniform(0.12, 0.45)
            if rnd.random() < penches and x + vide < xb - 0.1:      # livre penché dans le trou
                w, hh = rnd.uniform(0.04, 0.08), min(hmax - 0.02, rnd.uniform(0.24, 0.36))
                ang = rnd.uniform(14, 28)
                livre(p, rnd, x + math.sin(math.radians(ang)) * hh * 0.5 + w / 2, z_front + prof / 2, h,
                      w, hh, prof * rnd.uniform(0.75, 0.95), roulis=-ang)
            x += vide
            continue
        if r < trous + couches and x < xb - 0.4:                 # pile couchée
            n = rnd.randint(2, 5)
            larg = rnd.uniform(0.24, 0.34)
            hc = h
            for k in range(n):
                ep = rnd.uniform(0.04, 0.07)
                if hc + ep > h + hmax - 0.02: break
                livre(p, rnd, x + larg / 2 + rnd.uniform(-0.02, 0.02), z_front + prof / 2, hc, larg, ep,
                      prof * rnd.uniform(0.8, 1.0))
                hc += ep
            x += larg + 0.02
            continue
        w = rnd.uniform(0.035, 0.09)
        hh = min(hmax - 0.02, rnd.uniform(0.22, 0.42) if rnd.random() < 0.8 else rnd.uniform(0.38, 0.5))
        if hh < 0.12: break
        livre(p, rnd, x + w / 2, z_front + prof / 2 + rnd.uniform(-0.03, 0.01), h, w, hh, prof * rnd.uniform(0.8, 1.0),
              pages=False)
        x += w + rnd.uniform(0.0, 0.008)


# ---------------------------------------------------------------- rayonnages des gnomes

def rayonnage(p, rnd, xa, xb, z_dos, prof, h0, h1, planches, trous=0.12, fond=True):
    """Rayonnage gnome : montants, planches, fond, corniche à moulure de laiton, rivets. Face vers -z."""
    zf = z_dos - prof
    if fond: p.ajouter("Bois", boite_u(xb - xa, 0.05, h1 - h0, (xa + xb) / 2, z_dos - 0.025, h0))
    for x in (xa + 0.05, xb - 0.05):
        p.ajouter("Bois", boite_u(0.1, prof + 0.04, h1 - h0, x, z_dos - prof / 2, h0, chanfrein=0.012))
        p.ajouter("Laiton", boite_u(0.12, 0.03, 0.06, x, zf - 0.005, h0 + 0.12))           # sabots de laiton
        p.ajouter("Laiton", boite_u(0.12, 0.03, 0.06, x, zf - 0.005, h1 - 0.2))
    for hp in planches:
        p.ajouter("Bois", boite_u(xb - xa - 0.1, prof, 0.05, (xa + xb) / 2, z_dos - prof / 2, hp - 0.05))
    # corniche et socle
    p.ajouter("Bois", boite_u(xb - xa + 0.06, prof + 0.1, 0.12, (xa + xb) / 2, z_dos - prof / 2 - 0.03, h1 - 0.06, chanfrein=0.015))
    p.ajouter("Laiton", boite_u(xb - xa + 0.02, 0.025, 0.035, (xa + xb) / 2, zf - 0.08, h1 - 0.03))
    p.ajouter("Bois", boite_u(xb - xa, prof + 0.04, 0.1, (xa + xb) / 2, z_dos - prof / 2 - 0.01, h0))
    # rivets sur la corniche
    x = xa + 0.25
    while x < xb - 0.2:
        p.ajouter("Laiton", rivet(x, zf - 0.095, h1 + 0.0, 0.016))
        x += 0.5
    # livres
    for i, hp in enumerate(planches):
        haut = planches[i + 1] - 0.05 if i + 1 < len(planches) else h1 - 0.06
        if haut - hp < 0.2: continue
        rangee(p, rnd, xa + 0.1, xb - 0.1, zf + 0.02, hp, haut - hp, prof=prof * 0.85, trous=trous)


def mezzanine(rnd, larg, porte=False):
    """Module rayonnage + mezzanine, de x = -larg/2 à larg/2, dos contre le mur à z = 0."""
    p = Pieces()
    xa, xb = -larg / 2, larg / 2
    HM = 2.7            # dessus du plancher de la mezzanine
    PROF_M = 1.85       # profondeur de la mezzanine (depuis le mur)
    if porte:
        # bas : cadre de pierre autour du passage (2,4 m de large, 2,4 m de haut), deux colonnes de rayonnage étroites
        for s in (-1, 1):
            rayonnage(p, rnd, s * 1.3 if s < 0 else 1.3, s * 2.0 if s < 0 else 2.0, 0.0, 0.6, 0.0, HM - 0.15,
                      [0.1, 0.72, 1.34, 1.96], 0.08)
        for s in (-1, 1):                                     # piédroits de pierre
            p.ajouter("Pierre", boite_u(0.2, 0.7, 2.55, s * 1.3, -0.3, 0.0, chanfrein=0.02))
        p.ajouter("Pierre", boite_u(2.8, 0.7, 0.3, 0.0, -0.3, 2.4, chanfrein=0.02))       # linteau
        p.ajouter("Pierre", boite_u(0.5, 0.74, 0.36, 0.0, -0.32, 2.36, chanfrein=0.03))   # clé
        for x in [xa, xb]:
            pass
    else:
        rayonnage(p, rnd, xa, xb, 0.0, 0.6, 0.0, HM - 0.15, [0.1, 0.62, 1.14, 1.66, 2.18], 0.12)
    # plancher de la mezzanine (planches des gnomes, sombres), poutre de rive, poteaux
    p.ajouter("Bois", boite_u(larg, PROF_M, 0.08, 0.0, -PROF_M / 2, HM - 0.08))
    for k in range(int(larg / 0.3)):                          # joints des lames (fines rainures)
        x = xa + 0.3 * (k + 1)
        if x < xb - 0.05: p.ajouter("Suie", boite_u(0.015, PROF_M - 0.02, 0.005, x, -PROF_M / 2, HM - 0.001))
    p.ajouter("Bois", boite_u(larg, 0.18, 0.3, 0.0, -PROF_M + 0.09, HM - 0.38, chanfrein=0.015))     # poutre de rive
    p.ajouter("Laiton", boite_u(larg, 0.02, 0.04, 0.0, -PROF_M - 0.005, HM - 0.25))
    for x in ([0.0] if larg > 3 else [0.0]):
        p.ajouter("Bois", boite_u(0.2, 0.2, HM - 0.38, x, -PROF_M + 0.12, 0.0, chanfrein=0.02))   # poteau
        p.ajouter("Laiton", boite_u(0.24, 0.24, 0.12, x, -PROF_M + 0.12, 0.0))
        p.ajouter("Laiton", boite_u(0.24, 0.24, 0.08, x, -PROF_M + 0.12, HM - 0.46))
        for s in (-1, 1):                                     # jambes de force
            p.ajouter("Bois", T(B(0.1, 0.1, 0.8, centre_bas=True), U(x + s * 0.28, -PROF_M + 0.12, HM - 0.95), (0, s * 40, 0)))
    # engrenage décoratif sur la poutre de rive (blason des gnomes)
    for x in ([-1.0, 1.0] if larg > 3 else [0.0]):
        p.ajouter("Laiton", T(engrenage(0.17, 10, 0.03), U(x, -PROF_M - 0.02, HM - 0.23)))
        p.ajouter("Cuivre", T(prisme(8, [0.06, 0.06], [0, 0.04], rot=0.39), U(x, -PROF_M - 0.02, HM - 0.23), (90, 0, 0)))
    # rampe de laiton : main courante, lisse basse, balustres
    hr = HM + 0.85
    p.ajouter("Laiton", T(L.membre(U(xa, -PROF_M + 0.06, hr), U(xb, -PROF_M + 0.06, hr), 0.035, 0.035, 6)))
    p.ajouter("Laiton", T(L.membre(U(xa, -PROF_M + 0.06, HM + 0.12), U(xb, -PROF_M + 0.06, HM + 0.12), 0.022, 0.022, 6)))
    n = max(2, int(larg / 0.4))
    for k in range(n):
        x = xa + (k + 0.5) * larg / n
        p.ajouter("Laiton", L.membre(U(x, -PROF_M + 0.06, HM), U(x, -PROF_M + 0.06, hr), 0.016, 0.016, 5))
    for x in (xa + 0.03, xb - 0.03) if larg < 3 else (xa + 0.03, 0.0, xb - 0.03):
        p.ajouter("Laiton", L.membre(U(x, -PROF_M + 0.06, HM), U(x, -PROF_M + 0.06, hr + 0.05), 0.03, 0.03, 6))
        p.ajouter("Laiton", T(L.sphere(0.05, 8, 6), U(x, -PROF_M + 0.06, hr + 0.08)))
    # second rayonnage sur la mezzanine
    rayonnage(p, rnd, xa, xb, 0.0, 0.5, HM, HM + 2.1, [HM + 0.1, HM + 0.6, HM + 1.1, HM + 1.6], 0.2)
    # quelques livres oubliés sur la mezzanine
    for _ in range(int(larg)):
        x = rnd.uniform(xa + 0.3, xb - 0.3)
        livre(p, rnd, x, rnd.uniform(-1.4, -0.7), HM, rnd.uniform(0.2, 0.3), rnd.uniform(0.04, 0.07), 0.26,
              lacet=rnd.uniform(0, 180))
    return p


def porte_secrete(r, rnd):
    p = mezzanine(rnd, 4.0, porte=True)
    finir(p, r)
    # le battant : rayonnage de 2,4 m sur pivot (charnière côté x = -1.2, face au mur arrière du battant)
    piv = L.vide("Battant", U(-1.2, -0.08, 0), r)
    b = Pieces()
    # construit dans le repère du pivot : de x = 0 (charnière) à 2,4, dos à z = 0
    rayonnage(b, random.Random(77), 0.0, 2.4, 0.0, 0.42, 0.0, 2.38, [0.1, 0.62, 1.14, 1.66], 0.1)
    finir(b, piv)


def escalier_secret(r, rnd):
    """Alcôve de 4 m (x -2..2) sur 8 m (z 0..8 depuis le seuil) : escalier étroit de pierre qui monte de 4,5 m,
    lampes de laiton des gnomes (éteintes), toiles et poussière. Le haut se perd dans le noir."""
    p = Pieces()
    NB, Z0, PROF, LARG, HM = 15, 0.9, 0.42, 2.6, 0.3
    for i in range(NB):
        z = Z0 + i * PROF
        hh = (i + 1) * HM
        p.ajouter("Pierre", boite_u(LARG, PROF + 0.02, hh, 0.0, z + PROF / 2, 0.0, chanfrein=0.02))
        p.ajouter("Laiton", boite_u(LARG - 0.1, 0.04, 0.03, 0.0, z + 0.03, hh - 0.015))       # nez de marche
    p.ajouter("Pierre", boite_u(LARG, 1.4, NB * HM, 0.0, Z0 + NB * PROF + 0.7, 0.0))           # palier
    # murets et rampe de laiton
    for s in (-1, 1):
        for i in range(NB):
            z = Z0 + i * PROF
            p.ajouter("PierreSombre", boite_u(0.3, PROF + 0.02, (i + 1) * HM + 0.15, s * (LARG / 2 + 0.15), z + PROF / 2, 0.0))
        a = U(s * (LARG / 2 + 0.15), Z0, 1.05)
        b = U(s * (LARG / 2 + 0.15), Z0 + NB * PROF, NB * HM + 1.05)
        p.ajouter("Laiton", L.membre(a, b, 0.035, 0.035, 6))
        for i in range(0, NB, 3):
            z = Z0 + i * PROF + PROF / 2
            p.ajouter("Laiton", L.membre(U(s * (LARG / 2 + 0.15), z, (i + 1) * HM + 0.15),
                                         U(s * (LARG / 2 + 0.15), z, (i + 1) * HM + 1.0 + 0.6 * i / NB), 0.016, 0.016, 5))
    # paliers d'entrée (dalles de pierre) et lampes murales des gnomes
    p.ajouter("Pierre", boite_u(LARG + 0.6, Z0, 0.04, 0.0, Z0 / 2, 0.0))
    for s, z in ((-1, 2.4), (1, 4.6)):
        x = s * 1.85
        h = 2.2 + z * 0.55
        p.ajouter("Laiton", boite_u(0.12, 0.18, 0.04, x, z, h - 0.1))
        p.ajouter("Laiton", T(prisme(8, [0.07, 0.11, 0.1, 0.0], [0, 0.04, 0.24, 0.32]), U(x - s * 0.08, z, h)))
        p.ajouter("Papier", T(prisme(8, [0.07, 0.07], [0.04, 0.22]), U(x - s * 0.08, z, h)))
    # poussière et toiles : quelques pages et un livre tombé dans les marches
    for i in (2, 6, 11):
        livre(p, rnd, rnd.uniform(-0.8, 0.8), Z0 + i * PROF + 0.2, (i + 1) * HM, 0.26, 0.05, 0.2, lacet=rnd.uniform(0, 90))
    finir(p, r)


def rayonnage_bas(r, rnd):
    """Meuble bas des gnomes : 2 m x 0,55 m x 1,1 m, plateau à moulure de laiton, deux rayons de livres."""
    p = Pieces()
    rayonnage(p, rnd, -1.0, 1.0, 0.0, 0.55, 0.0, 1.1, [0.1, 0.56], 0.16)
    # objets posés dessus : livres couchés, chandelier éteint, sablier
    for k in range(rnd.randint(1, 3)):
        livre(p, rnd, rnd.uniform(-0.8, 0.8), -0.3, 1.11, rnd.uniform(0.22, 0.3), rnd.uniform(0.04, 0.07), 0.24,
              lacet=rnd.uniform(-20, 20))
    p.ajouter("Laiton", T(L.tour([(0.08, 0), (0.08, 0.02), (0.025, 0.04), (0.02, 0.22), (0.05, 0.24), (0.05, 0.26)], 8), U(0.55, -0.25, 1.11)))
    p.ajouter("Cire", T(prisme(8, [0.025, 0.025], [0, 0.08]), U(0.55, -0.25, 1.37)))
    finir(p, r)


# ---------------------------------------------------------------- étagère renversée

def etagere_renversee(r, rnd):
    """Rayonnage double face de 3 m tombé sur le flanc, appuyé sur une pile de livres ; livres répandus autour."""
    e = Pieces()
    rayonnage(e, rnd, -1.5, 1.5, 0.0, 0.4, 0.0, 2.0, [0.1, 0.6, 1.1, 1.6], 0.45, fond=True)
    rayonnage(e, random.Random(5), -1.5, 1.5, 0.0, -0.4, 0.0, 2.0, [0.1, 0.6, 1.1, 1.6], 0.5, fond=False)
    # tombé à plat sur l'avant (on voit le dos, couvert de pieds) puis basculé : on le couche sur l'arrière en
    # l'inclinant un peu (un bout posé sur des livres)
    e.deplacer(Vector((0, 0, 0)), (-84, 0, 6))
    e.deplacer(U(0, 0.2, 0.45))
    p = Pieces()
    p.verser(e)
    for _ in range(46):                                     # livres répandus
        x, z = rnd.uniform(-2.0, 2.0), rnd.uniform(-1.9, -0.5) if rnd.random() < 0.7 else rnd.uniform(1.0, 1.6)
        livre(p, rnd, x, z, 0.0, rnd.uniform(0.2, 0.32), rnd.uniform(0.04, 0.08), rnd.uniform(0.2, 0.28),
              lacet=rnd.uniform(0, 180))
    for _ in range(8):                                      # quelques livres ouverts, pages en éventail
        x, z = rnd.uniform(-1.8, 1.8), rnd.uniform(-2.0, -0.8)
        livre_ouvert(p, rnd, x, z, 0.0, rnd.uniform(0, 360), 0.8)
    finir(p, r)


def livre_ouvert(p, rnd, x, z, h, lacet, s=1.0, couleur=None):
    c = couleur if couleur is not None else rnd.randrange(len(LIVRES))
    bms = []
    for sg in (-1, 1):
        cov = T(B(0.2 * s, 0.28 * s, 0.012, centre_bas=True), (sg * 0.1 * s, 0, 0), (0, sg * 8, 0))
        pag = T(B(0.18 * s, 0.26 * s, 0.025 * s, centre_bas=True), (sg * 0.095 * s, 0, 0.01), (0, sg * 10, 0))
        p.ajouter("Livres_%d" % c, T(T(cov, (0, 0, 0), (0, 0, lacet)), U(x, z, h)))
        p.ajouter("Papier", T(T(pag, (0, 0, 0), (0, 0, lacet)), U(x, z, h)))


# ---------------------------------------------------------------- piles de livres (cassables)

def pile(p, rnd, x, z, h, n, desordre=1.0, suie=False):
    for k in range(n):
        w, d = rnd.uniform(0.24, 0.36), rnd.uniform(0.18, 0.26)
        ep = rnd.uniform(0.045, 0.085)
        livre(p, rnd, x + rnd.uniform(-0.03, 0.03) * desordre, z + rnd.uniform(-0.03, 0.03) * desordre, h, w, ep, d,
              lacet=rnd.uniform(-25, 25) * desordre, suie=suie and rnd.random() < 0.5)
        h += ep
    return h


def pile_livres(r, rnd, variante):
    p = Pieces()
    if variante == "A":
        pile(p, rnd, 0, 0, 0, 11, 0.8)
    elif variante == "B":
        h = pile(p, rnd, -0.2, 0, 0, 8, 0.7)
        pile(p, rnd, 0.22, 0.05, 0, 5, 1.0)
        livre(p, rnd, 0.12, -0.02, h - 0.02, 0.06, 0.3, 0.22, roulis=-55)
    else:                                                   # tas en désordre, livres ouverts
        for k in range(14):
            a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0, 0.45)
            livre(p, rnd, math.cos(a) * d, math.sin(a) * d, rnd.uniform(0, 0.12) if d < 0.25 else 0.0,
                  rnd.uniform(0.22, 0.34), rnd.uniform(0.04, 0.08), rnd.uniform(0.18, 0.26), lacet=rnd.uniform(0, 180),
                  roulis=rnd.uniform(-12, 12))
        pile(p, rnd, 0.05, 0.05, 0.1, 4, 1.2)
        livre_ouvert(p, rnd, 0.3, -0.35, 0.0, 30, 0.9)
    finir(p, r)


# ---------------------------------------------------------------- feu de livres éteint

def feu_eteint(r, rnd):
    """Feu consumé (Roman, 16/12 : plus de flammes, les livres ont brûlé, de la fumée s'en échappe).
    Cercle de pierres gobelin, tas de cendres, livres calcinés en étoile, quelques braises (objet « Braises »)."""
    p = Pieces()
    # tas de cendres : dôme bosselé
    bm = L.bmesh.new()
    n, m = 18, 6
    R = 0.95
    anneaux = []
    for j in range(m + 1):
        t = j / m
        rr = R * (1 - t) ** 0.8 + 0.001
        a = []
        for k in range(n):
            ang = 2 * math.pi * k / n
            bos = 1 + 0.18 * noise.noise(Vector((math.cos(ang) * 2, math.sin(ang) * 2, t * 3)))
            a.append(bm.verts.new(U(math.cos(ang) * rr * bos, math.sin(ang) * rr * bos, 0.15 * (1 - (1 - t) ** 2) + 0.01)))
        anneaux.append(a)
    for u, w in zip(anneaux, anneaux[1:]):
        for k in range(n): bm.faces.new((u[k], u[(k + 1) % n], w[(k + 1) % n], w[k]))
    bm.faces.new(anneaux[-1])
    L.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    p.ajouter("Cendre", bm)
    # livres calcinés en étoile (comme des bûches), certains encore colorés au bout
    for k in range(9):
        a = 2 * math.pi * k / 9 + rnd.uniform(-0.2, 0.2)
        d = rnd.uniform(0.35, 0.7)
        x, z = math.cos(a) * d, math.sin(a) * d
        lac = -math.degrees(a) + 90
        livre(p, rnd, x, z, 0.15 * (1 - (d / 0.95) ** 2) - 0.01, rnd.uniform(0.1, 0.16), rnd.uniform(0.05, 0.08), rnd.uniform(0.32, 0.48),
              lacet=lac, roulis=rnd.uniform(-20, 20), suie=True)
    for k in range(6):
        a = 2 * math.pi * (k + 0.5) / 6 + rnd.uniform(-0.3, 0.3)
        d = rnd.uniform(0.9, 1.25)
        livre(p, rnd, math.cos(a) * d, math.sin(a) * d, 0.0, rnd.uniform(0.2, 0.3), rnd.uniform(0.04, 0.06), 0.24,
              lacet=rnd.uniform(0, 180), suie=rnd.random() < 0.5)
    # cercle de pierres
    for k in range(13):
        a = 2 * math.pi * k / 13
        x, z = math.cos(a) * 1.4, math.sin(a) * 1.4
        s = rnd.uniform(0.85, 1.2)
        p.ajouter("Pierre", T(L.sphere(0.17 * s, 6, 4, 1.2, 1.0, 0.7), U(x, z, 0.07 * s), (0, 0, rnd.uniform(0, 90))))
    # pages brûlées au bord et braises au cœur
    for k in range(14):
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(1.0, 1.8)
        p.ajouter("Suie" if k % 3 else "Papier", T(B(0.16, 0.22, 0.006, centre_bas=True), U(math.cos(a) * d, math.sin(a) * d, 0.0),
                                                     (rnd.uniform(-8, 8), rnd.uniform(-8, 8), rnd.uniform(0, 180))))
    for k in range(16):
        a = rnd.uniform(0, 2 * math.pi); d = rnd.uniform(0.0, 0.55)
        h = 0.15 * (1 - (d / 0.95) ** 2) - 0.015
        p.ajouter("Braises", T(L.sphere(rnd.uniform(0.03, 0.06), 5, 3, 1.3, 1.0, 0.6), U(math.cos(a) * d, math.sin(a) * d, h),
                               (0, 0, rnd.uniform(0, 90))))
    finir(p, r)


# ---------------------------------------------------------------- trône de livres

def trone_livres(r, rnd):
    """Trône des chefs : estrade, assise, dossier et accoudoirs en livres empilés ; coussin rouge volé, crâne de rat
    et peinture de guerre sur le dossier. Assise à 0,8 m, face vers -z."""
    p = Pieces()
    # estrade : une couche de gros livres sur 2,2 x 1,8 m
    x = -1.1
    while x < 1.1:
        z = -0.9
        while z < 0.9:
            w, d = rnd.uniform(0.3, 0.4), rnd.uniform(0.24, 0.32)
            livre(p, rnd, x + w / 2, z + d / 2, 0.0, w, rnd.uniform(0.1, 0.14), d, lacet=rnd.choice((0, 90)) + rnd.uniform(-6, 6))
            z += d
        x += 0.38
    h0 = 0.12
    # assise : bloc de piles serrées
    for x in (-0.36, 0.0, 0.36):
        for z in (-0.2, 0.15):
            pile(p, rnd, x, z, h0, 7, 0.3)
    p.ajouter("Tissu", T(L.sphere(0.5, 10, 6, 1.0, 0.85, 0.22), U(0, -0.02, 0.76)))             # coussin
    # accoudoirs
    for s in (-1, 1):
        for z in (-0.25, 0.15):
            pile(p, rnd, s * 0.78, z, h0, 12, 0.35)
        p.ajouter("Livres_%d" % rnd.randrange(len(LIVRES)), boite_u(0.36, 0.78, 0.08, s * 0.78, -0.05, h0 + 0.82))
    # dossier : colonnes de livres, de plus en plus hautes vers le centre, puis un fronton de livres en éventail
    for i, x in enumerate((-0.56, -0.28, 0.0, 0.28, 0.56)):
        n = 22 + (2 - abs(i - 2)) * 6
        pile(p, rnd, x, 0.48, h0, n, 0.35)
    for k in range(7):
        a = math.radians(-60 + k * 20)
        livre(p, rnd, math.sin(a) * 0.55, 0.5, h0 + 2.55 + math.cos(a) * 0.25, 0.08, 0.42, 0.28, roulis=math.degrees(a) * 0.9)
    # crâne de rat planté au sommet et bannière de guerre (planche peinte)
    p.ajouter("Os", T(L.sphere(0.12, 8, 6, 0.9, 1.5, 0.8), U(0, 0.45, h0 + 3.05)))
    p.ajouter("Suie", T(L.sphere(0.03, 5, 3), U(-0.05, 0.3, h0 + 3.08)))
    p.ajouter("Suie", T(L.sphere(0.03, 5, 3), U(0.05, 0.3, h0 + 3.08)))
    p.ajouter("Planches", boite_u(0.9, 0.06, 0.28, 0.0, 0.2, h0 + 1.6, (0, 0, 0), 0.01))
    for k, x in enumerate((-0.28, 0.0, 0.28)):
        p.ajouter("Tissu", boite_u(0.12, 0.01, 0.06, x, 0.165, h0 + 1.7 + 0.04 * (k % 2)))
    # livres jetés devant
    for _ in range(6):
        livre(p, rnd, rnd.uniform(-1.4, 1.4), rnd.uniform(-1.4, -1.0), 0.0, rnd.uniform(0.2, 0.3), rnd.uniform(0.04, 0.07),
              0.24, lacet=rnd.uniform(0, 180))
    finir(p, r)


# ---------------------------------------------------------------- pupitre au grimoire

def pupitre(r, rnd):
    """Lutrin des gnomes en laiton (pied à engrenages), grimoire ouvert aux runes violettes ; à côté, le râtelier
    vide d'où le chef de la phase 4 a pris son bâton (deux crochets, marque plus claire)."""
    p = Pieces()
    p.ajouter("Laiton", T(L.tour([(0.32, 0), (0.32, 0.06), (0.22, 0.1), (0.08, 0.16), (0.06, 0.95), (0.1, 1.0), (0.1, 1.04)], 12), U(0, 0, 0)))
    p.ajouter("Cuivre", T(engrenage(0.2, 12, 0.04), U(0, 0, 0.45), (90, 0, 0)))
    p.ajouter("Cuivre", T(engrenage(0.13, 9, 0.04), U(0.12, 0.05, 0.7), (90, 0, 25)))
    # plateau incliné vers la salle (-z)
    pl = Pieces()
    pl.ajouter("Bois", boite_u(0.7, 0.5, 0.04, 0, 0, 0))
    pl.ajouter("Laiton", boite_u(0.72, 0.03, 0.06, 0, -0.25, 0.0))
    livre_ouvert(pl, rnd, 0, 0, 0.04, 0, 1.55, couleur=3)
    # runes : petits traits sur les deux pages
    for sg in (-1, 1):
        for k in range(6):
            for j in range(3):
                if rnd.random() < 0.25: continue
                pl.ajouter("Runes", boite_u(rnd.uniform(0.04, 0.1), 0.016, 0.006, sg * (0.08 + j * 0.07), -0.14 + k * 0.055, 0.085 + 0.012 * j))
        pl.ajouter("Runes", T(L.etoile(0.05, 0.022, 0.006), U(sg * 0.15, 0.14, 0.1), (90, 0, 0)))
    pl.deplacer(Vector((0, 0, 0)), (-28, 0, 0))
    pl.deplacer(U(0, 0, 1.06))
    p.verser(pl)
    # râtelier vide à côté (mural) : planche, deux crochets, chaîne cassée
    p.ajouter("Bois", boite_u(0.18, 0.1, 2.0, 0.9, 0.3, 0.0, chanfrein=0.015))
    for h in (0.9, 1.6):
        p.ajouter("Laiton", T(L.tube(U(0.9, 0.24, h), U(0.9, 0.08, h + 0.02), U(0.9, 0.06, h + 0.1), 0.02, 0.02, 6, 4)))
    p.ajouter("Fer", T(L.tore(0.05, 0.012, 8, 4), U(0.9, 0.2, 1.3), (0, 90, 0)))
    p.ajouter("Fer", T(L.tore(0.05, 0.012, 8, 4), U(0.9, 0.16, 1.22), (90, 0, 0)))
    # bougies fondues sur le socle
    for x, z, hh in ((-0.24, -0.18, 0.12), (0.22, -0.2, 0.08), (0.26, 0.15, 0.15)):
        p.ajouter("Cire", T(prisme(8, [0.035, 0.03], [0, hh]), U(x, z, 0.06)))
        p.ajouter("Cire", T(L.sphere(0.06, 8, 3, 1.0, 1.0, 0.3, moitie=True), U(x, z, 0.06)))
    finir(p, r)


# ---------------------------------------------------------------- table des gobelins

def table_gobelins(r, rnd):
    """Plateau de planches posé sur trois piles de livres ; chopes, os rongés, chandelle, un livre servant d'assiette."""
    p = Pieces()
    for x, z in ((-0.8, 0.0), (0.8, -0.2), (0.7, 0.3)):
        pile(p, rnd, x, z, 0.0, 11, 0.5)
    hp = 0.72
    for k, z in enumerate((-0.33, -0.11, 0.11, 0.33)):
        p.ajouter("Planches", boite_u(2.3 + rnd.uniform(-0.1, 0.1), 0.21, 0.06, rnd.uniform(-0.05, 0.05), z, hp,
                                      (0, 0, rnd.uniform(-2, 2)), 0.008))
    p.ajouter("Planches", boite_u(0.1, 0.8, 0.04, -0.6, 0.0, hp - 0.04))
    p.ajouter("Planches", boite_u(0.1, 0.8, 0.04, 0.6, 0.0, hp - 0.04))
    h = hp + 0.06
    for x, z in ((-0.6, -0.15), (0.35, 0.2), (0.75, -0.25)):                # chopes
        p.ajouter("Planches", T(prisme(8, [0.07, 0.065], [0, 0.15]), U(x, z, h)))
        p.ajouter("Fer", T(prisme(8, [0.072, 0.072], [0.02, 0.04]), U(x, z, h)))
        p.ajouter("Fer", T(prisme(8, [0.072, 0.072], [0.11, 0.13]), U(x, z, h)))
    p.ajouter("Planches", T(prisme(8, [0.07, 0.065], [0, 0.15]), U(-0.2, -0.45, 0.0), (80, 0, 30)))   # chope tombée
    livre_ouvert(p, rnd, -0.1, 0.05, h, 15, 1.1)
    p.ajouter("Os", T(L.membre((0, 0, 0), (0.28, 0, 0), 0.025, 0.02, 6), U(-0.05, 0.05, h + 0.04), (0, 0, 30)))
    p.ajouter("Os", T(L.sphere(0.04, 6, 4), U(0.08, 0.13, h + 0.04)))
    p.ajouter("Os", T(L.membre((0, 0, 0), (0.22, 0, 0), 0.022, 0.018, 6), U(0.45, -0.1, h + 0.02), (0, 0, -60)))
    p.ajouter("Cire", T(prisme(8, [0.04, 0.035], [0, 0.18]), U(-0.85, 0.2, h)))
    p.ajouter("Cire", T(L.sphere(0.08, 8, 3, 1.0, 1.0, 0.25, moitie=True), U(-0.85, 0.2, h)))
    # tabourets : petites piles de livres
    for x, z in ((-0.4, -0.75), (0.5, -0.8), (-0.9, 0.75)):
        pile(p, rnd, x, z, 0.0, 6, 0.6)
    finir(p, r)


# ---------------------------------------------------------------- planétaire des gnomes

def globe(r, rnd):
    p = Pieces()
    # trépied et socle
    p.ajouter("Laiton", T(prisme(10, [0.34, 0.34, 0.26], [0, 0.06, 0.1]), U(0, 0, 0)))
    for k in range(3):
        a = 2 * math.pi * k / 3
        p.ajouter("Laiton", L.membre(U(math.cos(a) * 0.28, math.sin(a) * 0.28, 0.06), U(0, 0, 0.75), 0.03, 0.025, 6))
    p.ajouter("Cuivre", T(engrenage(0.18, 10, 0.04), U(0, 0, 0.55), (90, 0, 40)))
    # sphère (monde des gnomes) penchée, anneaux, petites planètes sur bras
    g = Pieces()
    g.ajouter("Globe", L.sphere(0.42, 12, 8))
    for k in range(5):
        a = 2 * math.pi * k / 5
        g.ajouter("Planches", T(L.sphere(0.12, 6, 4, 1.4, 1.0, 0.3), (math.cos(a) * 0.36, math.sin(a) * 0.36, rnd.uniform(-0.2, 0.2)),
                                (0, 0, math.degrees(a))))
    g.ajouter("Laiton", L.tore(0.55, 0.025, 24, 5))
    g.ajouter("Laiton", T(L.tore(0.6, 0.025, 24, 5), (0, 0, 0), (90, 0, 0)))
    for k in range(4):
        a = 2 * math.pi * k / 4 + 0.5
        g.ajouter("Laiton", L.membre((0, 0, 0), (math.cos(a) * 0.95, math.sin(a) * 0.95, 0.15), 0.015, 0.015, 5))
        g.ajouter("Cuivre" if k % 2 else "Laiton", T(L.sphere(0.09, 8, 6), (math.cos(a) * 0.95, math.sin(a) * 0.95, 0.15)))
    g.deplacer(Vector((0, 0, 0)), (24, -15, 0))
    g.deplacer(U(0, 0, 1.2))
    p.verser(g)
    # anneau tombé et une planète roulée au sol
    p.ajouter("Laiton", T(L.tore(0.5, 0.025, 24, 5), U(0.7, -0.5, 0.03)))
    p.ajouter("Cuivre", T(L.sphere(0.1, 8, 6), U(-0.6, -0.7, 0.1)))
    finir(p, r)


# ---------------------------------------------------------------- échelle roulante

def echelle(r, rnd):
    """Échelle de bibliothèque des gnomes : montants de bois, barreaux de laiton, roulettes ; appuyée contre la
    mezzanine (pied à z = -1,2, haut contre la rampe à 3,5 m)."""
    p = Pieces()
    a0, a1 = Vector((0, -1.0, 0.0)), Vector((0, 0.0, 3.55))   # (x, z, h) Unity
    def pt(t, x):
        q = a0.lerp(a1, t)
        return U(x, q.y, q.z)
    for x in (-0.25, 0.25):
        p.ajouter("Bois", L.membre(pt(0, x), pt(1, x), 0.04, 0.035, 6))
        p.ajouter("Laiton", T(prisme(10, [0.06, 0.06], [-0.02, 0.02], rot=0), pt(0, x) + Vector((0, 0, 0.06)), (0, 90, 0)))
    for k in range(1, 12):
        t = k / 12
        p.ajouter("Laiton", L.membre(pt(t, -0.25), pt(t, 0.25), 0.018, 0.018, 5))
    for x in (-0.25, 0.25):
        p.ajouter("Laiton", T(L.tube(pt(1, x), pt(1, x) + Vector((0, -0.12, 0.15)), pt(1, x) + Vector((0, -0.2, 0.05)), 0.02, 0.02, 6, 4)))
    finir(p, r)


# ---------------------------------------------------------------- pages

def pages_sol(r, rnd):
    """Pages arrachées éparpillées sur ~4 x 4 m (plus denses au centre), quelques-unes froissées ou gribouillées."""
    p = Pieces()
    for k in range(70):
        d = abs(rnd.gauss(0, 1.0)); a = rnd.uniform(0, 2 * math.pi)
        x, z = math.cos(a) * d, math.sin(a) * d
        if k % 9 == 0:
            p.ajouter("Papier", T(L.sphere(0.06, 5, 4), U(x, z, 0.04), (rnd.uniform(0, 90), 0, rnd.uniform(0, 90))))
            continue
        p.ajouter("Papier", T(B(0.17, 0.23, 0.004, centre_bas=True), U(x, z, 0.004 + 0.002 * (k % 5)),
                              (rnd.uniform(-5, 5), rnd.uniform(-5, 5), rnd.uniform(0, 180))))
        if k % 6 == 0:                                       # gribouillis gobelins à la suie
            p.ajouter("Suie", T(B(0.1, 0.012, 0.002, centre_bas=True), U(x, z, 0.008 + 0.002 * (k % 5) + 0.002),
                                (0, 0, rnd.uniform(0, 180))))
    finir(p, r)


def page(r, rnd):
    """Une page courbée (particules : pages qui volent), 0,2 x 0,26 m, deux faces."""
    p = Pieces()
    bm = L.bmesh.new()
    n = 4
    rangs = []
    for i in range(n + 1):
        x = -0.1 + 0.2 * i / n
        y = 0.03 * math.sin(math.pi * i / n)
        rangs.append([bm.verts.new(U(x, z, y)) for z in (-0.13, 0.13)])
    for u, w in zip(rangs, rangs[1:]):
        bm.faces.new((u[0], w[0], w[1], u[1]))
    dos = L.bmesh.new()
    for u, w in zip(rangs, rangs[1:]):
        dos.faces.new([dos.verts.new(v.co) for v in (u[1], w[1], w[0], u[0])])
    p.ajouter("Papier", bm)
    p.ajouter("Papier", dos)
    finir(p, r)


def livre_lecture(r, rnd):
    """Livre ouvert tenu par le chef du haut (à l'envers : le jeu le retourne), centré sur l'origine."""
    p = Pieces()
    livre_ouvert(p, rnd, 0, 0, 0, 0, 1.3, couleur=0)
    finir(p, r)


# ---------------------------------------------------------------- export

ASSETS = [
    ("Rayonnage_Mezzanine", lambda r, rnd: finir(mezzanine(rnd, 4.0), r)),
    ("Rayonnage_Mezzanine_2", lambda r, rnd: finir(mezzanine(rnd, 2.0), r)),
    ("Porte_Secrete", porte_secrete),
    ("Escalier_Secret", escalier_secret),
    ("Rayonnage_Bas", rayonnage_bas),
    ("Etagere_Renversee", etagere_renversee),
    ("Pile_Livres_A", lambda r, rnd: pile_livres(r, rnd, "A")),
    ("Pile_Livres_B", lambda r, rnd: pile_livres(r, rnd, "B")),
    ("Pile_Livres_C", lambda r, rnd: pile_livres(r, rnd, "C")),
    ("Feu_Eteint", feu_eteint),
    ("Trone_Livres", trone_livres),
    ("Pupitre_Grimoire", pupitre),
    ("Table_Gobelins", table_gobelins),
    ("Globe_Gnome", globe),
    ("Echelle_Gnome", echelle),
    ("Pages_Sol", pages_sol),
    ("Page", page),
    ("Livre_Lecture", livre_lecture),
]

for i, (nom, f) in enumerate(ASSETS):
    if SEUL and SEUL != nom: continue
    L.reset(); L._mat = None
    r = L.vide(nom)
    f(r, random.Random(41 + i))
    L.bpy.context.view_layer.update()
    print("TRIANGLES", nom, L.triangles())
    if APERCU and DOSSIER: L.apercu(os.path.join(DOSSIER, nom + ".png"), taille=420, yaw=225, pitch=40, marge=1.05)  # yaw 225 : vue du jeu (U() inverse x et z)
    elif DOSSIER: L.exporter(os.path.join(DOSSIER, nom + ".fbx"))
