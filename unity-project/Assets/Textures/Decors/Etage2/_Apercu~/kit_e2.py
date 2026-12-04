"""Kit de décors de l'étage 2 : les terriers (maison de lutin creusée dans la roche, et galeries de mine).
Bois miel, poutres brun foncé, terre cuite, roche brun-gris chaud, tapis rouge brique et ocre, lanternes.
Textures peintes à plat, raccordables, sans lumière marquée. 256 px par unité."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
SS = 4

MIEL = (200, 135, 63)
MIEL_CLAIR = (222, 168, 96)
MIEL_FONCE = (150, 96, 44)
POUTRE = (90, 58, 34)
POUTRE_CLAIR = (122, 82, 50)
POUTRE_FONCE = (62, 40, 24)
TC = (184, 96, 58)             # terre cuite
TC_CLAIR = (212, 130, 86)
TC_FONCE = (138, 66, 40)
CREPI = (214, 168, 124)        # enduit de terre claire
ROCHE = (122, 102, 86)
ROCHE_CLAIR = (150, 128, 108)
ROCHE_FONCE = (88, 72, 60)
MORTIER = (70, 54, 42)
TERRE = (112, 82, 58)          # terre battue
TERRE_FONCE = (84, 60, 42)
ROUGE = (168, 58, 44)          # tapis
OCRE = (206, 150, 58)
CREME = (232, 206, 160)
LANTERNE = (255, 206, 96)
LANTERNE_PALE = (255, 240, 190)
FER = (70, 66, 64)
FER_CLAIR = (112, 106, 100)
NOIR = (40, 30, 24)
JOINT = (52, 36, 26)
QUARTZ = (238, 214, 186)
AMBRE = (236, 160, 70)
FEUILLE = (98, 132, 62)
FLEUR = (226, 92, 70)

# Hauteurs communes : la cimaise (poutre qui coiffe le lambris) des murs hauts est à la même
# hauteur que la poutre qui coiffe les murs bas. Mur haut : 768 px, mur bas : 256 px.
CIMAISE_HAUT, CIMAISE_BAS = 548, 572          # sur les murs hauts
CAP_BAS = 768 - CIMAISE_BAS                   # = 196 px du sol
PLINTHE = 20                                   # plinthe sombre en bas des murs


def hexa(c):
    return np.array(c, dtype=np.float32)


def bruit(h, w, ey, ex, graine):
    """Bruit lisse et raccordable ; ey et ex : taille des formes en hauteur et en largeur."""
    r = np.random.default_rng(graine).standard_normal((h, w))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    n = np.real(np.fft.ifft2(np.fft.fft2(r) * np.exp(-(fx ** 2 * ex ** 2 + fy ** 2 * ey ** 2) * 2)))
    return (n - n.mean()) / (n.std() + 1e-6)


def melange(a, b, t):
    return a * (1 - np.clip(t, 0, 1)[..., None]) + b * np.clip(t, 0, 1)[..., None]


def vers_image(arr):
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")


class Calque:
    def __init__(self, w, h, raccord=(True, True)):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.rx, self.ry = raccord

    def _decal(self):
        xs = [-self.w, 0, self.w] if self.rx else [0]
        ys = [-self.h, 0, self.h] if self.ry else [0]
        return [(dx, dy) for dx in xs for dy in ys]

    def poly(self, pts, fill):
        for dx, dy in self._decal():
            self.d.polygon([((x + dx) * SS, (y + dy) * SS) for x, y in pts], fill=fill)

    def ligne(self, pts, fill, width):
        for dx, dy in self._decal():
            self.d.line([((x + dx) * SS, (y + dy) * SS) for x, y in pts], fill=fill, width=int(width * SS), joint="curve")

    def disque(self, x, y, r, fill):
        for dx, dy in self._decal():
            self.d.ellipse([(x + dx - r) * SS, (y + dy - r) * SS, (x + dx + r) * SS, (y + dy + r) * SS], fill=fill)

    def ovale(self, x, y, rx, ry, fill, angle=0):
        pts = [(x + rx * math.cos(t) * math.cos(angle) - ry * math.sin(t) * math.sin(angle),
                y + rx * math.cos(t) * math.sin(angle) + ry * math.sin(t) * math.cos(angle))
               for t in np.linspace(0, 2 * math.pi, 28, endpoint=False)]
        self.poly(pts, fill)

    def rect(self, x0, y0, x1, y1, fill):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], fill)

    def arrondi(self, x0, y0, x1, y1, r, fill):
        for dx, dy in self._decal():
            self.d.rounded_rectangle([(x0 + dx) * SS, (y0 + dy) * SS, (x1 + dx) * SS, (y1 + dy) * SS], radius=r * SS, fill=fill)

    def arc(self, x, y, r, a0, a1, fill, width):
        for dx, dy in self._decal():
            self.d.arc([(x + dx - r) * SS, (y + dy - r) * SS, (x + dx + r) * SS, (y + dy + r) * SS], a0, a1, fill=fill, width=int(width * SS))

    def rendu(self):
        return self.img.resize((self.w, self.h), Image.LANCZOS)


def coller_masque(dest, calque, masque):
    """Colle un calque dans dest (Calque) en le rognant à un masque (image L, taille suréchantillonnée)."""
    im = calque.img.copy()
    im.putalpha(Image.composite(im.getchannel("A"), Image.new("L", masque.size, 0), masque))
    dest.img.alpha_composite(im)


def masque_poly(W, H, pts):
    m = Image.new("L", (W * SS, H * SS), 0)
    ImageDraw.Draw(m).polygon([(x * SS, y * SS) for x, y in pts], fill=255)
    return m


# ---------------------------------------------------------------------------
# Matières de base
# ---------------------------------------------------------------------------

def grain_bois(h, w, graine, vertical=False):
    """Veinure douce du bois : longues formes dans le sens du fil (pas de relief, pas de lumière)."""
    if vertical:
        n = bruit(h, w, 90, 4, graine)
        m = bruit(h, w, 140, 30, graine + 1)
    else:
        n = bruit(h, w, 4, 90, graine)
        m = bruit(h, w, 30, 140, graine + 1)
    return n * 0.6 + m * 0.4


def planches(h, w, base, graine, larg=64, vertical=False, joints=True, teintes=0.08, joint=JOINT, clous=(70, 52, 40)):
    """Planches raccordables : une teinte par planche, des aboutages décalés, la veinure du bois.
    Renvoie le tableau de couleurs et un calque de joints et de clous."""
    r = np.random.default_rng(graine)
    arr = np.zeros((h, w, 3), np.float32) + hexa(base)
    g = grain_bois(h, w, graine, vertical)
    arr *= (1 + g[..., None] * 0.045)
    c = Calque(w, h, (True, True))
    longueur = h if vertical else w
    nb = (w if vertical else h) // larg
    for k in range(nb):
        # aboutages de la rangée k (positions le long du fil)
        nj = (1 if r.random() < 0.7 else 2) if joints else 1
        pos = np.sort(r.uniform(0, longueur, nj))
        if not joints:
            pos = np.array([0.0])
        coul = r.uniform(1 - teintes, 1 + teintes, len(pos))
        teinte_chaude = r.uniform(-6, 6, len(pos))
        axe = np.arange(longueur)
        seg = np.searchsorted(pos, axe) % len(pos)
        f = coul[seg]
        t = teinte_chaude[seg]
        if vertical:
            sl = arr[:, k * larg:(k + 1) * larg]
            sl *= f[:, None, None]
            sl[..., 0] += t[:, None]
        else:
            sl = arr[k * larg:(k + 1) * larg]
            sl *= f[None, :, None]
            sl[..., 0] += t[None, :]
        # joint entre deux rangées
        a = k * larg
        if vertical:
            c.rect(a - 2, 0, a + 2, h, joint + (255,))
        else:
            c.rect(0, a - 2, w, a + 2, joint + (255,))
        if joints:
            for p in pos:
                if vertical:
                    c.rect(a, p - 2, a + larg, p + 2, joint + (255,))
                    for s in (-1, 1):
                        for q in (16, larg - 16):
                            c.disque(a + q, p + s * 9, 2.5, clous + (255,))
                else:
                    c.rect(p - 2, a, p + 2, a + larg, joint + (255,))
                    for s in (-1, 1):
                        for q in (16, larg - 16):
                            c.disque(p + s * 9, a + q, 2.5, clous + (255,))
    return arr, c


def roche_arr(h, w, graine, n, base=ROCHE, etire=1.5, raccord_y=True, mortier=MORTIER, ep=4.0):
    """Pierres irrégulières maçonnées (cellules de Voronoï raccordables), bord sombre tout autour
    (forme, pas lumière). Renvoie le tableau de couleurs."""
    r = np.random.default_rng(graine)
    pts = np.column_stack([r.uniform(0, w, n), r.uniform(0, h, n)])
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d1 = np.full((h, w), 1e9, np.float32)
    d2 = np.full((h, w), 1e9, np.float32)
    idx = np.zeros((h, w), np.int32)
    for dy in ((-h, 0, h) if raccord_y else (0,)):
        for dx in (-w, 0, w):
            for i, (px, py) in enumerate(pts):
                d = np.hypot((xx - px - dx), (yy - py - dy) * etire)
                plus_proche = d < d1
                d2 = np.where(plus_proche, d1, np.minimum(d2, d))
                idx = np.where(plus_proche, i, idx)
                d1 = np.where(plus_proche, d, d1)
    bord = (d2 - d1) / 2
    teinte = r.uniform(0.86, 1.12, n)
    chaud = r.uniform(-8, 8, n)
    arr = np.zeros((h, w, 3), np.float32) + hexa(base)
    arr *= teinte[idx][..., None]
    arr[..., 0] += chaud[idx]
    arr[..., 1] += chaud[idx] * 0.4
    arr *= (1 + bruit(h, w, 40, 40, graine + 3) * 0.04)[..., None]
    # bord des pierres un peu plus sombre, puis le mortier
    arr *= (1 - np.clip(1 - (bord - ep) / 10, 0, 1) * 0.14)[..., None]
    arr = melange(arr, hexa(mortier), np.clip(ep + 1 - bord, 0, 1))
    return arr


def terre_arr(h, w, graine, base=TERRE):
    """Terre battue : nuances lentes, sans grain."""
    arr = np.zeros((h, w, 3), np.float32) + hexa(base)
    arr *= (1 + bruit(h, w, 60, 60, graine)[..., None] * 0.06)
    t = np.clip((bruit(h, w, 26, 26, graine + 1) - 1.2) * 1.5, 0, 1) * 0.5
    return melange(arr, hexa(TERRE_FONCE), t)


def cailloux(c, graine, n, zone, couleurs=(ROCHE, ROCHE_CLAIR), taille=(5, 12)):
    r = np.random.default_rng(graine)
    x0, y0, x1, y1 = zone
    for _ in range(n):
        x, y = r.uniform(x0, x1), r.uniform(y0, y1)
        rx = r.uniform(*taille)
        ry = rx * r.uniform(0.55, 0.85)
        a = r.uniform(0, math.pi)
        c.ovale(x, y, rx + 2, ry + 2, TERRE_FONCE + (255,), a)
        c.ovale(x, y, rx, ry, couleurs[int(r.integers(len(couleurs)))] + (255,), a)


def fissure(c, pts, ep=4, coul=TERRE_FONCE):
    c.ligne(pts, coul + (255,), ep)


def zigzag(x0, y0, x1, y1, n, amp, graine):
    r = np.random.default_rng(graine)
    pts = []
    for i in range(n + 1):
        t = i / n
        dx, dy = (-(y1 - y0), x1 - x0)
        l = math.hypot(dx, dy) or 1
        o = r.uniform(-amp, amp) if 0 < i < n else 0
        pts.append((x0 + (x1 - x0) * t + dx / l * o, y0 + (y1 - y0) * t + dy / l * o))
    return pts


# ---------------------------------------------------------------------------
# Petits motifs réutilisés
# ---------------------------------------------------------------------------

def cheville(c, x, y, r=6):
    c.disque(x, y, r + 2, POUTRE_FONCE + (255,))
    c.disque(x, y, r, MIEL_FONCE + (255,))
    c.disque(x - 1, y - 1, r * 0.4, MIEL + (255,))


def clou(c, x, y, r=4):
    c.disque(x, y, r + 1.5, NOIR + (255,))
    c.disque(x, y, r, FER_CLAIR + (255,))


def poutre_h(c, y0, y1, x0=0, x1=None, chevilles=()):
    """Poutre horizontale : fil du bois, arêtes sombres."""
    x1 = c.w if x1 is None else x1
    c.rect(x0, y0, x1, y1, POUTRE_FONCE + (255,))
    c.rect(x0, y0 + 4, x1, y1 - 4, POUTRE + (255,))
    h = y1 - y0
    for k, f in enumerate((0.3, 0.62)):
        y = y0 + h * f
        c.rect(x0, y, x1, y + 2.5, POUTRE_CLAIR + (255,))
    for x in chevilles:
        cheville(c, x, (y0 + y1) / 2, min(7, h / 5))


def poteau(c, x0, x1, y0, y1):
    c.rect(x0, y0, x1, y1, POUTRE_FONCE + (255,))
    c.rect(x0 + 4, y0, x1 - 4, y1, POUTRE + (255,))
    w = x1 - x0
    for f in (0.3, 0.64):
        c.rect(x0 + w * f, y0, x0 + w * f + 2.5, y1, POUTRE_CLAIR + (255,))


def bras(c, a, b, ep=22):
    """Pièce de bois oblique (jambe de force) entre deux points."""
    c.ligne([a, b], POUTRE_FONCE + (255,), ep)
    c.ligne([a, b], POUTRE + (255,), ep - 8)


def lanterne(c, x, y, s=1.0, crochet=40):
    """Lanterne de mine suspendue : crochet, cage de fer, verre jaune chaud (couleur, pas éclairage)."""
    c.ligne([(x, y - crochet * s), (x, y - 26 * s)], FER + (255,), 4 * s)
    c.arc(x, y - 30 * s, 9 * s, 180, 360, FER + (255,), 4 * s)
    c.arrondi(x - 16 * s, y - 24 * s, x + 16 * s, y - 14 * s, 3 * s, FER + (255,))
    c.arrondi(x - 20 * s, y - 16 * s, x + 20 * s, y + 34 * s, 8 * s, FER + (255,))
    c.arrondi(x - 15 * s, y - 11 * s, x + 15 * s, y + 29 * s, 6 * s, LANTERNE + (255,))
    c.ovale(x, y + 10 * s, 7 * s, 11 * s, LANTERNE_PALE + (255,))
    c.rect(x - 2 * s, y - 11 * s, x + 2 * s, y + 29 * s, FER + (255,))
    c.arrondi(x - 22 * s, y + 30 * s, x + 22 * s, y + 40 * s, 3 * s, FER + (255,))


def pot(c, x, bas, kind, h=1.0, coul=TC):
    """Poterie en terre cuite posée sur une étagère."""
    fonce = tuple(int(v * 0.72) for v in coul)
    clair = tuple(min(255, int(v * 1.15)) for v in coul)
    if kind == "jarre":
        r = 34 * h
        c.ovale(x, bas - r, r + 3, r * 1.05 + 3, fonce + (255,))
        c.ovale(x, bas - r, r, r * 1.05, coul + (255,))
        c.rect(x - r * 0.45, bas - 2.2 * r - 8, x + r * 0.45, bas - 1.7 * r, fonce + (255,))
        c.rect(x - r * 0.4, bas - 2.2 * r - 5, x + r * 0.4, bas - 1.7 * r, coul + (255,))
        c.rect(x - r * 0.62, bas - 2.2 * r - 12, x + r * 0.62, bas - 2.2 * r - 2, fonce + (255,))
        c.rect(x - r * 0.9, bas - r * 1.15, x + r * 0.9, bas - r * 0.95, OCRE + (255,))
    elif kind == "cruche":
        r = 26 * h
        c.ovale(x, bas - r, r + 3, r + 3, fonce + (255,))
        c.ovale(x, bas - r, r, r, coul + (255,))
        c.rect(x - 9 * h, bas - 2 * r - 22 * h, x + 9 * h, bas - 1.6 * r, coul + (255,))
        c.arc(x + r * 0.9, bas - r * 1.3, 14 * h, 270, 90, fonce + (255,), 5 * h)
        c.rect(x - 12 * h, bas - 2 * r - 26 * h, x + 12 * h, bas - 2 * r - 18 * h, fonce + (255,))
        c.rect(x - r * 0.8, bas - r * 0.9, x + r * 0.8, bas - r * 0.75, CREME + (255,))
    else:  # bocal
        hh = 64 * h
        c.arrondi(x - 20, bas - hh, x + 20, bas, 8, (96, 74, 56, 255))
        c.arrondi(x - 17, bas - hh + 3, x + 17, bas - 3, 6, (224, 204, 170, 255))
        c.arrondi(x - 17, bas - hh * 0.55, x + 17, bas - 3, 6, coul + (255,))
        c.rect(x - 21, bas - hh - 8, x + 21, bas - hh + 4, ROUGE + (255,))
        c.rect(x - 19, bas - hh + 4, x + 19, bas - hh + 8, NOIR + (255,))


def cristal(c, x, y, h, l, a, coul):
    """Cristal de quartz : prisme pointu, une face claire et une face plus sombre (forme)."""
    ca, sa = math.cos(a), math.sin(a)
    def p(u, v):
        return (x + u * ca - v * sa, y + u * sa + v * ca)
    fonce = tuple(int(v * 0.8) for v in coul)
    clair = tuple(min(255, int(v * 1.08 + 12)) for v in coul)
    c.poly([p(-l / 2 - 3, 3), p(l / 2 + 3, 3), p(l / 2 + 3, -h * 0.72), p(0, -h - 5), p(-l / 2 - 3, -h * 0.72)], (110, 80, 60, 255))
    c.poly([p(-l / 2, 0), p(0, 0), p(0, -h), p(-l / 2, -h * 0.72)], clair + (255,))
    c.poly([p(0, 0), p(l / 2, 0), p(l / 2, -h * 0.72), p(0, -h)], fonce + (255,))


# ---------------------------------------------------------------------------
# Sols (512 × 512, 2 × 2 unités, raccordables dans les deux sens)
# ---------------------------------------------------------------------------

def sol_planches(graine):
    arr, c = planches(512, 512, MIEL, graine, joint=(112, 70, 36), clous=(104, 70, 44))
    img = vers_image(arr)
    img.alpha_composite(c.rendu())
    return img


def sol(variante):
    """A et B : plancher de bois miel ; B a quelques nœuds et une planche rapiécée."""
    img = sol_planches(10 + variante)
    if variante == 1:
        c = Calque(512, 512)
        for (x, y, rx) in [(120, 96, 13), (380, 290, 10), (230, 450, 11)]:
            c.ovale(x, y, rx + 4, rx * 0.6 + 3, MIEL_FONCE + (255,), 0)
            c.ovale(x, y, rx, rx * 0.6, POUTRE_CLAIR + (255,), 0)
            c.ovale(x, y, rx * 0.45, rx * 0.28, POUTRE + (255,), 0)
        # planche rapiécée : un morceau plus clair cloué
        c.rect(300, 132, 420, 188, JOINT + (255,))
        c.rect(303, 135, 417, 185, MIEL_CLAIR + (255,))
        for (x, y) in [(312, 146), (408, 146), (312, 174), (408, 174)]:
            c.disque(x, y, 3.5, (70, 52, 40, 255))
        img.alpha_composite(c.rendu())
    return img.convert("RGB")


def sol_tapis():
    """C : grand tapis rond tressé sur le plancher (pièce maîtresse, une fois par salle)."""
    img = sol_planches(12)
    c = Calque(512, 512, (False, False))
    cx = cy = 256
    anneaux = [(226, POUTRE_FONCE), (220, ROUGE), (192, OCRE), (166, TC), (140, ROUGE), (112, CREME), (88, OCRE), (62, ROUGE), (34, OCRE)]
    for rr, col in anneaux:
        c.disque(cx, cy, rr, col + (255,))
    # tresse : petits traits obliques le long de chaque anneau
    for (r_in, r_out, col) in [(194, 218, (132, 40, 30)), (142, 164, (124, 46, 32)), (64, 86, (124, 46, 32))]:
        rm = (r_in + r_out) / 2
        n = int(2 * math.pi * rm / 14)
        for k in range(n):
            a = k * 2 * math.pi / n
            p1 = (cx + (rm - 8) * math.cos(a), cy + (rm - 8) * math.sin(a))
            p2 = (cx + (rm + 8) * math.cos(a + 0.05), cy + (rm + 8) * math.sin(a + 0.05))
            c.ligne([p1, p2], col + (255,), 3.5)
    # étoile à huit branches au centre, rappel de la quête des étoiles
    pts = []
    for k in range(16):
        a = k * math.pi / 8 - math.pi / 2
        rr = 30 if k % 2 == 0 else 13
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    c.poly(pts, CREME + (255,))
    # franges
    for k in range(48):
        a = k * 2 * math.pi / 48
        c.ligne([(cx + 226 * math.cos(a), cy + 226 * math.sin(a)), (cx + 240 * math.cos(a), cy + 240 * math.sin(a))], CREME + (255,), 3)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def sol_plancher_casse():
    """D : plancher arraché au milieu, la terre battue apparaît dessous (passage de la maison à la mine)."""
    img = sol_planches(13)
    terre = vers_image(terre_arr(512, 512, 130))
    tc = Calque(512, 512, (False, False))
    cailloux(tc, 131, 14, (150, 170, 360, 340))
    fissure(tc, zigzag(200, 230, 320, 290, 6, 8, 132), 4)
    terre.alpha_composite(tc.rendu())
    trou = [(150, 140), (230, 128), (282, 150), (344, 142), (390, 196), (372, 262), (396, 330), (330, 380), (262, 362), (196, 388), (140, 330), (160, 268), (124, 210)]
    m = Image.new("L", (512, 512), 0)
    ImageDraw.Draw(m).polygon(trou, fill=255)
    m = m.resize((512 * SS, 512 * SS)).resize((512, 512), Image.LANCZOS)
    # bord du trou : bois cassé plus sombre, puis la terre
    bord = Calque(512, 512, (False, False))
    bord.poly([(x + (x - 256) * 0.06, y + (y - 256) * 0.06) for x, y in trou], MIEL_FONCE + (255,))
    bord.poly(trou, JOINT + (255,))
    img.alpha_composite(bord.rendu())
    m2 = Image.new("L", (512 * SS, 512 * SS), 0)
    ImageDraw.Draw(m2).polygon([((x + (256 - x) * 0.03) * SS, (y + (256 - y) * 0.03) * SS) for x, y in trou], fill=255)
    m2 = m2.resize((512, 512), Image.LANCZOS)
    img = Image.composite(terre, img, m2)
    # échardes de planches sur le bord
    e = Calque(512, 512, (False, False))
    for (x, y, l, a) in [(236, 132, 30, 1.9), (350, 150, 26, 2.4), (384, 330, 28, -2.6), (150, 330, 24, -0.7), (132, 210, 26, 0.2)]:
        e.poly([(x, y), (x + l * math.cos(a) - 5 * math.sin(a), y + l * math.sin(a) + 5 * math.cos(a)),
                (x + (l + 8) * math.cos(a), y + (l + 8) * math.sin(a))], MIEL + (255,))
    img.alpha_composite(e.rendu())
    return img.convert("RGB")


def sol_terre(graine=140, avec_cailloux=True):
    img = vers_image(terre_arr(512, 512, graine))
    if avec_cailloux:
        c = Calque(512, 512)
        cailloux(c, graine + 1, 22, (0, 0, 512, 512))
        fissure(c, zigzag(40, 300, 190, 360, 7, 9, graine + 2), 4)
        fissure(c, zigzag(330, 60, 460, 140, 6, 8, graine + 3), 3.5)
        img.alpha_composite(c.rendu())
    return img


def sol_rails():
    """E : terre battue et rails de mine. Les rails vont d'un bord à l'autre : posés en file, ils font une voie."""
    img = sol_terre(150, avec_cailloux=False)
    c = Calque(512, 512)
    cailloux(c, 151, 10, (0, 0, 512, 512))
    for k in range(8):
        y = 32 + k * 64
        c.rect(150, y - 14, 362, y + 14, POUTRE_FONCE + (255,))
        c.rect(153, y - 11, 359, y + 11, POUTRE + (255,))
        c.rect(153, y - 3, 359, y, POUTRE_CLAIR + (255,))
    for x in (192, 320):
        c.rect(x - 9, 0, x + 9, 512, NOIR + (255,))
        c.rect(x - 6, 0, x + 6, 512, FER + (255,))
        c.rect(x - 2, 0, x + 3, 512, FER_CLAIR + (255,))
        for k in range(8):
            y = 32 + k * 64
            clou(c, x - 16, y, 3)
            clou(c, x + 16, y, 3)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def sol_terre_unie():
    """F : terre battue et cailloux, le remplissage des galeries."""
    return sol_terre(160).convert("RGB")


# ---------------------------------------------------------------------------
# Murs hauts (512 × 768). Partie commune : poutre en haut, lambris sous une cimaise, plinthe.
# Les motifs restent entre 96 et 416 px (les piliers cachent les bords).
# ---------------------------------------------------------------------------

def lambris(c_img, W, y0, y1, graine):
    """Colle des planches verticales de lambris sur l'image entre y0 et y1."""
    arr, c = planches(y1 - y0, W, MIEL_FONCE, graine, larg=64, vertical=True, joints=False, teintes=0.06)
    im = vers_image(arr)
    im.alpha_composite(c.rendu())
    c_img.alpha_composite(im, (0, y0))


def mur_base(graine, matiere="roche"):
    W, H = 512, 768
    if matiere == "roche":
        arr = roche_arr(H, W, graine, 70, raccord_y=False)
    elif matiere == "crepi":
        arr = np.zeros((H, W, 3), np.float32) + hexa(CREPI)
        arr *= (1 + bruit(H, W, 50, 50, graine)[..., None] * 0.035)
    else:
        arr = roche_arr(H, W, graine, 70, base=ROCHE_FONCE, raccord_y=False)
    img = vers_image(arr)
    lambris(img, W, CIMAISE_BAS, H - PLINTHE, graine + 5)
    c = Calque(W, H, (True, False))
    poutre_h(c, 0, 72, chevilles=(64, 192, 320, 448))
    poutre_h(c, CIMAISE_HAUT, CIMAISE_BAS + 2)
    c.rect(0, H - PLINTHE, W, H, POUTRE_FONCE + (255,))
    c.rect(0, H - PLINTHE, W, H - PLINTHE + 3, JOINT + (255,))
    return img, c


def mur(variante):
    """A : enduit de terre claire dans un colombage (poteau et jambes de force) ; B : roche maçonnée."""
    if variante == 0:
        img, c = mur_base(200, "crepi")
        poteau(c, 234, 278, 72, CIMAISE_HAUT)
        bras(c, (240, 230), (120, 76), 30)
        bras(c, (272, 230), (392, 76), 30)
        for y in (150, 420):
            cheville(c, 256, y, 6)
        # petite étagère avec une lanterne éteinte de chaque côté du poteau ? non : un simple crochet à outils
        c.rect(150, 380, 190, 392, POUTRE_FONCE + (255,))
        c.rect(322, 380, 362, 392, POUTRE_FONCE + (255,))
        pot(c, 170, 380, "cruche", 0.8)
        pot(c, 342, 380, "bocal", 0.85, OCRE)
        img.alpha_composite(c.rendu())
        return img.convert("RGB")
    img, c = mur_base(210, "roche")
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_niche():
    """C : niche voûtée creusée dans la roche, deux étagères de poteries en terre cuite."""
    img, c = mur_base(220, "roche")
    x0, x1, haut, bas = 128, 384, 120, 530
    rayon = (x1 - x0) / 2
    def arche(ext):
        pts = [(256 + (rayon + ext) * math.cos(math.pi + math.pi * i / 40), haut + rayon + (rayon + ext) * math.sin(math.pi + math.pi * i / 40)) for i in range(41)]
        return [(x0 - ext, bas + ext)] + pts + [(x1 + ext, bas + ext)]
    c.poly(arche(14), MORTIER + (255,))
    c.poly(arche(8), ROCHE_FONCE + (255,))
    c.poly(arche(0), (76, 52, 38, 255))
    for (y, objets) in [(330, [("jarre", 186, 0.8, TC), ("cruche", 262, 0.9, TC_CLAIR), ("bocal", 330, 0.9, OCRE)]),
                        (520, [("bocal", 168, 0.8, ROUGE), ("jarre", 248, 1.0, TC), ("cruche", 332, 0.85, TC_FONCE)])]:
        for (kind, x, hh, col) in objets:
            pot(c, x, y, kind, hh, col)
        c.rect(x0 - 4, y, x1 + 4, y + 14, POUTRE_FONCE + (255,))
        c.rect(x0 - 2, y + 2, x1 + 2, y + 10, POUTRE + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_galerie():
    """D : entrée de galerie étayée, éboulée (on ne peut pas y passer), lanterne au linteau."""
    img, c = mur_base(230, "roche")
    ox0, ox1 = 150, 362
    # le trou de la galerie, jusqu'au sol (il coupe le lambris)
    c.poly([(ox0, 768 - PLINTHE), (ox0 + 6, 210), (ox1 - 6, 210), (ox1, 768 - PLINTHE)], (46, 32, 24, 255))
    # éboulis : tas de pierres qui bouche la galerie
    r = np.random.default_rng(231)
    for k in range(140):
        t = r.uniform(0, 1)
        x = ox0 + 10 + t * (ox1 - ox0 - 20)
        hmax = 420 * (1 - abs(t - 0.45) * 1.2)
        y = 768 - PLINTHE - r.uniform(10, max(20, hmax))
        rr = r.uniform(12, 26)
        a = r.uniform(0, math.pi)
        c.ovale(x, y, rr + 3, rr * 0.75 + 3, MORTIER + (255,), a)
        c.ovale(x, y, rr, rr * 0.75, (ROCHE, ROCHE_CLAIR, ROCHE_FONCE)[k % 3] + (255,), a)
    # étais : deux poteaux et un linteau
    poteau(c, ox0 - 34, ox0 + 4, 190, 768 - PLINTHE)
    poteau(c, ox1 - 4, ox1 + 34, 190, 768 - PLINTHE)
    poutre_h(c, 176, 222, ox0 - 50, ox1 + 50, chevilles=(ox0 - 15, ox1 + 15))
    lanterne(c, 256, 270, 1.0, crochet=48)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_filon():
    """E : roche traversée d'un filon de quartz, cristaux, et une pioche plantée."""
    img, c = mur_base(240, "roche")
    # filon : veine claire et fine, avec deux ramifications
    for (pts, ep) in [(zigzag(104, 150, 410, 500, 10, 14, 241), 14), (zigzag(220, 300, 330, 210, 5, 8, 242), 8), (zigzag(300, 380, 210, 470, 5, 8, 243), 7)]:
        c.ligne(pts, (176, 150, 124, 255), ep + 8)
        c.ligne(pts, QUARTZ + (255,), ep)
    # deux grappes de cristaux qui sortent du filon
    for (gx, gy) in [(196, 268), (330, 412)]:
        for (dx, h, l, a, col) in [(0, 96, 34, 0.0, QUARTZ), (-22, 70, 28, -0.45, AMBRE), (22, 74, 28, 0.42, AMBRE), (-38, 46, 22, -0.85, QUARTZ), (38, 50, 22, 0.8, QUARTZ)]:
            cristal(c, gx + dx, gy, h, l, a, col)
    # pioche plantée dans la roche, manche vers le bas à droite
    c.ligne([(268, 186), (372, 338)], POUTRE_FONCE + (255,), 20)
    c.ligne([(268, 186), (372, 338)], MIEL_FONCE + (255,), 12)
    c.ligne([(226, 214), (268, 184), (322, 172)], NOIR + (255,), 22)
    c.ligne([(230, 212), (268, 186), (318, 175)], FER_CLAIR + (255,), 12)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_fenetre():
    """F : fenêtre ronde de terrier, carreaux éclairés de l'intérieur (couleur), jardinière fleurie."""
    img, c = mur_base(250, "crepi")
    cx, cy, R = 256, 300, 118
    c.disque(cx, cy, R + 18, POUTRE_FONCE + (255,))
    c.disque(cx, cy, R + 12, POUTRE + (255,))
    for k in range(12):
        a = k * math.pi / 6
        cheville(c, cx + (R + 6) * math.cos(a), cy + (R + 6) * math.sin(a), 4)
    c.disque(cx, cy, R - 2, POUTRE_FONCE + (255,))
    c.disque(cx, cy, R - 8, (238, 190, 112, 255))
    c.disque(cx, cy + 14, R * 0.5, (250, 220, 150, 255))
    # rideaux rouges noués sur les côtés
    rd = Calque(512, 768, (False, False))
    rd.poly([(cx - R, cy - R), (cx - 76, cy - R), (cx - 92, cy + 10), (cx - 84, cy + R), (cx - R, cy + R)], ROUGE + (255,))
    rd.poly([(cx + R, cy - R), (cx + 76, cy - R), (cx + 92, cy + 10), (cx + 84, cy + R), (cx + R, cy + R)], ROUGE + (255,))
    for s in (-1, 1):
        rd.rect(cx + s * 96 - 10, cy + 4, cx + s * 96 + 10, cy + 16, OCRE + (255,))
    coller_masque(c, rd, masque_disque(512, 768, cx, cy, R - 8))
    # croisillons
    c.rect(cx - R + 6, cy - 5, cx + R - 6, cy + 5, POUTRE_FONCE + (255,))
    c.rect(cx - 5, cy - R + 6, cx + 5, cy + R - 6, POUTRE_FONCE + (255,))
    # jardinière en terre cuite
    jy = cy + R + 26
    c.rect(cx - 130, jy - 4, cx + 130, jy + 6, POUTRE_FONCE + (255,))
    for (x, col) in [(162, FLEUR), (200, OCRE), (238, FLEUR), (276, CREME), (314, FLEUR), (350, OCRE)]:
        for (dx, dy) in [(-13, -16), (12, -24), (0, -36)]:
            c.ovale(x + dx, jy + dy, 13, 6, FEUILLE + (255,), 0.6 * (1 if dx > 0 else -1))
        for k in range(5):
            a = k * 2 * math.pi / 5
            c.disque(x + 9 * math.cos(a), jy - 40 + 9 * math.sin(a), 8, col + (255,))
        c.disque(x, jy - 40, 5.5, OCRE + (255,) if col != OCRE else CREME + (255,))
    c.arrondi(cx - 118, jy + 2, cx + 118, jy + 46, 8, TC_FONCE + (255,))
    c.arrondi(cx - 113, jy + 6, cx + 113, jy + 42, 6, TC + (255,))
    c.rect(cx - 113, jy + 18, cx + 113, jy + 24, TC_CLAIR + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def masque_disque(W, H, x, y, r):
    m = Image.new("L", (W * SS, H * SS), 0)
    ImageDraw.Draw(m).ellipse([(x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS], fill=255)
    return m


# ---------------------------------------------------------------------------
# Murs bas (512 × 256). Base commune : poutre de chapeau (0-60), poteaux aux bords
# (0-24 et 488-512, un poteau entier de 48 px à chaque jonction), plinthe (236-256).
# Le chapeau finit à 196 px du sol, comme la cimaise des murs hauts.
# ---------------------------------------------------------------------------

def mur_bas_base(graine, remplissage="lambris"):
    W, H = 512, 256
    if remplissage == "lambris":
        arr, c0 = planches(H, W, MIEL_FONCE, graine, larg=64, vertical=True, joints=False, teintes=0.06)
        img = vers_image(arr)
        img.alpha_composite(c0.rendu())
    elif remplissage == "roche":
        img = vers_image(roche_arr(H, W, graine, 26, raccord_y=False))
    elif remplissage == "rondins":
        img = vers_image(np.zeros((H, W, 3), np.float32) + hexa(POUTRE))
    else:
        img = vers_image(np.zeros((H, W, 3), np.float32) + hexa(TC))
    c = Calque(W, H, (True, False))
    return img, c


def mur_bas_cadre(c):
    W, H = 512, 256
    poteau(c, -24, 24, 50, H)
    poteau(c, W - 24, W + 24, 50, H)
    c.rect(0, H - PLINTHE, W, H, POUTRE_FONCE + (255,))
    c.rect(0, H - PLINTHE, W, H - PLINTHE + 3, JOINT + (255,))
    poutre_h(c, 0, 60, chevilles=(64, 192, 320, 448))


def mur_bas():
    """A : lambris de bois sous la poutre de chapeau."""
    img, c = mur_bas_base(300)
    mur_bas_cadre(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_bas_carreaux():
    """B : panneau de carreaux de terre cuite entre les poteaux, frise de losanges ocre."""
    img, c = mur_bas_base(310)
    c.rect(24, 60, 488, 236, JOINT + (255,))
    r = np.random.default_rng(311)
    for i in range(5):
        for j in range(13):
            x0, y0 = 28 + j * 35.4, 64 + i * 34.4
            col = tuple(int(v * r.uniform(0.92, 1.06)) for v in TC)
            c.rect(x0 + 2, y0 + 2, x0 + 33.4, y0 + 32.4, col + (255,))
    for j in range(13):
        x = 28 + j * 35.4 + 17.7
        y = 64 + 2 * 34.4 + 17.2
        c.poly([(x, y - 11), (x + 11, y), (x, y + 11), (x - 11, y)], OCRE + (255,))
    mur_bas_cadre(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_bas_roche():
    """C : muret de pierres maçonnées entre les poteaux (côté galeries)."""
    img, c = mur_bas_base(320, "roche")
    mur_bas_cadre(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_bas_rondins():
    """D : rondins empilés (étayage de mine) et une lanterne accrochée au chapeau."""
    img, c = mur_bas_base(330, "rondins")
    r = np.random.default_rng(331)
    y = 60
    k = 0
    while y < 236:
        h = 44
        c.rect(0, y, 512, y + h, POUTRE_FONCE + (255,))
        c.rect(0, y + 4, 512, y + h - 4, (POUTRE, POUTRE_CLAIR, POUTRE)[k % 3] + (255,))
        c.rect(0, y + h * 0.35, 512, y + h * 0.35 + 3, MIEL_FONCE + (255,))
        # nœuds
        for _ in range(2):
            x = r.uniform(60, 450)
            c.ovale(x, y + h / 2, 12, 7, MIEL_FONCE + (255,))
            c.ovale(x, y + h / 2, 6, 3.5, POUTRE_FONCE + (255,))
        y += h
        k += 1
    lanterne(c, 256, 118, 0.9, crochet=58)
    mur_bas_cadre(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


# ---------------------------------------------------------------------------
# Pilier, marche, bord, barrières
# ---------------------------------------------------------------------------

def pilier():
    """Poteau de bois équarri, ferrures à la hauteur de la cimaise et de la poutre du haut, socle de pierre."""
    W, H = 128, 768
    arr, c0 = planches(H, W, POUTRE, 400, larg=128, vertical=True, joints=False, teintes=0.0)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, 6, H, POUTRE_FONCE + (255,))
    c.rect(W - 6, 0, W, H, POUTRE_FONCE + (255,))
    for f in (0.3, 0.64):
        c.rect(W * f, 0, W * f + 3, H, POUTRE_CLAIR + (255,))
    for (y0, y1) in [(20, 52), (CIMAISE_HAUT, CIMAISE_BAS + 2)]:
        c.rect(0, y0, W, y1, NOIR + (255,))
        c.rect(0, y0 + 3, W, y1 - 3, FER + (255,))
        for x in (24, 64, 104):
            clou(c, x, (y0 + y1) / 2, 4)
    socle = vers_image(roche_arr(96, W, 401, 5, raccord_y=False))
    img.alpha_composite(c.rendu())
    img.alpha_composite(socle, (0, H - 96))
    s = Calque(W, H, (True, False))
    s.rect(0, H - 100, W, H - 94, MORTIER + (255,))
    img.alpha_composite(s.rendu())
    return img.convert("RGB")


def pilier_etai():
    """Pilier B : étai de mine en rondin brut (écorce), cerclé de fer, corde enroulée."""
    W, H = 128, 768
    arr = np.zeros((H, W, 3), np.float32) + hexa(POUTRE)
    g = bruit(H, W, 60, 3, 410)
    arr *= (1 + np.clip(g, -2, 2)[..., None] * 0.09)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    r = np.random.default_rng(411)
    for k in range(6):
        x = 12 + k * 21 + r.uniform(-3, 3)
        for y0 in (r.uniform(-100, 100), r.uniform(380, 520)):
            c.ligne([(x, y0), (x + r.uniform(-4, 4), y0 + r.uniform(220, 360))], POUTRE_FONCE + (255,), 5)
    for (y0, y1) in [(20, 52), (CIMAISE_HAUT, CIMAISE_BAS + 2)]:
        c.rect(0, y0, W, y1, NOIR + (255,))
        c.rect(0, y0 + 3, W, y1 - 3, FER + (255,))
        for x in (24, 64, 104):
            clou(c, x, (y0 + y1) / 2, 4)
    # corde enroulée
    for k in range(6):
        y = 300 + k * 16
        c.ligne([(0, y), (W, y + 10)], (150, 118, 72, 255), 10)
        c.ligne([(0, y - 2), (W, y + 8)], (194, 160, 104, 255), 4)
    c.rect(0, H - 40, W, H, POUTRE_FONCE + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def marche():
    """Contremarche en planche, nez de marche plus clair, clous."""
    W, H = 512, 64
    arr, c0 = planches(H, W, MIEL_FONCE, 500, larg=64, joints=False, teintes=0.0)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 14, POUTRE + (255,))
    c.rect(0, 3, W, 9, MIEL + (255,))
    c.rect(0, 14, W, 17, JOINT + (255,))
    for k in range(8):
        clou(c, 32 + k * 64, 40, 3.5)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def marche_pierre():
    """Marche B : marche taillée dans la roche."""
    W, H = 512, 64
    img = vers_image(roche_arr(H, W, 510, 10, raccord_y=False, etire=1.4))
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 8, ROCHE_CLAIR + (255,))
    c.rect(0, 8, W, 11, MORTIER + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def bord():
    """Flanc d'estrade : grosse poutre chevillée sur un rang de pierres."""
    W, H = 512, 128
    img = vers_image(roche_arr(H, W, 600, 16, raccord_y=False))
    c = Calque(W, H, (True, False))
    poutre_h(c, 0, 56, chevilles=(64, 192, 320, 448))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def bord_planches():
    """Bord B : flanc en planches horizontales clouées."""
    W, H = 512, 128
    arr, c0 = planches(H, W, MIEL_FONCE, 610, larg=32, joints=True)
    img = vers_image(arr)
    img.alpha_composite(c0.rendu())
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 12, POUTRE + (255,))
    c.rect(0, 12, W, 15, JOINT + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def planche_clouee(c, a, b, ep=30, coul=POUTRE):
    c.ligne([a, b], NOIR + (255,), ep + 8)
    c.ligne([a, b], coul + (255,), ep)
    for (p, q) in [(a, b), (b, a)]:
        t = 0.08
        clou(c, p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t, 4)


def planche_rayee(c, x0, y0, x1, y1):
    """Planche horizontale peinte de bandes rouges et crème : elle ressort sur le plancher miel."""
    W, H = c.w, c.h
    c.rect(x0 - 4, y0 - 4, x1 + 4, y1 + 4, NOIR + (255,))
    b = Calque(W, H, (False, False))
    b.rect(x0, y0, x1, y1, CREME + (255,))
    h = y1 - y0
    x = x0 - h
    while x < x1:
        b.poly([(x, y1), (x + 24, y1), (x + 24 + h, y0), (x + h, y0)], ROUGE + (255,))
        x += 48
    coller_masque(c, b, masque_poly(W, H, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]))
    for x in (x0 + 14, x1 - 14):
        clou(c, x, (y0 + y1) / 2, 4)


def barriere():
    """Barrière de mine : deux étais, deux planches sombres en X, deux planches peintes de bandes
    rouges et crème (PNG transparent). Bois sombre et bandes claires : lisible sur le plancher miel."""
    W, H = 512, 256
    c = Calque(W, H, (False, False))
    planche_clouee(c, (46, 52), (466, 206), 34, POUTRE)
    planche_clouee(c, (46, 206), (466, 52), 34, POUTRE_CLAIR)
    planche_rayee(c, 24, 18, 488, 54)
    planche_rayee(c, 24, 200, 488, 236)
    for x0 in (0, W - 40):
        c.rect(x0 - 3, 0, x0 + 43, H, NOIR + (255,))
        poteau(c, x0, x0 + 40, 0, H)
        for y in (36, 128, 218):
            clou(c, x0 + 20, y, 4)
    # écriteau : éboulement
    c.arrondi(202, 94, 310, 162, 6, NOIR + (255,))
    c.arrondi(208, 100, 304, 156, 4, CREME + (255,))
    c.poly([(256, 106), (288, 150), (224, 150)], ROUGE + (255,))
    c.poly([(256, 117), (278, 146), (234, 146)], CREME + (255,))
    c.rect(253, 123, 259, 136, ROUGE + (255,))
    c.disque(256, 141, 3, ROUGE + (255,))
    return c.rendu()


def barriere_palissade():
    """B : palissade de rondins pointus liés par deux cordes (PNG transparent)."""
    W, H = 512, 256
    c = Calque(W, H, (False, False))
    r = np.random.default_rng(710)
    for k in range(8):
        x = 32 + k * 64
        top = 18 + r.uniform(0, 14)
        c.poly([(x - 28, H), (x - 28, top + 33), (x, top - 3), (x + 28, top + 33), (x + 28, H)], NOIR + (255,))
        c.poly([(x - 26, H), (x - 26, top + 34), (x, top), (x + 26, top + 34), (x + 26, H)], POUTRE_FONCE + (255,))
        c.poly([(x - 21, H), (x - 21, top + 36), (x, top + 8), (x + 21, top + 36), (x + 21, H)], (POUTRE, POUTRE_CLAIR)[k % 2] + (255,))
        c.rect(x - 6, top + 40, x - 3, H, POUTRE_FONCE + (255,))
        # pointe taillée : bois clair à vif, lisible sur le plancher comme sur la terre
        c.poly([(x - 21, top + 36), (x, top + 8), (x + 21, top + 36), (x + 21, top + 50), (x, top + 26), (x - 21, top + 50)], (232, 204, 150, 255))
    for y in (100, 196):
        c.ligne([(0, y), (W, y)], (120, 92, 56, 255), 12)
        c.ligne([(0, y - 2), (W, y - 2)], (194, 160, 104, 255), 5)
        for k in range(8):
            x = 32 + k * 64
            c.ligne([(x - 10, y - 9), (x + 10, y + 9)], (120, 92, 56, 255), 6)
    return c.rendu()


def barriere_treillis():
    """C : claie de branches tressées entre deux poteaux (PNG transparent)."""
    W, H = 512, 256
    c = Calque(W, H, (False, False))
    for k in range(7):
        x = 60 + k * 65
        c.rect(x - 7, 10, x + 7, H - 6, NOIR + (255,))
        c.rect(x - 4, 10, x + 4, H - 6, POUTRE_FONCE + (255,))
    for i in range(6):
        y = 34 + i * 36
        pts = [(28 + t * 456, y + 8 * math.sin((t * 456 + 28 - 60) / 65 * math.pi + i * math.pi)) for t in np.linspace(0, 1, 60)]
        c.ligne(pts, NOIR + (255,), 18)
        c.ligne(pts, (POUTRE, (226, 200, 146))[i % 2] + (255,), 11)
    for x0 in (0, W - 36):
        poteau(c, x0, x0 + 36, 0, H)
    return c.rendu()


VARIANTES = {
    "E2_Sol_C": sol_tapis, "E2_Sol_D": sol_plancher_casse, "E2_Sol_E": sol_rails, "E2_Sol_F": sol_terre_unie,
    "E2_Mur_C": mur_niche, "E2_Mur_D": mur_galerie, "E2_Mur_E": mur_filon, "E2_Mur_F": mur_fenetre,
    "E2_MurBas_B": mur_bas_carreaux, "E2_MurBas_C": mur_bas_roche, "E2_MurBas_D": mur_bas_rondins,
    "E2_Barriere_B": barriere_palissade, "E2_Barriere_C": barriere_treillis,
    "E2_Pilier_B": pilier_etai, "E2_Bord_B": bord_planches, "E2_Marche_B": marche_pierre,
}

if __name__ == "__main__":
    pieces = {
        "E2_Sol_A": lambda: sol(0), "E2_Sol_B": lambda: sol(1), "E2_Mur_A": lambda: mur(0), "E2_Mur_B": lambda: mur(1),
        "E2_MurBas_A": mur_bas, "E2_Pilier": pilier, "E2_Marche": marche, "E2_Bord": bord, "E2_Barriere": barriere,
    }
    pieces.update(VARIANTES)
    seul = sys.argv[2:]
    for nom, f in pieces.items():
        if seul and nom not in seul:
            continue
        im = f()
        im.save(os.path.join(OUT, nom + ".png"), optimize=True)
        print(nom, im.size, im.mode)
