# Étage 2 : finitions demandées par Roman le 10/12/2026.
# Bar de fortune (comptoir sur tonneaux, étagère de caisses), 3 tapisseries gobelines (histoire des gobelins, scènes
# naïves), tapis rouge taché (chapelle, conseil), tas d'ordures (dépotoir), étal de nourriture (garde-manger),
# 3 étals de marché à auvent de toile (marché aux puces), pont suspendu et son gouffre (pont de planches).
# Repère : caméra du jeu en -x -y ; les pièces adossées ont le mur en +y et regardent vers -y.
# Usage : blender -b --factory-startup -P etage2_finitions.py -- <nom|tout> [apercu.png] [sortie.fbx]
#         blender -b --factory-startup -P etage2_finitions.py -- exporter <dossier>   (tous les FBX)
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B, prisme
from mathutils import Vector
import etage2_reparations as R

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
NOM = args[0] if args else "tout"
SORTIE = next((a for a in args if a.endswith(".png")), None)
FBX = next((a for a in args if a.endswith(".fbx")), None)

ROUGE = (3, 2)
CREME = (0, 3)
PAILLE = (1, 3)
BLEU_GRIS = (2, 1)
TERRE_CUITE = (6, 0)
BRUN = (4, 0)
VERRE = (6, 2)
VERT = (1, 2)
ROUILLE = (2, 0)
TERRE = (7, 3)
OLIVE = (5, 3)   # vert passé des vieilles tapisseries


def mat(nom, bms, parent, case, h0=None, h1=None, clair=0.15, sombre=0.85):
    bms = [b for b in bms if b is not None]
    if not bms: return None
    o = L.objet(nom, L.fusionner(*bms), parent); L.plat(o)
    L.peindre(o, case, h0, h1, clair=clair, sombre=sombre)
    return o


def boule(r, sub=1):
    b = L.bmesh.new(); L.bmesh.ops.create_icosphere(b, subdivisions=sub, radius=r)
    return b


def bosseler(bm, rnd, amp):
    for v in bm.verts:
        if v.co.length > 1e-4: v.co += v.co.normalized() * rnd.uniform(-amp, amp)
    return bm


def tissu(w, h, rnd, onde=0.04, dechire=0.0, nx=6, nz=6, ep=0.012):
    """Pan de tissu qui pend (x de -w/2 à w/2, z de 0 à -h), ondulé en y ; dechire : bas en dents irrégulières."""
    bm = L.bmesh.new()
    vs = []
    for j in range(nz + 1):
        ligne = []
        for i in range(nx + 1):
            x = -w / 2 + w * i / nx
            z = -h * j / nz
            if j == nz and dechire: z += rnd.uniform(0, dechire)
            y = onde * math.sin(i * 1.7 + j * 0.4) * (0.3 + j / nz) + rnd.uniform(-0.004, 0.004)
            ligne.append(bm.verts.new((x, y, z)))
        vs.append(ligne)
    for j in range(nz):
        for i in range(nx):
            bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=ep)
    return bm


def bouteille(rnd, h):
    p = [(0.75, 0), (1, 0.08), (1, 0.55), (0.45, 0.7), (0.4, 0.92), (0.5, 0.95), (0.5, 1.0), (0, 1.0)]
    rr = rnd.uniform(0.3, 0.45) * h
    return L.tour([(a * rr, z * h) for a, z in p], 8)


def tonneau(h, r, rnd):
    """Tonneau debout (pied en z = 0) et ses cerclages de fer."""
    corps = L.tour([(r * 0.84, 0), (r * 0.97, h * 0.25), (r, h * 0.5), (r * 0.97, h * 0.75), (r * 0.84, h), (0, h)], 12)
    cercles = [L.tour([(r * k * 1.02, z - 0.03), (r * k * 1.02, z + 0.03)], 12) for z, k in ((h * 0.12, 0.88), (h * 0.88, 0.88), (h * 0.36, 0.99), (h * 0.64, 0.99))]
    return corps, cercles


def plat_xz(bm):
    """Pièce dessinée à plat dans le plan xy (épaisseur en z) tournée face à -y (dans le plan xz)."""
    return T(bm, (0, 0, 0), (90, 0, 0))


def disque(r, n=10, ep=0.01):
    return prisme(n, [r, r], [0, ep])


# ---------- bar de fortune (taverne) ----------

def bar_comptoir(r, rnd):
    """Comptoir de fortune : trois tonneaux debout, un plateau de planches mal jointes cloué dessus, deux planches
    clouées devant entre les tonneaux. Long selon x (3,8 m), clients côté -y."""
    bois, fers, clous = [], [], []
    for x in (-1.4, 0.0, 1.4):
        c, cer = tonneau(0.95, 0.36, rnd)
        bois.append(T(c, (x + rnd.uniform(-0.05, 0.05), rnd.uniform(-0.04, 0.04), 0)))
        fers += [T(b, (x, 0, 0)) for b in cer]
    y = -0.27
    for k in range(3):
        lg = 3.8 + rnd.uniform(-0.12, 0.12)
        bois.append(T(B(lg, 0.24, 0.06, 0.01), (rnd.uniform(-0.06, 0.06), y + k * 0.26, 0.985), (0, rnd.uniform(-1.2, 1.2), rnd.uniform(-0.6, 0.6))))
        for x in (-1.4, 0.0, 1.4): clous.append(R.clou((x, y + k * 0.26, 1.02)))
    for x0 in (-0.7, 0.7):
        bois.append(T(R.planche(1.0, 0.8, 0.04, rnd, 0.06, 0.05), (x0, -0.33, 0.1), (rnd.uniform(-3, 3), 0, rnd.uniform(-4, 4))))
    bois.append(T(B(3.4, 0.06, 0.1, 0.01), (0, -0.35, 0.82)))      # traverse qui tient les planches de devant
    R.bois("Bois", bois, r, "recent", 0, 1.05)
    R.fer(fers, r)
    R.clous_noirs(clous, r)


def bar_etagere(r, rnd):
    """Étagère du bar contre le mur : deux piles de caisses, deux planches posées dessus, bouteilles et un petit tonneau."""
    bois, fers, b_brun, b_vert = [], [], [], []
    for x in (-1.05, 1.05):
        for k in range(3):
            bois.append(T(B(0.55, 0.5, 0.52, 0.015), (x + rnd.uniform(-0.03, 0.03), 0.02, 0.26 + k * 0.53), (0, 0, rnd.uniform(-3, 3))))
            for s in (-1, 1): bois.append(T(B(0.04, 0.51, 0.06, 0.005), (x + s * 0.24, 0.02, 0.26 + k * 0.53 + 0.17)))
    for z in (0.545, 1.075):
        bois.append(T(B(2.9, 0.42, 0.05, 0.01), (0, 0.02, z), (0, rnd.uniform(-1, 1), rnd.uniform(-0.8, 0.8))))
        x = -1.3
        while x < 1.35:
            if abs(x) > 0.15 or z > 1:
                b = T(bouteille(rnd, rnd.uniform(0.24, 0.33)), (x, rnd.uniform(-0.08, 0.1), z + 0.025))
                (b_vert if rnd.random() < 0.45 else b_brun).append(b)
            x += rnd.uniform(0.17, 0.26)
    c, cer = tonneau(0.42, 0.18, rnd)
    bois.append(T(c, (0.0, 0.0, 0.57))); fers += [T(b, (0.0, 0.0, 0.57)) for b in cer]
    for x in (-1.05, 1.05):                                         # bouteilles sur le haut des piles
        for k in range(2):
            b_brun.append(T(bouteille(rnd, 0.28), (x - 0.12 + k * 0.22, 0.0, 1.59)))
    R.bois("Bois", bois, r, "recent", 0, 1.6)
    R.fer(fers, r)
    mat("Bouteilles", b_brun, r, TERRE_CUITE, clair=0.3, sombre=0.85)
    mat("BouteillesVertes", b_vert, r, VERRE, clair=0.25, sombre=0.8)


# ---------- tapisseries (salle de la fresque, salle du conseil) ----------
# Retour de Roman (10/12) : les motifs doivent faire tissés, pas peints : teintes proches du fond (plus claires ou
# plus sombres, jamais noires), posés à plat sur la toile, et la trame se voit (bandes horizontales serrées).

def brode(bm, x, z, angle=0.0):
    """Pièce dessinée dans le plan xy (épaisseur en z), tournée de angle dans son plan, posée face à -y en (x, z)."""
    return T(plat_xz(T(bm, (0, 0, 0), (0, 0, angle))), (x, 0, z))


EP = 0.004  # épaisseur des motifs tissés


def gobelin(x, z, s, lance=False, bras_leves=False):
    """Silhouette naïve de gobelin tissée : corps, tête ronde, grandes oreilles pointues, jambes, bras."""
    p = [brode(B(0.2 * s, 0.32 * s, EP), x, z + 0.3 * s), brode(disque(0.11 * s, 8, EP), x, z + 0.53 * s)]
    for k in (-1, 1):
        p.append(brode(B(0.2 * s, 0.05 * s, EP), x + k * 0.15 * s, z + 0.58 * s, k * 25))           # oreilles
        p.append(brode(B(0.05 * s, 0.18 * s, EP), x + k * 0.06 * s, z + 0.07 * s))                   # jambes
        a = 140 if bras_leves else 25
        p.append(brode(B(0.05 * s, 0.22 * s, EP), x + k * 0.15 * s, z + (0.46 if bras_leves else 0.3) * s, k * a))
    if lance: p.append(brode(B(0.025 * s, 0.8 * s, EP), x + 0.24 * s, z + 0.45 * s, -8))
    return p


def scene(variante, x0, z0, rnd):
    """Une scène de l'histoire des gobelins, centrée en x0, bas de la toile en z0 (2 m de haut, 2 m de large).
    Renvoie (motifs sombres, motifs dorés, motifs clairs)."""
    sombre, dore, clair = [], [], []
    def g(x, z, s, **k): sombre.extend(gobelin(x0 + x, z0 + z, s, **k))
    if variante == 0:      # l'arrivée : la vieille tour sous le soleil, les gobelins qui grimpent vers elle
        clair.append(brode(B(0.45, 1.0, EP), x0 + 0.55, z0 + 1.0))
        for k in range(3): clair.append(brode(B(0.11, 0.12, EP), x0 + 0.4 + k * 0.15, z0 + 1.55))
        sombre += [brode(B(0.14, 0.24, EP), x0 + 0.55, z0 + 0.62), brode(B(0.1, 0.12, EP), x0 + 0.55, z0 + 1.2)]
        dore.append(brode(disque(0.2, 12, EP), x0 - 0.65, z0 + 1.5))
        for k in range(8): dore.append(brode(B(0.035, 0.12, EP), x0 - 0.65 + 0.3 * math.cos(k * 0.785), z0 + 1.5 + 0.3 * math.sin(k * 0.785), math.degrees(k * 0.785) - 90))
        for k, (x, z) in enumerate(((-0.85, 0.42), (-0.5, 0.52), (-0.15, 0.62), (0.15, 0.72))): g(x, z, 0.5, lance=k % 2 == 0)
        sombre.append(brode(B(2.0, 0.05, EP), x0, z0 + 0.42, 6))
    elif variante == 1:    # la conquête : les gobelins lances levées autour d'une couronne
        dore.append(brode(B(0.42, 0.16, EP), x0, z0 + 1.4))
        for k in range(3): dore.append(brode(B(0.09, 0.16, EP), x0 - 0.15 + k * 0.15, z0 + 1.55))
        for x in (-0.8, -0.45, 0.45, 0.8): g(x, 0.3, 0.7, lance=True)
        clair.extend(gobelin(x0, z0 + 0.3, 0.6, bras_leves=True))
        for k in range(5): dore.append(brode(disque(0.04, 6, EP), x0 - 0.85 + k * 0.42, z0 + 0.22))
    else:                  # le butin : la fête autour du tas d'or, sous la lune
        tas = L.bmesh.new()
        vs = [tas.verts.new((x * 0.06 - 0.48, 0.38 * math.sqrt(max(0, 1 - ((x - 8) / 8) ** 2)), 0)) for x in range(17)]
        tas.faces.new(vs)
        L.bmesh.ops.solidify(tas, geom=list(tas.faces), thickness=EP)
        dore.append(T(plat_xz(tas), (x0, 0, z0 + 0.25)))
        clair.append(brode(disque(0.16, 12, EP), x0 + 0.65, z0 + 1.55))
        for x in (-0.82, 0.62, 0.9): g(x, 0.25, 0.55, bras_leves=True)
        for k in range(6): dore.append(brode(disque(0.03, 6, EP), x0 + rnd.uniform(-0.35, 0.3), z0 + 0.85 + rnd.uniform(0, 0.25)))
    return sombre, dore, clair


def toile_tissee(r, rnd, W, H, Z, fond, bord_case, scenes, nx=8):
    """Toile pendue (x de -W/2 à W/2, haut en Z, H de haut) : trame, bordure, scènes [(variante, x0)], perche."""
    toile = T(tissu(W, H, rnd, onde=0.02, dechire=0.12, nx=nx, nz=6, ep=0.012), (0, 0, Z))
    trame = []
    z = Z - 0.2
    while z > Z - H + 0.25:                                    # bandes de trame, à peine plus sombres
        trame.append(T(B(W - 0.3, 0.003, 0.035), (0, -0.009, z)))
        z -= 0.09
    bord = [T(B(W - 0.04, 0.008, 0.12), (0, -0.01, Z - 0.09)), T(B(W - 0.1, 0.008, 0.08), (0, -0.01, Z - H + 0.25))]
    for x in [-W / 2 + 0.08, W / 2 - 0.08] + [x0 + s * 1.15 for _, x0 in scenes for s in (-1, 1) if abs(x0 + s * 1.15) < W / 2 - 0.3]:
        bord.append(T(B(0.1, 0.008, H - 0.36), (x, -0.01, Z - H / 2 + 0.06)))
    sombre, dore, clair = [], [], []
    for v, x0 in scenes:
        s_, d_, c_ = scene(v, x0, Z - H + 0.3, rnd)
        sombre += s_; dore += d_; clair += c_
    sombre = [T(b, (0, -0.012, 0)) for b in sombre]
    dore = [T(b, (0, -0.012, 0)) for b in dore]
    clair = [T(b, (0, -0.012, 0)) for b in clair]
    perche = [T(R.poutre(W + 0.5, 0.07, rnd, 0.01), (0, 0, Z + 0.06))]
    cordes = []
    x = -W / 2 + 0.3
    while x < W / 2:
        cordes.append(T(B(0.05, 0.08, 0.05), (x, 0.0, Z + 0.06)))
        x += 1.2
    for s in (-1, 1): cordes.append(T(B(0.03, 0.03, 0.22), (s * (W / 2 - 0.2), 0.04, Z + 0.17), (0, s * -18, 0)))
    # Teintes : tout reste dans la famille du fond (fils passés), le « sombre » est le fond assombri.
    mat("Toile", [toile], r, fond, Z - H, Z, clair=0.38, sombre=0.6)
    mat("Trame", trame, r, fond, Z - H, Z, clair=0.5, sombre=0.66)
    mat("Bordure", bord, r, bord_case, Z - H, Z, clair=0.42, sombre=0.62)
    mat("Motifs", sombre, r, fond, Z - H, Z, clair=0.66, sombre=0.72)
    mat("Or", dore, r, PAILLE, Z - H, Z, clair=0.5, sombre=0.62)          # fil d'or passé
    mat("Clair", clair, r, fond if fond != PAILLE else CREME, Z - H, Z, clair=0.2, sombre=0.3)
    R.bois("Perche", perche, r, "ancien", Z - 0.2, Z + 0.2)
    R.corde(cordes, r)


def tapisserie(r, rnd, variante):
    """Tapisserie suspendue à une perche (2,4 x 2 m) : une scène. Mur en +y, toile vers -y, haut à 2,8 m."""
    fond, bord = [(ROUGE, PAILLE), (PAILLE, ROUGE), (OLIVE, PAILLE)][variante]
    toile_tissee(r, rnd, 2.4, 2.0, 2.72, fond, bord, [(variante, 0.0)])


def tapisserie_longue(r, rnd, ordre, fond=ROUGE, bord=PAILLE):
    """Fresque tissée de 6,6 m (une moitié du mur de la salle de la fresque, de part et d'autre de la porte) :
    trois scènes de l'histoire des gobelins."""
    toile_tissee(r, rnd, 6.6, 2.0, 2.72, fond, bord, [(v, x) for v, x in zip(ordre, (-2.2, 0.0, 2.2))], nx=18)


# ---------- tapis rouge taché (chapelle, conseil) ----------

def tache(rnd, rayon, n=10):
    rs = [rayon * rnd.uniform(0.55, 1.15) for _ in range(n)]
    bm = L.bmesh.new()
    vs = [bm.verts.new((math.cos(2 * math.pi * k / n) * rs[k], math.sin(2 * math.pi * k / n) * rs[k], 0)) for k in range(n)]
    bm.faces.new(vs)
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.004)
    return bm


def tapis_tache(r, rnd):
    """Vieux tapis rouge de la tour (2 x 6 m, long selon y) : bordure dorée passée, franges, taches de vin, de
    graisse et de boue, un trou rapiécé, un coin retourné."""
    W, Lg = 2.0, 6.0
    nx, ny = 6, 18
    bm = L.bmesh.new()
    vs = [[bm.verts.new((-W / 2 + W * i / nx, -Lg / 2 + Lg * j / ny, 0.008 + 0.006 * math.sin(i * 1.3 + j * 0.7))) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx): bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]))
    for v in vs[ny][nx - 1:]: v.co.z += 0.12; v.co.y -= 0.12            # coin retourné
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.012)
    bord = []
    for s in (-1, 1):
        bord.append(T(B(0.14, Lg - 0.3, 0.006), (s * (W / 2 - 0.16), 0, 0.022)))
        bord.append(T(B(W - 0.3, 0.14, 0.006), (0, s * (Lg / 2 - 0.2), 0.022)))
    franges = [T(B(0.03, 0.14, 0.006), (-W / 2 + 0.08 + k * 0.12, s * (Lg / 2 + 0.06), 0.01)) for s in (-1,) for k in range(16)]
    franges += [T(B(0.03, 0.14, 0.006), (-W / 2 + 0.08 + k * 0.12, Lg / 2 + 0.04, 0.012)) for k in range(14)]
    vin, boue, graisse, trou, piece = [], [], [], [], []
    for _ in range(7): vin.append(T(tache(rnd, rnd.uniform(0.12, 0.3)), (rnd.uniform(-0.7, 0.7), rnd.uniform(-2.6, 2.6), 0.026), (0, 0, rnd.uniform(0, 90))))
    for _ in range(5): boue.append(T(tache(rnd, rnd.uniform(0.15, 0.35), 12), (rnd.uniform(-0.75, 0.75), rnd.uniform(-2.7, 2.4), 0.027), (0, 0, rnd.uniform(0, 90))))
    for _ in range(4): graisse.append(T(tache(rnd, rnd.uniform(0.1, 0.22)), (rnd.uniform(-0.7, 0.7), rnd.uniform(-2.6, 2.6), 0.028)))
    trou.append(T(tache(rnd, 0.16), (0.45, -1.2, 0.029)))
    piece.append(T(B(0.42, 0.36, 0.006), (-0.5, 1.4, 0.03), (0, 0, 12)))
    clous = [R.clou((-0.5 + 0.18 * sx, 1.4 + 0.15 * sy, 0.035)) for sx in (-1, 1) for sy in (-1, 1)]
    mat("Tapis", [bm], r, ROUGE, 0, 0.15, clair=0.45, sombre=0.55)
    mat("Bordure", bord, r, L.OR, clair=0.55, sombre=0.6)
    mat("Franges", franges, r, CREME, clair=0.35, sombre=0.45)
    mat("Vin", vin, r, ROUGE, clair=0.85, sombre=0.9)
    mat("Boue", boue, r, BRUN, clair=0.8, sombre=0.85)
    mat("Graisse", graisse, r, PAILLE, clair=0.65, sombre=0.7)
    mat("Trou", trou, r, L.NOIR, clair=0.85, sombre=0.9)
    mat("Piece", piece, r, BLEU_GRIS, clair=0.4, sombre=0.45)
    R.clous_noirs(clous, r)


# ---------- tas d'ordures (dépotoir) ----------

AX, AY, AZ = 2.6, 2.1, 1.2   # retour de Roman (10/12) : une vraie montagne, qu'on peut gravir (pente < 35°)


def hauteur_tas(x, y):
    k = 1 - (x / AX) ** 2 - (y / AY) ** 2
    return AZ * k ** 1.3 if k > 0 else 0.0


def tas_ordures(r, rnd):
    """Tas d'ordures au milieu du dépotoir (environ 4 x 3,2 m, 0,9 m de haut), qui s'étale en pente douce jusqu'au
    sol : terre et boue, planches cassées, os, crânes, bouteilles, chiffons, tonneau éventré, épluchures, flaque verte."""
    bm = L.bmesh.new()
    L.bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
    L.bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.02], context='VERTS')
    for v in bm.verts:
        x, y = v.co.x * AX * 1.25, v.co.y * AY * 1.25
        bosse = rnd.uniform(-0.05, 0.05) + 0.07 * math.sin(v.co.x * 9) * math.cos(v.co.y * 7)
        v.co = Vector((x, y, max(0.0, hauteur_tas(x / 1.05, y / 1.05) + bosse * v.co.z)))
    bord = [e for e in bm.edges if e.is_boundary]
    if bord: L.bmesh.ops.holes_fill(bm, edges=bord)
    def sur(x, y): return hauteur_tas(x, y)
    def point(t0=0, t1=1):
        a = rnd.uniform(0, 2 * math.pi); t = math.sqrt(rnd.uniform(t0, t1))
        return math.cos(a) * AX * t, math.sin(a) * AY * t
    bois, os_, sombre, bouteilles_, chiffons, verts, fers = [], [], [], [], [], [], []
    for _ in range(26):                                                   # planches cassées plantées dans le tas
        x, y = point(0, 0.8)
        bois.append(T(R.planche(rnd.uniform(0.12, 0.2), rnd.uniform(0.5, 1.0), 0.03, rnd, 0.2, 0.08),
                      (x, y, sur(x, y) - 0.25), (rnd.uniform(-60, 60), rnd.uniform(-60, 60), rnd.uniform(0, 180))))
    for _ in range(18):                                                   # os
        x, y = point(0, 1.1)
        os_.append(T(L.fusionner(B(0.05, 0.36, 0.05, 0.01), T(boule(0.045), (0, 0.18, 0)), T(boule(0.045), (0, -0.18, 0))),
                     (x, y, sur(x, y) + 0.02), (rnd.uniform(-20, 20), rnd.uniform(-20, 20), rnd.uniform(0, 180))))
    for _ in range(5):                                                    # crânes
        x, y = point(0, 0.7)
        c = L.fusionner(bosseler(boule(0.13, 1), rnd, 0.01), T(B(0.12, 0.09, 0.07, 0.01), (0, -0.09, -0.07)))
        os_.append(T(c, (x, y, sur(x, y) + 0.05), (rnd.uniform(-25, 25), 0, rnd.uniform(0, 360))))
    for _ in range(16):                                                   # bouteilles couchées
        x, y = point(0, 1.1)
        bouteilles_.append(T(bouteille(rnd, 0.28), (x, y, sur(x, y) + 0.05), (90 + rnd.uniform(-20, 20), 0, rnd.uniform(0, 360))))
    for _ in range(12):                                                   # chiffons
        x, y = point(0, 0.9)
        c = tissu(rnd.uniform(0.3, 0.5), rnd.uniform(0.3, 0.45), rnd, 0.0, 0.1, 3, 3, 0.01)
        chiffons.append(T(c, (x, y, sur(x, y) + 0.03), (rnd.uniform(70, 110), 0, rnd.uniform(0, 360))))
    for _ in range(24):                                                   # épluchures, trognons, choux pourris
        x, y = point(0, 1.15)
        verts.append(T(bosseler(boule(rnd.uniform(0.05, 0.11)), rnd, 0.02), (x, y, sur(x, y) + 0.02)))
    flaque = T(tache(rnd, 0.6, 14), (1.5, -1.25, 0.012))
    corps, cercles = tonneau(0.7, 0.3, rnd)                               # tonneau éventré au pied du tas
    L.bmesh.ops.delete(corps, geom=[v for v in corps.verts if v.co.x > 0.12 and v.co.z > 0.2], context='VERTS')
    bois.append(T(corps, (-1.5, -0.9, 0.25), (80, 0, 30)))
    fers += [T(c, (-1.5, -0.9, 0.25), (80, 0, 30)) for c in cercles[:2]]
    fers.append(T(L.tour([(0.2, 0), (0.24, 0.12), (0.2, 0.2), (0, 0.2)], 8), (0.9, 0.5, sur(0.9, 0.5) - 0.05), (110, 0, 40)))   # marmite percée
    mat("Tas", [bm], r, TERRE, 0, AZ, clair=0.55, sombre=0.9)
    R.bois("Planches", bois, r, "ancien", 0, 1)
    mat("Os", os_, r, CREME, 0, 1, clair=0.2, sombre=0.55)
    mat("Bouteilles", bouteilles_, r, VERRE, 0, 1, clair=0.3, sombre=0.8)
    mat("Chiffons", chiffons, r, BLEU_GRIS, 0, 1, clair=0.4, sombre=0.85)
    mat("Pourriture", verts + [flaque], r, VERT, 0, 1, clair=0.45, sombre=0.85)
    R.fer(fers, r)


# ---------- étals ----------

def treteaux(lg, prof, haut, rnd, bois):
    """Plateau de planches sur deux tréteaux en X."""
    for k in range(3):
        bois.append(T(B(lg + rnd.uniform(-0.05, 0.05), prof / 3 - 0.01, 0.05, 0.008), (rnd.uniform(-0.03, 0.03), -prof / 3 + k * prof / 3, haut - 0.025), (0, rnd.uniform(-1, 1), 0)))
    for x in (-lg / 2 + 0.3, lg / 2 - 0.3):
        for s in (-1, 1):
            bois.append(T(B(0.06, 0.06, haut * 1.12, 0.01), (x, 0, haut / 2 - 0.03), (s * 22, 0, 0)))
        bois.append(T(B(0.07, prof * 0.9, 0.06, 0.01), (x, 0, haut - 0.09)))


def etal_nourriture(r, rnd):
    """Étal du garde-manger contre le mur : table sur tréteaux couverte de fromages, pains, pommes et choux ; derrière,
    un portique de perches d'où pendent jambons, chapelets de saucisses et poissons séchés ; sacs et panier au pied."""
    bois, cordes, viande, fromages, pains, rouges, verts, poissons, sacs = [], [], [], [], [], [], [], [], []
    treteaux(2.4, 0.85, 0.9, rnd, bois)
    for x in (-1.15, 1.15):
        bois.append(T(R.poteau(2.25, 0.09, rnd), (x, 0.42, 0)))
    bois.append(T(R.poutre(2.6, 0.08, rnd, 0.01), (0, 0.42, 2.12)))
    for k, x in enumerate((-0.95, -0.55, -0.15, 0.25, 0.65, 1.0)):
        sorte = k % 3
        zc = 2.08
        cordes.append(T(B(0.02, 0.02, 0.22), (x, 0.42, zc - 0.11)))
        if sorte == 0:   # jambon
            viande.append(T(bosseler(boule(1, 1), rnd, 0.05), (x, 0.42, zc - 0.42), (0, 0, 0), (0.13, 0.11, 0.22)))
        elif sorte == 1:  # chapelet de saucisses
            for j in range(5):
                viande.append(T(B(0.06, 0.06, 0.13, 0.02), (x + 0.04 * math.sin(j), 0.42, zc - 0.3 - j * 0.12), (0, 15 * (j % 2 * 2 - 1), 0)))
        else:            # poissons séchés
            for j in (-1, 1):
                poissons.append(T(L.fusionner(B(0.1, 0.03, 0.32, 0.01, (0.4, 1)), T(B(0.14, 0.02, 0.08), (0, 0, -0.2))), (x + j * 0.07, 0.42, zc - 0.4)))
    for x in (-0.85, 0.3):                                                   # meules de fromage, une entamée
        fromages.append(T(prisme(10, [0.2, 0.2], [0, 0.12]), (x, -0.15, 0.9)))
    fromages.append(T(prisme(10, [0.16, 0.16], [0, 0.1]), (-0.85, -0.12, 1.02)))
    fromages.append(T(prisme(3, [0.12, 0.12], [0, 0.09], rot=0.3), (0.65, -0.25, 0.9)))
    for k in range(4):                                                       # pains
        pains.append(T(bosseler(boule(1, 1), rnd, 0.05), (-0.35 + k * 0.17, 0.12 + (k % 2) * 0.1, 0.96), (0, 0, rnd.uniform(0, 90)), (0.13, 0.08, 0.06)))
    for k in range(9):                                                       # pommes et choux
        x, y = rnd.uniform(0.75, 1.1), rnd.uniform(-0.3, 0.25)
        (rouges if k % 3 else verts).append(T(boule(0.05 if k % 3 else 0.09), (x, y, 0.96 if k % 3 else 0.98)))
    for x in (-0.7, 0.85):                                                   # sacs au pied
        sacs.append(T(bosseler(boule(1, 1), rnd, 0.06), (x, 0.1, 0.28), (0, 0, rnd.uniform(0, 60)), (0.26, 0.22, 0.32)))
        cordes.append(T(B(0.12, 0.12, 0.05), (x, 0.1, 0.6)))
    panier = L.tour([(0.18, 0), (0.24, 0.22), (0.22, 0.24), (0.2, 0.02)], 10, fermer_haut=False)
    bois.append(T(panier, (0.15, -0.35, 0)))
    for k in range(4): rouges.append(T(boule(0.05), (0.08 + 0.12 * (k % 2), -0.38 + 0.1 * (k // 2), 0.2)))
    R.bois("Bois", bois, r, "recent", 0, 2.2)
    R.corde(cordes, r)
    mat("Viande", viande, r, TERRE_CUITE, 1.3, 2.0, clair=0.35, sombre=0.75)
    mat("Fromages", fromages, r, PAILLE, 0.9, 1.15, clair=0.1, sombre=0.4)
    mat("Pains", pains, r, PAILLE, 0.9, 1.05, clair=0.45, sombre=0.75)
    mat("Pommes", rouges, r, ROUGE, clair=0.25, sombre=0.55)
    mat("Choux", verts, r, VERT, clair=0.2, sombre=0.6)
    mat("Poissons", poissons, r, BLEU_GRIS, 1.4, 1.9, clair=0.25, sombre=0.6)
    mat("Sacs", sacs, r, CREME, 0, 0.6, clair=0.35, sombre=0.8)


def etal_marche(r, rnd, variante):
    """Étal du marché aux puces : table sur tréteaux, auvent de toile rayée (déchirée devant) sur quatre perches,
    objets volés aux villageois : pots, cruches, casque, chandelier, livres, tapis roulé, épée."""
    c1, c2 = [(ROUGE, CREME), (BLEU_GRIS, CREME), (VERT, PAILLE)][variante]
    bois, cordes, t1, t2, terre, fer, livres_r, livres_b, tapis = [], [], [], [], [], [], [], [], []
    treteaux(2.2, 0.85, 0.85, rnd, bois)
    for x in (-1.05, 1.05):
        bois.append(T(R.poteau(1.95, 0.07, rnd), (x, -0.55, 0)))
        bois.append(T(R.poteau(2.35, 0.07, rnd), (x, 0.5, 0)))
    for y, z in ((-0.55, 1.92), (0.5, 2.32)):
        bois.append(T(R.poutre(2.25, 0.06, rnd, 0.01), (0, y, z)))
    # Auvent : bandes alternées tendues de l'arrière (haut) vers l'avant (bas), bord avant en dents.
    n = 6
    pente = math.degrees(math.atan2(0.4, 1.05))
    for k in range(n):
        x = -1.1 + (k + 0.5) * 2.2 / n
        bande = tissu(2.2 / n + 0.01, 1.25, rnd, onde=0.0, dechire=0.12 if k % 2 else 0.2, nx=1, nz=4, ep=0.01)
        (t1 if k % 2 == 0 else t2).append(T(bande, (x, 0.5, 2.33), (90 - pente, 0, 0)))
    for x in (-1.05, 1.05): cordes.append(T(B(0.08, 0.08, 0.06), (x, 0.5, 2.3)))
    # Marchandise sur la table (dessus à 0,85).
    Z = 0.85
    for k, (x, y) in enumerate(((-0.85, -0.1), (-0.6, 0.2), (0.75, 0.22))):
        p = [(0.08, 0), (0.12, 0.1), (0.1, 0.2), (0.06, 0.24), (0.07, 0.27), (0, 0.27)] if k != 1 else [(0.1, 0), (0.14, 0.08), (0.12, 0.16), (0, 0.16)]
        terre.append(T(L.tour(p, 8), (x, y, Z)))
    fer.append(T(L.sphere(0.13, 8, 6, 1, 1, 0.9, moitie=True), (-0.25, -0.15, Z + 0.01)))                    # casque
    fer.append(T(L.fusionner(prisme(6, [0.07, 0.03, 0.02, 0.02], [0, 0.03, 0.05, 0.32]), T(B(0.22, 0.02, 0.02), (0, 0, 0.3)),
                             T(prisme(6, [0.02, 0.02], [0, 0.05]), (-0.1, 0, 0.31)), T(prisme(6, [0.02, 0.02], [0, 0.05]), (0.1, 0, 0.31))), (0.2, 0.25, Z)))  # chandelier
    fer.append(T(L.fusionner(B(0.06, 0.8, 0.012), T(B(0.2, 0.04, 0.025), (0, -0.4, 0)), T(B(0.035, 0.16, 0.03), (0, -0.5, 0))), (0.45, -0.1, Z + 0.015), (0, 0, 70)))  # épée
    for k in range(3):
        (livres_r if k % 2 == 0 else livres_b).append(T(B(0.2, 0.15, 0.045, 0.005), (0.85, -0.2, Z + 0.025 + k * 0.045), (0, 0, rnd.uniform(-15, 15))))
    tapis.append(T(prisme(8, [0.09, 0.09], [0, 0.7]), (-0.15, 0.25, Z + 0.09), (0, 90, 4)))
    bois.append(T(B(0.4, 0.3, 0.25, 0.01, (1, 1), True), (-0.9, 0.3, 0)))                              # caisse sous la table
    terre.append(T(L.tour([(0.12, 0), (0.16, 0.15), (0.12, 0.3), (0.08, 0.36), (0, 0.36)], 8), (0.7, 0.15, 0)))
    R.bois("Bois", bois, r, "recent", 0, 2.3)
    R.corde(cordes, r)
    mat("Toile", t1, r, c1, 1.6, 2.35, clair=0.3, sombre=0.6)
    mat("Toile2", t2, r, c2, 1.6, 2.35, clair=0.25, sombre=0.55)
    mat("Poterie", terre, r, TERRE_CUITE, 0, 1.2, clair=0.25, sombre=0.75)
    mat("Fer", fer, r, ROUILLE, 0.8, 1.2, clair=0.35, sombre=0.8)
    mat("LivresRouges", livres_r, r, ROUGE, clair=0.4, sombre=0.7)
    mat("LivresBleus", livres_b, r, BLEU_GRIS, clair=0.4, sombre=0.7)
    mat("Tapis", tapis, r, PAILLE, clair=0.3, sombre=0.6)


# ---------- pont suspendu et gouffre (pont de planches) ----------

PONT_L, PONT_W = 7.8, 2.0


def pont_suspendu(r, rnd):
    """Pont de planches suspendu (7,8 x 2 m, long selon y) : planches en travers sur deux longerons, quelques-unes
    manquantes ou cassées, quatre poteaux aux bouts, mains courantes de corde qui pendent, suspentes."""
    bois, cordes, fers = [], [], []
    def creux(y): return -0.07 * (1 - (2 * y / PONT_L) ** 2)
    y = -PONT_L / 2 + 0.15
    k = 0
    while y < PONT_L / 2 - 0.1:
        manque = k in (9, 16)
        casse = k in (5, 13, 20)
        if not manque:
            lg = PONT_W - 0.05 + rnd.uniform(-0.08, 0.05)
            dx = rnd.uniform(-0.04, 0.04)
            if casse: lg *= 0.55; dx = (PONT_W - lg) / 2 * (1 if k % 2 else -1)
            bois.append(T(B(lg, 0.24, 0.05, 0.008), (dx, y, creux(y) - 0.005), (rnd.uniform(-2, 2), 0, rnd.uniform(-3, 3))))
        y += 0.3; k += 1
    for s in (-1, 1):                                                        # longerons
        bois.append(T(R.poutre(PONT_L + 0.3, 0.12, rnd, 0.01), (s * 0.75, 0, -0.08), (0, 0, 90)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            bois.append(T(R.poteau(1.35, 0.14, rnd), (sx * 1.1, sy * (PONT_L / 2 + 0.05), -0.05)))
            fers.append(T(R.lien((0, 0, 0), 0.085, 0.06), (sx * 1.1, sy * (PONT_L / 2 + 0.05), 1.1)))
        cordes.append(L.tube((sx * 1.1, -PONT_L / 2, 1.18), (sx * 1.05, 0, 0.55), (sx * 1.1, PONT_L / 2, 1.18), 0.025, 0.025, 6, 16))
        cordes.append(L.tube((sx * 1.0, -PONT_L / 2, 0.05), (sx * 0.95, 0, -0.25), (sx * 1.0, PONT_L / 2, 0.05), 0.02, 0.02, 6, 16))
        for j in range(1, 12):
            t = j / 12
            yy = -PONT_L / 2 + PONT_L * t
            zh = (1 - t) ** 2 * 1.18 + 2 * (1 - t) * t * 0.55 + t * t * 1.18
            zb = creux(yy) - 0.02
            cordes.append(T(B(0.018, 0.018, zh - zb), (sx * 1.03, yy, (zh + zb) / 2)))
    R.bois("Bois", bois, r, "recent", -0.2, 1.3)
    R.corde(cordes, r)
    R.fer(fers, r)


GX, GY, GZ = 10.0, 6.0, 4.0


def gouffre_pont(r, rnd):
    """Gouffre de 10 x 6 m (x, y) qui traverse la salle sous le pont : parois de roche en blocs irréguliers qui
    descendent à 4 m, fond noir, rebord de dalles cassées. Le haut des parois est au niveau du sol (z = 0)."""
    roche, fond, rebord = [], [], []
    for (lg, axe, pos, sens) in ((GX, 'x', GY / 2, 1), (GX, 'x', -GY / 2, -1), (GY, 'y', GX / 2, 1), (GY, 'y', -GX / 2, -1)):
        t = -lg / 2
        while t < lg / 2:
            w = rnd.uniform(0.5, 1.1)
            for j in range(4):
                h = GZ / 4
                z = -h * (j + 0.5)
                rentre = rnd.uniform(0.0, 0.25) + j * 0.12
                ep = 0.6
                c = (t + w / 2, pos - sens * (rentre - ep / 2 + 0.3), z) if axe == 'x' else (pos - sens * (rentre - ep / 2 + 0.3), t + w / 2, z)
                taille = (w + 0.05, ep, h + 0.05) if axe == 'x' else (ep, w + 0.05, h + 0.05)
                roche.append(T(B(*taille, 0.04), c, (rnd.uniform(-4, 4), rnd.uniform(-4, 4), rnd.uniform(-3, 3))))
            # rebord : dalle cassée qui avance un peu au-dessus du vide
            rw = w * rnd.uniform(0.6, 0.95)
            ce = (t + w / 2, pos - sens * rnd.uniform(0.05, 0.2), -0.07) if axe == 'x' else (pos - sens * rnd.uniform(0.05, 0.2), t + w / 2, -0.07)
            rebord.append(T(B(rw if axe == 'x' else 0.45, 0.45 if axe == 'x' else rw, 0.16, 0.02), ce, (0, 0, rnd.uniform(-6, 6))))
            t += w
    fond.append(T(B(GX + 1, GY + 1, 0.1), (0, 0, -GZ - 0.05)))
    for _ in range(14):
        fond.append(T(bosseler(boule(rnd.uniform(0.2, 0.45), 1), rnd, 0.05), (rnd.uniform(-4.5, 4.5), rnd.uniform(-2.5, 2.5), -GZ), (0, 0, 0), (1.3, 1, 0.6)))
    mat("Parois", roche, r, L.PIERRE_SOMBRE, -GZ, 0, clair=0.2, sombre=0.97)
    mat("Fond", fond, r, L.NOIR, -GZ - 0.2, -GZ + 0.5, clair=0.85, sombre=0.95)
    mat("Rebord", rebord, r, L.PIERRE, -0.2, 0.02, clair=0.25, sombre=0.6)


# ---------- peau d'ours (salle des trophées) ----------

def peau_ours(r, rnd):
    """Immense peau d'ours étalée au sol (environ 4 x 3,6 m) : contour de fourrure en dents, quatre pattes écartées
    aux griffes claires, raie plus sombre sur le dos, tête en relief gueule ouverte (crocs), vers +y."""
    n = 72
    def rayon(a):
        c, s = math.cos(a), math.sin(a)
        base = 1.0 / math.sqrt((c / 1.25) ** 2 + (s / 1.05) ** 2)
        patte = 0.0
        for ap in (math.radians(35), math.radians(145), math.radians(-35), math.radians(-145)):
            d = math.atan2(math.sin(a - ap), math.cos(a - ap))
            patte += 0.75 * math.exp(-(d / 0.16) ** 2)
        cou = 0.35 * math.exp(-((a - math.pi / 2) / 0.28) ** 2)
        queue = 0.18 * math.exp(-((a + math.pi / 2) / 0.12) ** 2)
        return base + patte + cou + queue
    pts = []
    for k in range(n):
        a = 2 * math.pi * k / n
        rr = rayon(a) * (1 + rnd.uniform(-0.04, 0.04) + (0.05 if k % 2 else -0.03))      # bord en dents de fourrure
        pts.append((math.cos(a) * rr, math.sin(a) * rr - 0.2))
    bm = L.bmesh.new()
    centre = bm.verts.new((0, -0.1, 0.05))
    anneau = [bm.verts.new((x, y, 0.012 + 0.01 * rnd.random())) for x, y in pts]
    mi = [bm.verts.new((x * 0.6, y * 0.6 - 0.04, 0.04 + 0.01 * rnd.random())) for x, y in pts]
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new((anneau[k], anneau[j], mi[j], mi[k]))
        bm.faces.new((mi[k], mi[j], centre))
    L.bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.012)
    raie = [T(L.fusionner(*[T(bosseler(boule(1, 1), rnd, 0.1), (0, y, 0), (0, 0, 0), (0.22 - abs(y) * 0.06, 0.32, 0.03)) for y in (-0.9, -0.45, 0.0, 0.45)]), (0, 0, 0.045))]
    griffes, crocs, noir = [], [], []
    for ap in (35, 145, -35, -145):
        a = math.radians(ap)
        rr = rayon(a) * 0.98
        px, py = math.cos(a) * rr, math.sin(a) * rr - 0.2
        for k in (-1.5, -0.5, 0.5, 1.5):
            d = Vector((math.cos(a), math.sin(a), 0))
            cote = Vector((-d.y, d.x, 0)) * k * 0.07
            griffes.append(T(prisme(4, [0.025, 0.0], [0, 0.13]), (px + cote.x, py + cote.y, 0.02), (0, 90, ap)))
    # Tête : crâne bosselé, museau, oreilles, nez, gueule ouverte et crocs.
    hy = rayon(math.pi / 2) - 0.2 + 0.05
    tete = [T(bosseler(boule(1, 2), rnd, 0.04), (0, hy, 0.16), (0, 0, 0), (0.34, 0.38, 0.2)),
            T(bosseler(boule(1, 1), rnd, 0.03), (0, hy + 0.36, 0.13), (0, 0, 0), (0.17, 0.22, 0.11))]
    for s in (-1, 1): tete.append(T(boule(0.09, 1), (s * 0.27, hy - 0.12, 0.3), (0, 0, 0), (1, 0.6, 1)))
    noir.append(T(boule(0.06, 1), (0, hy + 0.56, 0.18), (0, 0, 0), (1, 0.7, 0.6)))
    for s in (-1, 1): noir.append(T(boule(0.035, 1), (s * 0.13, hy + 0.12, 0.3)))
    noir.append(T(B(0.2, 0.16, 0.03), (0, hy + 0.44, 0.04)))                       # gueule ouverte
    for s in (-1, 1):
        crocs.append(T(prisme(4, [0.022, 0.0], [0, 0.08]), (s * 0.08, hy + 0.48, 0.12), (180, 0, 0)))
        crocs.append(T(prisme(4, [0.018, 0.0], [0, 0.06]), (s * 0.07, hy + 0.47, 0.03)))
    mat("Fourrure", [bm] + tete, r, BRUN, 0, 0.35, clair=0.5, sombre=0.8)
    mat("Raie", raie, r, BRUN, 0, 0.1, clair=0.82, sombre=0.88)
    mat("Griffes", griffes + crocs, r, CREME, clair=0.15, sombre=0.4)
    mat("Nez", noir, r, L.NOIR, clair=0.75, sombre=0.9)


# ---------- table du conseil ----------

def table_conseil(r, rnd):
    """Grande table ancienne du conseil (4,4 x 2,2 m) : plateau de quatre madriers épais, pieds massifs taillés,
    traverses, équerres de fer rouillé ; runes gravées tout autour du plateau et grand cercle de runes au milieu ;
    sur la table : une carte roulée, des bougies, un poignard planté."""
    LX, LY, H = 4.4, 2.2, 0.95
    bois, fers, gravees, cire, feu, carte = [], [], [], [], [], []
    for k in range(4):
        y = -LY / 2 + LY / 8 + k * LY / 4
        bois.append(T(B(LX + rnd.uniform(-0.06, 0.06), LY / 4 - 0.012, 0.15, 0.02), (rnd.uniform(-0.03, 0.03), y, H - 0.075), (rnd.uniform(-0.5, 0.5), 0, 0)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p = prisme(8, [0.18, 0.15, 0.17, 0.12, 0.16], [0, 0.12, 0.35, 0.6, H - 0.15], rot=math.pi / 8)
            bois.append(T(p, (sx * (LX / 2 - 0.35), sy * (LY / 2 - 0.3), 0)))
            fers.append(T(B(0.32, 0.32, 0.04, 0.01), (sx * (LX / 2 - 0.2), sy * (LY / 2 - 0.2), H + 0.005)))
        bois.append(T(R.poutre(LY - 0.5, 0.12, rnd, 0.01), (sx * (LX / 2 - 0.35), 0, 0.25), (0, 0, 90)))
    bois.append(T(R.poutre(LX - 0.6, 0.14, rnd, 0.01), (0, 0, 0.3)))
    for sy in (-1, 1):                                   # runes sur les chants du plateau
        gravees += R.runes((0, sy * (LY / 2 + 0.002), H - 0.075), (1, 0, 0), (0, 0, 1), (0, sy, 0), 0.09, 20, rnd, 0.2)
    for sx in (-1, 1):
        gravees += R.runes((sx * (LX / 2 + 0.002), 0, H - 0.075), (0, 1, 0), (0, 0, 1), (sx, 0, 0), 0.09, 9, rnd, 0.2)
    for k in range(14):                                  # cercle de runes au milieu du plateau
        a = 2 * math.pi * k / 14
        gravees += R.runes((math.cos(a) * 0.62, math.sin(a) * 0.62, H), (-math.sin(a), math.cos(a), 0), (math.cos(a), math.sin(a), 0), (0, 0, 1), 0.1, 1, rnd)
    cercle = L.tore(0.45, 0.015, 24, 4)
    gravees.append(T(cercle, (0, 0, H + 0.002)))
    for x, y in ((-1.6, 0.6), (1.5, -0.55), (-1.3, -0.7)):  # bougies fondues
        h = rnd.uniform(0.1, 0.22)
        cire.append(T(prisme(8, [0.07, 0.07, 0.05, 0.05], [0, 0.02, 0.03, h]), (x, y, H)))
        feu.append(T(prisme(5, [0.02, 0.0], [0, 0.06]), (x, y, H + h)))
    carte.append(T(prisme(8, [0.06, 0.06], [0, 0.8]), (0.9, 0.35, H + 0.06), (0, 90, 15)))
    carte.append(T(B(0.6, 0.45, 0.006), (0.55, 0.05, H + 0.004), (0, 0, -10)))
    fers.append(T(L.fusionner(B(0.03, 0.012, 0.28), T(B(0.1, 0.03, 0.02), (0, 0, 0.15)), T(B(0.03, 0.03, 0.1), (0, 0, 0.21))), (-0.4, -0.5, H + 0.1), (0, 12, 0)))
    R.bois("Bois", bois, r, "ancien", 0, H)
    R.gravures(gravees, r, 0, H)
    R.fer(fers, r)
    mat("Cire", cire, r, CREME, clair=0.2, sombre=0.5)
    mat("Flammes", feu, r, L.FEU, clair=0.1, sombre=0.4)
    mat("Carte", carte, r, PAILLE, clair=0.25, sombre=0.5)


# ---------- ordures au sol (dépotoir) ----------

def ordures_sol(r, rnd):
    """Saletés plates (environ 4 x 4 m, moins de 8 cm) à semer sur le sol du dépotoir : boue, flaques verdâtres,
    épluchures, os rongés, chiffons, tessons ; on marche dessus."""
    boue, vert, os_, chiffons, tessons = [], [], [], [], []
    for _ in range(7):
        boue.append(T(tache(rnd, rnd.uniform(0.3, 0.65), 12), (rnd.uniform(-1.6, 1.6), rnd.uniform(-1.6, 1.6), 0.004), (0, 0, rnd.uniform(0, 90))))
    for _ in range(3):
        vert.append(T(tache(rnd, rnd.uniform(0.15, 0.3), 10), (rnd.uniform(-1.5, 1.5), rnd.uniform(-1.5, 1.5), 0.009)))
    for _ in range(14):
        vert.append(T(bosseler(boule(rnd.uniform(0.03, 0.06)), rnd, 0.01), (rnd.uniform(-1.8, 1.8), rnd.uniform(-1.8, 1.8), 0.02), (0, 0, 0), (1.4, 1, 0.6)))
    for _ in range(6):
        os_.append(T(L.fusionner(B(0.035, 0.24, 0.035, 0.008), T(boule(0.03), (0, 0.12, 0)), T(boule(0.03), (0, -0.12, 0))),
                     (rnd.uniform(-1.8, 1.8), rnd.uniform(-1.8, 1.8), 0.025), (0, 0, rnd.uniform(0, 180))))
    for _ in range(3):
        c = tissu(rnd.uniform(0.3, 0.45), rnd.uniform(0.25, 0.4), rnd, 0.0, 0.08, 3, 3, 0.008)
        chiffons.append(T(c, (rnd.uniform(-1.6, 1.6), rnd.uniform(-1.6, 1.6), 0.02), (90, 0, rnd.uniform(0, 360))))
    for _ in range(10):
        tessons.append(T(prisme(3, [rnd.uniform(0.03, 0.06)] * 2, [0, 0.01], rot=rnd.random()), (rnd.uniform(-1.8, 1.8), rnd.uniform(-1.8, 1.8), 0.008)))
    mat("Boue", boue, r, TERRE, clair=0.75, sombre=0.85)
    mat("Pourriture", vert, r, VERT, clair=0.6, sombre=0.85)
    mat("Os", os_, r, CREME, clair=0.3, sombre=0.55)
    mat("Chiffons", chiffons, r, BLEU_GRIS, clair=0.5, sombre=0.8)
    mat("Tessons", tessons, r, VERRE, clair=0.3, sombre=0.6)


MODELES = {
    "bar_comptoir": bar_comptoir,
    "bar_etagere": bar_etagere,
    "tapisserie_arrivee": lambda r, g: tapisserie(r, g, 0),
    "tapisserie_conquete": lambda r, g: tapisserie(r, g, 1),
    "tapisserie_butin": lambda r, g: tapisserie(r, g, 2),
    "tapis_tache": tapis_tache,
    "tas_ordures": tas_ordures,
    "etal_nourriture": etal_nourriture,
    "etal_marche_rouge": lambda r, g: etal_marche(r, g, 0),
    "etal_marche_bleu": lambda r, g: etal_marche(r, g, 1),
    "etal_marche_vert": lambda r, g: etal_marche(r, g, 2),
    "pont_suspendu": pont_suspendu,
    "gouffre_pont": gouffre_pont,
    "tapisserie_longue_a": lambda r, g: tapisserie_longue(r, g, (0, 1, 2)),
    "tapisserie_longue_b": lambda r, g: tapisserie_longue(r, g, (1, 2, 0), OLIVE, PAILLE),
    "peau_ours": peau_ours,
    "table_conseil": table_conseil,
    "ordures_sol": ordures_sol,
}


def nom_fichier(n):
    return "_".join(p.capitalize() for p in n.split("_"))


def construire(n):
    L.reset()
    L._mat = None  # le matériau gardé par la bibliothèque disparaît avec la scène
    r = L.vide(R.nom_objet(n))
    MODELES[n](r, random.Random(list(MODELES).index(n) + 31))
    L.bpy.context.view_layer.update()
    return r


def planche(chemin, noms, taille=420, cols=4):
    bpy = L.bpy
    fich = []
    for i, n in enumerate(noms):
        construire(n)
        obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
        mn = Vector([min(p[k] for p in pts) for k in range(3)]); mx = Vector([max(p[k] for p in pts) for k in range(3)])
        p = chemin.replace(".png", "_%02d.png" % i)
        L.apercu(p, taille=taille, yaw=45, pitch=40, cadre=((mn + mx) / 2, max(0.6, (mx - mn).length / 2 * 1.05)))
        fich.append(p)
    lignes = (len(fich) + cols - 1) // cols
    out = bpy.data.images.new("planche", taille * cols, taille * lignes)
    px = [0.25] * (taille * cols * taille * lignes * 4)
    for i, p in enumerate(fich):
        src = list(bpy.data.images.load(p).pixels)
        cx, cy = i % cols, lignes - 1 - i // cols
        for yy in range(taille):
            a = yy * taille * 4
            b = ((cy * taille + yy) * taille * cols + cx * taille) * 4
            px[b:b + taille * 4] = src[a:a + taille * 4]
    out.pixels = px
    out.filepath_raw = chemin; out.file_format = 'PNG'; out.save()
    for p in fich: os.remove(p)


def principal():
    if NOM == "exporter":
        dossier = args[1]
        for n in MODELES:
            construire(n)
            print(n, "TRIANGLES", L.triangles())
            L.exporter(os.path.join(dossier, nom_fichier(n) + ".fbx"))
        return
    noms = list(MODELES) if NOM == "tout" else NOM.split(",")
    if SORTIE:
        if len(noms) > 1: planche(SORTIE, noms)
        else:
            construire(noms[0])
            print("TRIANGLES", L.triangles())
            L.apercu(SORTIE, taille=600, vues=2, yaw=45, pitch=40, marge=1.0)
    if FBX and len(noms) == 1:
        construire(noms[0])
        L.exporter(FBX)


if __name__ == "__main__":
    principal()
