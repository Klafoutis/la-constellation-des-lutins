# Rayonnage de bibliothèque (étage 1), style KayKit : bois massif à facettes, livres en rangs serrés de couleurs
# variées (quelques-uns penchés ou couchés), toiles d'araignée dans les coins. 4 x 0.8 x 2.2 m, face vers -y.
# Usage : blender -b --factory-startup -P bibliotheque.py -- apercu.png [sortie.fbx]
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, membre
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/bibliotheque.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
LX, LY, H = 4.0, 0.8, 2.2
ETAGERES = [0.12, 0.8, 1.48]           # dessus de chaque planche portant des livres

L.reset()
racine = L.vide("Bibliotheque")
bois = [T(B(LX, LY, 0.12, 0.03, (1, 1), True), (0, 0, 0)),                             # socle
        T(B(LX + 0.1, LY + 0.06, 0.14, 0.03, (1, 1), True), (0, 0, H - 0.14)),           # corniche
        T(B(LX - 0.1, 0.08, H - 0.2, 0.0, (1, 1), True), (0, LY / 2 - 0.06, 0.06))]       # fond
for s in (-1, 1):
    bois.append(T(B(0.14, LY, H - 0.1, 0.03, (1, 1), True), (s * (LX / 2 - 0.07), 0, 0)))   # montants
bois.append(T(B(0.12, LY - 0.1, H - 0.2, 0.03, (1, 1), True), (0, 0, 0.06)))            # séparation centrale
for z in ETAGERES[1:]:
    bois.append(T(B(LX - 0.1, LY - 0.06, 0.08, 0.02, (1, 1), True), (0, 0, z - 0.08)))  # planches
ob = L.objet("Bois", L.fusionner(*bois), racine); L.plat(ob)
L.peindre(ob, L.BOIS, 0.0, H, clair=0.25, sombre=0.85)

# livres : rangées serrées, couleurs ternes (poussière), quelques trous, livres penchés et piles couchées
COULEURS = [(3, 2), (2, 3), (4, 3), (3, 1), (1, 3), (0, 2), L.BOIS]
rnd = random.Random(12)
livres = {c: [] for c in COULEURS}
for z in ETAGERES:
    for x0, x1 in ((-LX / 2 + 0.16, -0.08), (0.08, LX / 2 - 0.16)):
        x = x0
        while x < x1 - 0.1:
            r = rnd.random()
            if r < 0.08:                                    # trou
                x += rnd.uniform(0.15, 0.3); continue
            c = rnd.choice(COULEURS)
            if r < 0.16 and x < x1 - 0.4:                   # pile couchée
                for k in range(rnd.randint(2, 4)):
                    livres[rnd.choice(COULEURS)].append(T(B(0.32, 0.4, 0.07, 0.01), (x + 0.17, -0.05, z + k * 0.07), (0, 0, rnd.uniform(-8, 8))))
                x += 0.4; continue
            ep = rnd.uniform(0.07, 0.13); h = rnd.uniform(0.34, 0.5)
            pench = rnd.uniform(12, 25) if r > 0.92 else 0
            livres[c].append(T(B(ep, rnd.uniform(0.38, 0.46), h, 0.012, (1, 1), True), (x + ep / 2, -0.05, z), (0, pench, 0)))
            x += ep + 0.005 + (h * math.sin(math.radians(pench)) if pench else 0)
for c, l in livres.items():
    if not l: continue
    o = L.objet("Livres", L.fusionner(*l), racine); L.plat(o)
    L.peindre(o, c, 0.0, H, clair=0.4, sombre=0.75)

# toiles d'araignée : rayons et fils tendus dans les coins du haut, en fils blancs épais (lisibles de loin)
toiles = []
def toile(coin, dx, dz, taille):
    c = Vector(coin)
    rayons = [Vector((dx * math.cos(a), 0, dz * math.sin(a))) for a in [math.radians(t) for t in (0, 22, 45, 68, 90)]]
    for rv in rayons: toiles.append(membre(tuple(c), tuple(c + rv * taille), 0.01, 0.008, 4))
    for f in (0.35, 0.65, 0.95):
        pts = [c + rv * taille * f for rv in rayons]
        for a, b in zip(pts, pts[1:]): toiles.append(membre(tuple(a + Vector((0, 0, -0.02 * f))), tuple(b), 0.007, 0.007, 4))
toile((-LX / 2 + 0.14, -LY / 2 + 0.05, H - 0.14), 1, -1, 0.45)
toile((LX / 2 - 0.14, -LY / 2 + 0.05, H - 0.14), -1, -1, 0.38)
toile((0.06, -LY / 2 + 0.05, ETAGERES[1] - 0.08), 1, -1, 0.3)
ob_t = L.objet("Toiles", L.fusionner(*toiles), racine); L.plat(ob_t)
L.peindre(ob_t, L.BLANC, clair=0.1, sombre=0.3)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=380, vues=2, yaw=25, pitch=20, marge=0.75)
if FBX: L.exporter(FBX)
