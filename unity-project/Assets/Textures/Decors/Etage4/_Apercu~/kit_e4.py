"""Kit de décors de l'étage 4 : le temple céleste (marbre nacré, or, constellations).
Textures peintes à plat, raccordables, sans lumière marquée. 256 px par unité."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(4)
SS = 4  # suréchantillonnage pour des bords propres

# Palette commune à toutes les pièces
NACRE = (236, 230, 246)
LAV_CLAIR = (220, 211, 240)
LAV = (196, 182, 234)
LAV_MOY = (168, 150, 222)
LAV_FONCE = (122, 104, 182)
JOINT = (150, 134, 200)
BLEU = (188, 211, 242)
ROSE = (242, 184, 201)
OR = (226, 192, 102)
OR_CLAIR = (246, 226, 160)
OR_FONCE = (176, 140, 58)


def hexa(c):
    return np.array(c, dtype=np.float32)


def bruit(h, w, echelle, graine):
    """Bruit lisse et périodique (raccordable) par filtrage dans Fourier."""
    r = np.random.default_rng(graine).standard_normal((h, w))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    filtre = np.exp(-(fx ** 2 + fy ** 2) * (echelle ** 2) * 2)
    n = np.real(np.fft.ifft2(np.fft.fft2(r) * filtre))
    n = (n - n.mean()) / (n.std() + 1e-6)
    return n


def melange(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def fond_marbre(h, w, base, clair, graine, veines=True):
    """Marbre doux : nuances lentes et veines claires, sans grain."""
    img = np.zeros((h, w, 3), np.float32) + hexa(base)
    n1 = bruit(h, w, 60, graine)
    img = melange(img, hexa(clair), 0.5 + 0.25 * n1)
    if veines:
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        turb = bruit(h, w, 70, graine + 1) * 1.2 + bruit(h, w, 30, graine + 2) * 0.25
        phase = 2 * np.pi * (xx / w * 1 + yy / h * 1) + turb * 0.7
        v = np.abs(np.sin(phase))
        veine = np.clip(1 - v / 0.07, 0, 1) ** 1.2
        img = melange(img, hexa(NACRE) + 12, veine * 0.75)
    return img


def vers_image(arr):
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


class Calque:
    """Dessin vectoriel suréchantillonné, avec répétition sur les bords pour rester raccordable."""

    def __init__(self, w, h, raccord=(True, True)):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.rx, self.ry = raccord

    def _decal(self):
        xs = [-self.w, 0, self.w] if self.rx else [0]
        ys = [-self.h, 0, self.h] if self.ry else [0]
        return [(dx, dy) for dx in xs for dy in ys]

    def poly(self, pts, fill, outline=None, width=0):
        for dx, dy in self._decal():
            p = [((x + dx) * SS, (y + dy) * SS) for x, y in pts]
            self.d.polygon(p, fill=fill, outline=outline, width=width * SS if outline else 0)

    def ligne(self, pts, fill, width):
        for dx, dy in self._decal():
            p = [((x + dx) * SS, (y + dy) * SS) for x, y in pts]
            self.d.line(p, fill=fill, width=int(width * SS), joint="curve")

    def disque(self, x, y, r, fill):
        for dx, dy in self._decal():
            self.d.ellipse([(x + dx - r) * SS, (y + dy - r) * SS, (x + dx + r) * SS, (y + dy + r) * SS], fill=fill)

    def rect(self, x0, y0, x1, y1, fill):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], fill)

    def rendu(self):
        return self.img.resize((self.w, self.h), Image.LANCZOS)


def colle(fond_arr, calque):
    fond = vers_image(fond_arr).convert("RGBA")
    fond.alpha_composite(calque.rendu())
    return fond


def etoile(c, x, y, r, fill, branches=4, creux=0.38, rot=0):
    pts = []
    for i in range(branches * 2):
        a = rot + math.pi * i / branches - math.pi / 2
        rr = r if i % 2 == 0 else r * creux
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    c.poly(pts, fill)


def assombrir_bas(arr, depuis, force):
    """Léger assombrissement au pied (autorisé par la fiche), pas une ombre portée."""
    h = arr.shape[0]
    t = np.clip((np.arange(h) - depuis) / max(1, h - depuis), 0, 1) ** 1.5 * force
    return arr * (1 - t[:, None, None])


def joints_dalles(arr, n, couleur, ep):
    """Joints creusés entre n×n dalles : une ligne sombre et une lèvre claire, sans direction de lumière."""
    h, w = arr.shape[:2]
    pas = w // n
    c = Calque(w, h)
    for i in range(n):
        p = i * pas
        c.rect(p - ep, 0, p + ep, h, couleur + (255,))
        c.rect(0, p - ep, w, p + ep, couleur + (255,))
    for i in range(n):
        p = i * pas
        for q in (p - ep - 2, p + ep + 2):
            c.rect(q - 1, 0, q + 1, h, NACRE + (150,))
            c.rect(0, q - 1, w, q + 1, NACRE + (150,))
    return c


def sol(variante):
    W = 512
    arr = fond_marbre(W, W, LAV, LAV_CLAIR, 10 + variante)
    # chaque dalle de 256 px a sa nuance propre, pour casser la répétition
    for i in range(2):
        for j in range(2):
            k = rng.uniform(-6, 6)
            arr[i * 256:(i + 1) * 256, j * 256:(j + 1) * 256] += k
    img = vers_image(arr).convert("RGBA")
    c = joints_dalles(arr, 2, JOINT, 3)
    img.alpha_composite(c.rendu())
    d = Calque(W, W)
    if variante == 0:
                # A : une rosace d'or au centre de la case, de simples clous aux autres croisements
        x, y = 256, 256
        d.disque(x, y, 22, OR_FONCE + (255,))
        d.disque(x, y, 18, OR + (255,))
        etoile(d, x, y, 15, OR_CLAIR + (255,), 4, 0.35, math.pi / 4)
        d.disque(x, y, 4, OR_FONCE + (255,))
        for (x, y) in [(0, 0), (0, 256), (256, 0)]:
            d.disque(x, y, 8, OR_FONCE + (255,))
            d.disque(x, y, 5.5, OR + (255,))
    else:
        # B : constellation d'or incrustée à cheval sur les dalles
        for (x, y) in [(0, 0), (256, 256), (0, 256), (256, 0)]:
            d.disque(x, y, 10, OR_FONCE + (255,))
            d.disque(x, y, 7, OR + (255,))
        pts = [(70, 380), (150, 300), (230, 330), (330, 190), (420, 140), (380, 70)]
        d.ligne(pts, OR_FONCE + (255,), 6)
        d.ligne(pts, OR + (255,), 3.5)
        for k, (x, y) in enumerate(pts):
            r = 26 if k == 3 else 17
            d.disque(x, y, r * 0.55, OR_FONCE + (255,))
            etoile(d, x, y, r, OR_FONCE + (255,), 4, 0.42)
            etoile(d, x, y, r - 3, OR_CLAIR + (255,), 4, 0.4)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def pierres(arr, rangs, larg, decal_impair, couleur_joint, graine, y0=0):
    """Appareil de pierres de taille : rangs horizontaux, joints décalés un rang sur deux."""
    h, w = arr.shape[:2]
    r = np.random.default_rng(graine)
    c = Calque(w, h, (True, False))
    y = y0
    for i, hr in enumerate(rangs):
        off = decal_impair if i % 2 else 0
        x = off
        while x < w + off:
            arr[int(y):int(y + hr), :] += 0  # placeholder pour la lisibilité
            teinte = r.uniform(-7, 7)
            x0, x1 = int(x) % w, int(x + larg)
            ys = slice(int(y), int(y + hr))
            for xx in range(int(x), int(x + larg)):
                arr[ys, xx % w] += teinte
            c.rect(x - 2, y, x + 2, y + hr, couleur_joint + (255,))
            x += larg
        c.rect(0, y + hr - 2, w, y + hr + 2, couleur_joint + (255,))
        y += hr
    return c


def mur(vitrail=True):
    W, H = 512, 768
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, 21)
    # pierres de taille : 6 rangs de 96 entre la frise (haut) et le socle (bas)
    c_pierre = pierres(arr, [96] * 6, 256, 128, JOINT, 3, y0=96)
    # socle : bande plus sombre de 96 px
    arr[672:] = arr[672:] * 0.86 + hexa(LAV_MOY) * 0.14
    arr = assombrir_bas(arr, 600, 0.12)
    img = vers_image(arr).convert("RGBA")
    img.alpha_composite(c_pierre.rendu())
    d = Calque(W, H, (True, False))
    # frise du haut : bandeau lavande avec étoiles d'or
    d.rect(0, 0, W, 96, LAV_MOY + (255,))
    d.rect(0, 0, W, 10, OR_FONCE + (255,))
    d.rect(0, 84, W, 96, OR_FONCE + (255,))
    d.rect(0, 88, W, 93, OR + (255,))
    for k in range(4):
        x = 64 + k * 128
        etoile(d, x, 48, 26, OR_FONCE + (255,), 4, 0.36)
        etoile(d, x, 48, 22, OR + (255,), 4, 0.36)
        d.disque(x, 48, 5, OR_CLAIR + (255,))
        for s in (-1, 1):
            d.disque(x + s * 64, 48, 4, OR_CLAIR + (220,))
    # socle : moulure dorée
    d.rect(0, 664, W, 672, OR_FONCE + (255,))
    d.rect(0, 666, W, 670, OR + (255,))
    if not vitrail:
        img.alpha_composite(d.rendu())
        return img.convert("RGB")
    # vitrail en arche au centre : 200 de large, de y=170 à y=630
    cx, larg, haut_arc, bas = 256, 220, 190, 630
    rayon = larg / 2
    cy_arc = haut_arc + rayon
    def arche(dl, ext):
        pts = []
        for i in range(41):
            a = math.pi + math.pi * i / 40
            pts.append((cx + (rayon + ext) * math.cos(a), cy_arc + (rayon + ext) * math.sin(a)))
        return [(cx - rayon - ext, bas + ext)] + pts + [(cx + rayon + ext, bas + ext)]
    d.poly(arche(d, 18), NACRE + (255,))
    d.poly(arche(d, 12), OR_FONCE + (255,))
    d.poly(arche(d, 8), OR + (255,))
    d.poly(arche(d, 0), LAV_FONCE + (255,))
    # verres : bandes de couleur douce séparées par des plombs
    verres = [BLEU, LAV, ROSE, LAV_MOY, BLEU, ROSE]
    gl = Calque(W, H, (False, False))
    for i in range(6):
        y0 = cy_arc - rayon + i * 0
    # grille de panneaux
    cols = [cx - rayon, cx - rayon / 3, cx + rayon / 3, cx + rayon]
    lignes = [haut_arc, 300, 390, 480, 560, bas]
    k = 0
    for li in range(len(lignes) - 1):
        for ci in range(3):
            col = verres[(li * 2 + ci) % len(verres)]
            m = 5
            gl.rect(cols[ci] + m, lignes[li] + m, cols[ci + 1] - m, lignes[li + 1] - m, col + (255,))
    # masque de l'arche pour les verres
    masque = Image.new("L", (W * SS, H * SS), 0)
    md = ImageDraw.Draw(masque)
    md.polygon([(x * SS, y * SS) for x, y in arche(d, -5)], fill=255)
    vrender = gl.img.copy()
    vrender.putalpha(Image.composite(vrender.getchannel("A"), Image.new("L", masque.size, 0), masque))
    d.img.alpha_composite(vrender)
    # rosace dorée en haut de l'arche, et étoile du vitrail
    etoile(d, cx, cy_arc - 20, 52, OR_FONCE + (255,), 8, 0.45)
    etoile(d, cx, cy_arc - 20, 46, OR_CLAIR + (255,), 8, 0.45)
    d.disque(cx, cy_arc - 20, 14, OR + (255,))
    # rebord du vitrail
    d.rect(cx - rayon - 26, bas, cx + rayon + 26, bas + 18, OR_FONCE + (255,))
    d.rect(cx - rayon - 22, bas + 3, cx + rayon + 22, bas + 14, NACRE + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_bas():
    W, H = 512, 256
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, 31)
    c_pierre = pierres(arr, [80, 80], 256, 128, JOINT, 5, y0=48)
    arr[208:] = arr[208:] * 0.86 + hexa(LAV_MOY) * 0.14
    arr = assombrir_bas(arr, 180, 0.12)
    img = vers_image(arr).convert("RGBA")
    img.alpha_composite(c_pierre.rendu())
    d = Calque(W, H, (True, False))
    # couronnement : bandeau d'or et petites étoiles
    d.rect(0, 0, W, 48, LAV_MOY + (255,))
    d.rect(0, 40, W, 48, OR_FONCE + (255,))
    d.rect(0, 42, W, 46, OR + (255,))
    for k in range(8):
        x = 32 + k * 64
        etoile(d, x, 21, 14, OR + (255,), 4, 0.38)
    d.rect(0, 202, W, 208, OR_FONCE + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def pilier():
    W, H = 128, 768
    arr = fond_marbre(H, W, NACRE, LAV_CLAIR, 41, veines=False)
    # cannelures : bandes verticales douces (forme, pas lumière)
    x = np.arange(W)
    cannel = (np.cos((x - 4) / (W - 8) * 2 * np.pi * 5) * 0.5 + 0.5)
    arr = arr - cannel[None, :, None] * 16
    arr = assombrir_bas(arr, 620, 0.12)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (False, True))
    # chapiteau
    d.rect(0, 0, W, 70, LAV_MOY + (255,))
    d.rect(0, 62, W, 72, OR_FONCE + (255,))
    d.rect(0, 64, W, 69, OR + (255,))
    etoile(d, 64, 32, 24, OR_FONCE + (255,), 4, 0.36)
    etoile(d, 64, 32, 20, OR + (255,), 4, 0.36)
    d.disque(64, 32, 4, OR_CLAIR + (255,))
    # anneau doré à mi-hauteur
    d.rect(0, 380, W, 392, OR_FONCE + (255,))
    d.rect(0, 383, W, 389, OR + (255,))
    # base
    d.rect(0, 680, W, H, LAV_MOY + (255,))
    d.rect(0, 672, W, 682, OR_FONCE + (255,))
    d.rect(0, 674, W, 679, OR + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def marche():
    W, H = 512, 64
    arr = fond_marbre(H, W, LAV, LAV_CLAIR, 51)
    arr = assombrir_bas(arr, 30, 0.15)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 10, OR_FONCE + (255,))
    d.rect(0, 2, W, 7, OR + (255,))
    for k in range(4):
        etoile(d, 64 + k * 128, 36, 11, OR + (230,), 4, 0.38)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def bord():
    W, H = 512, 128
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, 61)
    arr = assombrir_bas(arr, 90, 0.12)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 14, OR_FONCE + (255,))
    d.rect(0, 3, W, 10, OR + (255,))
    d.rect(0, 114, W, H, LAV_MOY + (255,))
    # frise de constellation : étoiles reliées, se raccorde à droite et à gauche
    pts = [(0, 70), (64, 50), (128, 80), (192, 55), (256, 70), (320, 50), (384, 80), (448, 55), (512, 70)]
    d.ligne(pts, OR_FONCE + (255,), 4)
    d.ligne(pts, OR + (255,), 2)
    for k, (x, y) in enumerate(pts[:-1]):
        r = 16 if k % 2 == 0 else 11
        etoile(d, x, y, r, OR_FONCE + (255,), 4, 0.42)
        etoile(d, x, y, r - 3, OR_CLAIR + (255,), 4, 0.4)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def barriere():
    """Grille dorée ajourée (PNG transparent) : barreaux en rayons, étoile au centre."""
    W, H = 512, 256
    d = Calque(W, H, (False, False))
    def barre(x0, y0, x1, y1, ep):
        d.ligne([(x0, y0), (x1, y1)], OR_FONCE + (255,), ep + 6)
        d.ligne([(x0, y0), (x1, y1)], OR + (255,), ep)
    # cadre
    for (a, b) in [((8, 10), (504, 10)), ((8, 246), (504, 246)), ((10, 8), (10, 248)), ((502, 8), (502, 248))]:
        barre(*a, *b, 10)
    # barreaux verticaux, pointes en étoile en haut
    for k in range(1, 12):
        x = k * 512 / 12
        if abs(x - 256) < 50:
            continue
        barre(x, 14, x, 244, 7)
    # traverse
    barre(12, 190, 500, 190, 6)
    # étoile centrale et rayons
    cx, cy = 256, 112
    for k in range(8):
        a = k * math.pi / 4
        barre(cx + 40 * math.cos(a), cy + 40 * math.sin(a), cx + 96 * math.cos(a), cy + 96 * math.sin(a), 5)
    d.disque(cx, cy, 46, OR_FONCE + (255,))
    etoile(d, cx, cy, 70, OR_FONCE + (255,), 4, 0.34)
    etoile(d, cx, cy, 64, OR_CLAIR + (255,), 4, 0.34)
    d.disque(cx, cy, 18, OR + (255,))
    d.disque(cx, cy, 8, ROSE + (255,))
    # petites étoiles en tête des barreaux
    for k in range(1, 12):
        x = k * 512 / 12
        if abs(x - 256) < 50:
            continue
        etoile(d, x, 22, 13, OR_FONCE + (255,), 4, 0.4)
        etoile(d, x, 22, 10, OR_CLAIR + (255,), 4, 0.4)
    return d.rendu()


# ---------------------------------------------------------------------------
# Variantes : sols C à F, murs C à F
# ---------------------------------------------------------------------------
CIEL_HAUT = (150, 176, 236)
CIEL_BAS = (226, 220, 250)
NUAGE = (248, 246, 255)
CRISTAL = [((214, 206, 250), (176, 160, 236), (138, 118, 214)),   # lavande
           ((214, 232, 252), (170, 202, 242), (124, 160, 220)),   # bleu
           ((250, 222, 232), (238, 184, 204), (206, 140, 170))]   # rose


def ovale(c, x, y, rx, ry, fill, angle=0.0):
    pts = [(x + rx * math.cos(t) * math.cos(angle) - ry * math.sin(t) * math.sin(angle),
            y + rx * math.cos(t) * math.sin(angle) + ry * math.sin(t) * math.cos(angle))
           for t in np.linspace(0, 2 * math.pi, 28, endpoint=False)]
    c.poly(pts, fill)


def sol_base(graine, or_clous=True):
    W = 512
    arr = fond_marbre(W, W, LAV, LAV_CLAIR, graine)
    r = np.random.default_rng(graine)
    for i in range(2):
        for j in range(2):
            arr[i * 256:(i + 1) * 256, j * 256:(j + 1) * 256] += r.uniform(-6, 6)
    img = vers_image(arr).convert("RGBA")
    img.alpha_composite(joints_dalles(arr, 2, JOINT, 3).rendu())
    d = Calque(W, W)
    if or_clous:
        for (x, y) in [(0, 0), (0, 256), (256, 0), (256, 256)]:
            d.disque(x, y, 8, OR_FONCE + (255,))
            d.disque(x, y, 5.5, OR + (255,))
    return img, d


def nuage(c, x, y, l, fill):
    """Nuage plat : quelques bosses sur une base, sans ombre."""
    c.rect(x - l / 2, y - l * 0.08, x + l / 2, y + l * 0.12, fill)
    for k, (dx, r) in enumerate([(-0.32, 0.16), (-0.1, 0.24), (0.14, 0.2), (0.34, 0.13)]):
        c.disque(x + dx * l, y - r * l * 0.35, r * l, fill)
    ovale(c, x, y + l * 0.04, l * 0.5, l * 0.1, fill)


def scintille(c, x, y, r):
    etoile(c, x, y, r, (255, 250, 228, 255), 4, 0.3)


def cristal_dessus(c, x, y, r, teinte, rot=0.0):
    """Cristal vu de dessus : hexagone et facettes, pour les sols (peints à plat)."""
    clair, moyen, fonce = teinte
    def hexa_pts(rr, rot2=rot):
        return [(x + rr * math.cos(rot2 + k * math.pi / 3), y + rr * math.sin(rot2 + k * math.pi / 3)) for k in range(6)]
    c.poly(hexa_pts(r + 3), fonce + (255,))
    c.poly(hexa_pts(r), moyen + (255,))
    c.poly(hexa_pts(r * 0.55), clair + (255,))
    for k in range(0, 6, 2):
        a = rot + k * math.pi / 3
        c.ligne([(x + r * 0.55 * math.cos(a), y + r * 0.55 * math.sin(a)), (x + r * math.cos(a), y + r * math.sin(a))], fonce + (200,), 2)


def cristal_face(c, x, y, h, l, angle, teinte):
    """Cristal vu de face (pour les murs) : prisme pointu, une facette claire et une sombre.
    (x, y) est le pied ; angle 0 = vertical."""
    clair, moyen, fonce = teinte
    ux, uy = math.sin(angle), -math.cos(angle)  # axe du cristal
    px, py = -uy, ux                          # perpendiculaire
    pied_g = (x - px * l / 2, y - py * l / 2)
    pied_d = (x + px * l / 2, y + py * l / 2)
    epaule_g = (pied_g[0] + ux * h * 0.75, pied_g[1] + uy * h * 0.75)
    epaule_d = (pied_d[0] + ux * h * 0.75, pied_d[1] + uy * h * 0.75)
    pointe = (x + ux * h, y + uy * h)
    milieu_b = (x, y)
    milieu_h = (x + ux * h * 0.75, y + uy * h * 0.75)
    c.poly([pied_g, epaule_g, pointe, epaule_d, pied_d], fonce + (255,))
    c.poly([pied_g, epaule_g, pointe, milieu_h, milieu_b], clair + (255,))
    c.poly([milieu_b, milieu_h, pointe, epaule_d, pied_d], moyen + (255,))
    c.ligne([(x + px * l * 0.12 + ux * h * 0.12, y + py * l * 0.12 + uy * h * 0.12),
             (x + px * l * 0.12 + ux * h * 0.6, y + py * l * 0.12 + uy * h * 0.6)], (255, 255, 255, 150), 3)


def fissure(c, x0, y0, x1, y1, graine, ep=4, n=9):
    r = np.random.default_rng(graine)
    pts = [(x0, y0)]
    for k in range(1, n):
        t = k / n
        pts.append((x0 + (x1 - x0) * t + r.uniform(-14, 14), y0 + (y1 - y0) * t + r.uniform(-14, 14)))
    pts.append((x1, y1))
    c.ligne(pts, JOINT + (255,), ep + 3)
    c.ligne(pts, LAV_FONCE + (255,), ep)
    return pts


def sol_rosace():
    """C : grande étoile à 8 branches en marqueterie, pièce maîtresse au centre d'une salle."""
    img, d = sol_base(70)
    cx = cy = 256
    d.disque(cx, cy, 238, OR_FONCE + (255,))
    d.disque(cx, cy, 232, OR + (255,))
    d.disque(cx, cy, 224, LAV_MOY + (255,))
    d.disque(cx, cy, 210, LAV_CLAIR + (255,))
    for k in range(16):
        a = k * math.pi / 8
        d.disque(cx + 217 * math.cos(a), cy + 217 * math.sin(a), 5, OR_CLAIR + (255,))
    etoile(d, cx, cy, 206, OR_FONCE + (255,), 8, 0.5)
    etoile(d, cx, cy, 198, LAV_MOY + (255,), 8, 0.5, math.pi / 8 * 0)
    # branches bicolores : chaque branche a une moitié claire et une moitié or
    for k in range(8):
        a = k * math.pi / 4 - math.pi / 2
        a2 = a + math.pi / 8
        pointe = (cx + 196 * math.cos(a), cy + 196 * math.sin(a))
        creux = (cx + 98 * math.cos(a2), cy + 98 * math.sin(a2))
        d.poly([(cx, cy), pointe, creux], OR + (255,))
    etoile(d, cx, cy, 96, OR_FONCE + (255,), 8, 0.55, math.pi / 8)
    etoile(d, cx, cy, 90, NACRE + (255,), 8, 0.55, math.pi / 8)
    d.disque(cx, cy, 40, OR_FONCE + (255,))
    d.disque(cx, cy, 35, LAV + (255,))
    etoile(d, cx, cy, 30, OR_CLAIR + (255,), 4, 0.35)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def sol_verre():
    """Vitre dans le sol (retirée du kit à la demande de l'équipe, gardée ici pour mémoire)."""
    img, d = sol_base(71, or_clous=False)
    m = 44
    d.rect(m - 14, m - 14, 512 - m + 14, 512 - m + 14, OR_FONCE + (255,))
    d.rect(m - 9, m - 9, 512 - m + 9, 512 - m + 9, OR + (255,))
    v = Calque(512, 512, (False, False))
    for i in range(8):
        t = i / 7
        col = tuple(int(CIEL_HAUT[k] * (1 - t) + CIEL_BAS[k] * t) for k in range(3))
        v.rect(m, m + i * (512 - 2 * m) / 8, 512 - m, m + (i + 1) * (512 - 2 * m) / 8 + 1, col + (255,))
    nuage(v, 170, 330, 170, NUAGE + (235,))
    nuage(v, 360, 190, 130, NUAGE + (220,))
    nuage(v, 380, 420, 110, NUAGE + (200,))
    for (x, y, r) in [(110, 120, 9), (220, 90, 6), (300, 280, 7), (440, 330, 8), (150, 440, 6), (260, 200, 5)]:
        scintille(v, x, y, r)
    # reflets de la vitre : deux bandes claires obliques
    d.img.alpha_composite(v.img)
    # reflets sur un calque à part (ImageDraw remplace les pixels au lieu de les mélanger)
    ref = Calque(512, 512, (False, False))
    ref.poly([(m + 40, m), (m + 90, m), (m, m + 90), (m, m + 40)], (255, 255, 255, 70))
    ref.poly([(m + 120, m), (m + 140, m), (m, m + 140), (m, m + 120)], (255, 255, 255, 50))
    d.img.alpha_composite(ref.img)
    # croisillon doré qui tient la vitre
    d.rect(250, m, 262, 512 - m, OR_FONCE + (255,))
    d.rect(m, 250, 512 - m, 262, OR_FONCE + (255,))
    d.rect(253, m, 259, 512 - m, OR + (255,))
    d.rect(m, 253, 512 - m, 259, OR + (255,))
    d.disque(256, 256, 18, OR_FONCE + (255,))
    etoile(d, 256, 256, 16, OR_CLAIR + (255,), 4, 0.35)
    for (x, y) in [(0, 0), (0, 256), (256, 0)]:
        d.disque(x, y, 8, OR_FONCE + (255,))
        d.disque(x, y, 5.5, OR + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def sol_uni():
    """D : marbre seul, sans or, pour remplir calmement."""
    img, d = sol_base(72, or_clous=False)
    return img.convert("RGB")


def sol_fendu():
    """E : dalles fendues d'où sortent des cristaux (vus de dessus)."""
    img, d = sol_base(73)
    fissure(d, 40, 150, 200, 300, 1)
    fissure(d, 200, 300, 120, 470, 2, 3)
    fissure(d, 300, 60, 470, 200, 3)
    fissure(d, 380, 330, 500, 460, 4, 3)
    r = np.random.default_rng(9)
    for (x, y, n) in [(200, 300, 5), (430, 170, 4), (90, 470, 3)]:
        for k in range(n):
            a = k * 2 * math.pi / n + r.uniform(-0.3, 0.3)
            dist = 0 if k == 0 else r.uniform(18, 30)
            rr = 26 if k == 0 else r.uniform(12, 18)
            cristal_dessus(d, x + dist * math.cos(a), y + dist * math.sin(a), rr, CRISTAL[(k + n) % 3], r.uniform(0, 1))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_base(graine):
    """Le mur commun (pierres, frise d'étoiles, socle doré), sans motif central."""
    W, H = 512, 768
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, graine)
    c_pierre = pierres(arr, [96] * 6, 256, 128, JOINT, graine, y0=96)
    arr[672:] = arr[672:] * 0.86 + hexa(LAV_MOY) * 0.14
    arr = assombrir_bas(arr, 600, 0.12)
    img = vers_image(arr).convert("RGBA")
    img.alpha_composite(c_pierre.rendu())
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 96, LAV_MOY + (255,))
    d.rect(0, 0, W, 10, OR_FONCE + (255,))
    d.rect(0, 84, W, 96, OR_FONCE + (255,))
    d.rect(0, 88, W, 93, OR + (255,))
    for k in range(4):
        x = 64 + k * 128
        etoile(d, x, 48, 26, OR_FONCE + (255,), 4, 0.36)
        etoile(d, x, 48, 22, OR + (255,), 4, 0.36)
        d.disque(x, 48, 5, OR_CLAIR + (255,))
        for s in (-1, 1):
            d.disque(x + s * 64, 48, 4, OR_CLAIR + (220,))
    d.rect(0, 664, W, 672, OR_FONCE + (255,))
    d.rect(0, 666, W, 670, OR + (255,))
    return img, d


def arche_pts(cx, rayon, haut, bas, ext=0):
    cy = haut + rayon
    pts = [(cx + (rayon + ext) * math.cos(math.pi + math.pi * i / 40), cy + (rayon + ext) * math.sin(math.pi + math.pi * i / 40)) for i in range(41)]
    return [(cx - rayon - ext, bas + ext)] + pts + [(cx + rayon + ext, bas + ext)]


def cadre_arche(d, cx, rayon, haut, bas, fond):
    d.poly(arche_pts(cx, rayon, haut, bas, 18), NACRE + (255,))
    d.poly(arche_pts(cx, rayon, haut, bas, 12), OR_FONCE + (255,))
    d.poly(arche_pts(cx, rayon, haut, bas, 8), OR + (255,))
    d.poly(arche_pts(cx, rayon, haut, bas, 0), fond + (255,))


def masque_arche(W, H, cx, rayon, haut, bas, ext=0):
    m = Image.new("L", (W * SS, H * SS), 0)
    ImageDraw.Draw(m).polygon([(x * SS, y * SS) for x, y in arche_pts(cx, rayon, haut, bas, ext)], fill=255)
    return m


def coller_dans(d, calque, masque):
    im = calque.img.copy()
    im.putalpha(Image.composite(im.getchannel("A"), Image.new("L", masque.size, 0), masque))
    d.img.alpha_composite(im)


def mur_ciel():
    """C : grande baie ouverte sur le ciel, nuages et étoiles au loin, petite balustrade."""
    W, H = 512, 768
    img, d = mur_base(80)
    cx, rayon, haut, bas = 256, 126, 150, 640
    cadre_arche(d, cx, rayon, haut, bas, CIEL_HAUT)
    s = Calque(W, H, (False, False))
    for i in range(10):
        t = i / 9
        col = tuple(int(CIEL_HAUT[k] * (1 - t) + CIEL_BAS[k] * t) for k in range(3))
        y0 = haut + i * (bas - haut) / 10
        s.rect(cx - rayon, y0, cx + rayon, y0 + (bas - haut) / 10 + 1, col + (255,))
    for (x, y, r) in [(200, 240, 9), (300, 215, 11), (330, 310, 7), (215, 330, 6), (260, 270, 5), (170, 390, 6)]:
        scintille(s, x, y, r)
    nuage(s, 200, 480, 150, NUAGE + (255,))
    nuage(s, 330, 430, 120, NUAGE + (240,))
    nuage(s, 270, 560, 190, NUAGE + (255,))
    coller_dans(d, s, masque_arche(W, H, cx, rayon, haut, bas))
    # balustrade dorée en bas de la baie
    d.rect(cx - rayon, 560, cx + rayon, 570, OR_FONCE + (255,))
    for k in range(8):
        x = cx - rayon + 16 + k * (2 * rayon - 32) / 7
        d.rect(x - 5, 570, x + 5, bas, OR + (255,))
        d.disque(x, 600, 9, OR + (255,))
    d.rect(cx - rayon - 26, bas, cx + rayon + 26, bas + 18, OR_FONCE + (255,))
    d.rect(cx - rayon - 22, bas + 3, cx + rayon + 22, bas + 14, NACRE + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_niche():
    """D : niche en arc avec un amas de cristaux géants lumineux sur un socle."""
    W, H = 512, 768
    img, d = mur_base(81)
    cx, rayon, haut, bas = 256, 120, 170, 620
    cadre_arche(d, cx, rayon, haut, bas, LAV_FONCE)
    n = Calque(W, H, (False, False))
    # halo doux derrière les cristaux (couleur, pas ombre)
    for k, (rr, col) in enumerate([(200, LAV_MOY), (150, LAV), (100, LAV_CLAIR)]):
        n.disque(cx, 470, rr, col + (255,))
    for (x, y, h, l, a, t) in [(256, 560, 300, 74, 0.0, 0), (200, 565, 210, 56, -0.35, 1), (318, 565, 230, 58, 0.3, 2),
                               (170, 575, 110, 38, -0.55, 0), (342, 575, 125, 40, 0.55, 1), (236, 578, 120, 40, -0.1, 2)]:
        cristal_face(n, x, y, h, l, a, CRISTAL[t])
    # socle
    n.rect(cx - rayon, 568, cx + rayon, bas, LAV_MOY + (255,))
    n.rect(cx - rayon, 566, cx + rayon, 574, OR_FONCE + (255,))
    for k in range(5):
        scintille(n, [180, 330, 205, 300, 260][k], [300, 330, 420, 250, 230][k], [9, 7, 6, 8, 6][k])
    coller_dans(d, n, masque_arche(W, H, cx, rayon, haut, bas))
    d.rect(cx - rayon - 26, bas, cx + rayon + 26, bas + 18, OR_FONCE + (255,))
    d.rect(cx - rayon - 22, bas + 3, cx + rayon + 22, bas + 14, NACRE + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_fissure():
    """E : pierres fendues que des cristaux traversent."""
    W, H = 512, 768
    img, d = mur_base(82)
    fissure(d, 120, 96, 200, 380, 11, 5)
    fissure(d, 200, 380, 140, 600, 12, 4)
    fissure(d, 200, 380, 330, 470, 13, 3)
    fissure(d, 392, 200, 350, 330, 14, 3)
    for (x, y, h, l, a, t) in [(200, 390, 150, 50, -0.5, 0), (210, 395, 110, 40, 0.35, 1), (190, 400, 80, 30, -1.1, 2),
                               (350, 335, 80, 32, 0.4, 1), (342, 338, 56, 22, -0.2, 0),
                               (160, 610, 110, 40, -0.15, 2), (175, 612, 76, 28, 0.4, 0)]:
        cristal_face(d, x, y, h, l, a, CRISTAL[t])
    for (x, y, r) in [(250, 250, 7), (300, 420, 6), (130, 520, 6)]:
        scintille(d, x, y, r)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_medaillon():
    """F : bas-relief doré des trois étoiles volées."""
    W, H = 512, 768
    img, d = mur_base(83)
    cx, cy = 256, 380
    f = 150 / 178  # le médaillon reste entre les piliers (motifs entre 96 et 416 px)
    d.disque(cx, cy, 178 * f, NACRE + (255,))
    d.disque(cx, cy, 170 * f, OR_FONCE + (255,))
    d.disque(cx, cy, 162 * f, OR + (255,))
    d.disque(cx, cy, 140 * f, OR_FONCE + (255,))
    d.disque(cx, cy, 134 * f, LAV_MOY + (255,))
    for k in range(24):
        a = k * math.pi / 12
        etoile(d, cx + 151 * f * math.cos(a), cy + 151 * f * math.sin(a), 6, OR_CLAIR + (255,), 4, 0.4)
    for k in range(12):
        a = k * math.pi / 6 + math.pi / 12
        d.ligne([(cx + 34 * math.cos(a), cy + 34 * math.sin(a)), (cx + 105 * math.cos(a), cy + 105 * math.sin(a))], LAV_CLAIR + (255,), 3)
    trois = [(cx - 59, cy + 29, 29), (cx, cy - 39, 42), (cx + 59, cy + 29, 29)]
    d.ligne([(x, y) for x, y, _ in trois] + [trois[0][:2]], OR_FONCE + (255,), 7)
    d.ligne([(x, y) for x, y, _ in trois] + [trois[0][:2]], OR + (255,), 4)
    for x, y, r in trois:
        etoile(d, x, y, r + 5, OR_FONCE + (255,), 5, 0.45)
        etoile(d, x, y, r, OR_CLAIR + (255,), 5, 0.45)
        d.disque(x, y, r * 0.22, OR + (255,))
    for (x, y, rr) in [(122, 200, 13), (390, 200, 13), (124, 575, 10), (388, 575, 10)]:
        etoile(d, x, y, rr + 3, OR_FONCE + (255,), 4, 0.38)
        etoile(d, x, y, rr, OR_CLAIR + (255,), 4, 0.38)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


VARIANTES = {
    "E4_Sol_C": sol_rosace, "E4_Sol_D": sol_uni, "E4_Sol_E": sol_fendu,
    "E4_Mur_C": mur_ciel, "E4_Mur_D": mur_niche, "E4_Mur_E": mur_fissure, "E4_Mur_F": mur_medaillon,
}


# ---------------------------------------------------------------------------
# Variantes des petites pièces : murs bas, barrières, pilier, bord, marche.
# Les murs bas gardent le même couronnement (0-48) et le même socle (202-256)
# pour se raccorder entre eux, quelle que soit la variante voisine.
# ---------------------------------------------------------------------------


def mur_bas_base(graine=None, pierres_visibles=True):
    """Fond commun à TOUS les murs bas : même marbre et mêmes pierres que E4_MurBas_A.
    Les bords (x < 32 et x > 480) sont donc identiques d'une variante à l'autre, et les
    motifs restent à l'intérieur : deux murs bas différents se raccordent sans couture."""
    W, H = 512, 256
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, 31)
    c_pierre = pierres(arr, [80, 80], 256, 128, JOINT, 5, y0=48)
    arr[208:] = arr[208:] * 0.86 + hexa(LAV_MOY) * 0.14
    arr = assombrir_bas(arr, 180, 0.12)
    img = vers_image(arr).convert("RGBA")
    if c_pierre:
        img.alpha_composite(c_pierre.rendu())
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 48, LAV_MOY + (255,))
    d.rect(0, 40, W, 48, OR_FONCE + (255,))
    d.rect(0, 42, W, 46, OR + (255,))
    for k in range(8):
        etoile(d, 32 + k * 64, 21, 14, OR + (255,), 4, 0.38)
    d.rect(0, 202, W, 208, OR_FONCE + (255,))
    return img, d


def balustre(d, x, haut, bas, l, fill, contour):
    """Balustre vu de face : profil de vase symétrique."""
    h = bas - haut
    profil = [(0.5, 0), (0.5, 0.08), (0.28, 0.12), (0.22, 0.2), (0.42, 0.45), (0.46, 0.6), (0.3, 0.8),
              (0.24, 0.86), (0.5, 0.9), (0.5, 1.0)]
    for (coul, ext) in [(contour, 3), (fill, 0)]:
        g = [(x - (p * l + ext), haut + t * h) for p, t in profil]
        dr = [(x + (p * l + ext), haut + t * h) for p, t in reversed(profil)]
        d.poly(g + dr, coul + (255,))


def mur_bas_balustres():
    """B : balustrade sculptée dans le marbre (peinte à plat, le mur reste plein)."""
    img, d = mur_bas_base()
    # balustrade encadrée par deux pilastres, loin des bords : le mur voisin garde ses pierres
    x0, x1 = 40, 472
    d.rect(x0 - 4, 54, x1 + 4, 198, OR_FONCE + (255,))
    d.rect(x0, 58, x1, 194, LAV_FONCE + (255,))
    d.rect(x0, 58, x1, 72, NACRE + (255,))
    d.rect(x0, 72, x1, 76, LAV_MOY + (255,))
    d.rect(x0, 180, x1, 194, NACRE + (255,))
    for k in range(7):
        balustre(d, x0 + 54 + k * 54, 76, 180, 24, NACRE, LAV_MOY)
    for xp in (x0, x1 - 28):
        d.rect(xp, 58, xp + 28, 194, NACRE + (255,))
        d.rect(xp + 6, 64, xp + 22, 188, LAV_CLAIR + (255,))
        etoile(d, xp + 14, 126, 9, OR + (255,), 4, 0.38)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_bas_constellation():
    """C : bandeau lavande avec une constellation dorée qui court d'un mur bas à l'autre."""
    img, d = mur_bas_base()
    # cartouche à bouts arrondis, loin des bords : le mur voisin garde ses pierres
    for (ext, coul) in [(6, OR_FONCE), (0, LAV_MOY)]:
        d.rect(84 - ext, 82 - ext, 428 + ext, 170 + ext, coul + (255,))
        d.disque(84, 126, 44 + ext, coul + (255,))
        d.disque(428, 126, 44 + ext, coul + (255,))
    pts = [(70, 126), (140, 104), (210, 140), (256, 112), (302, 140), (372, 104), (442, 126)]
    d.ligne(pts, OR_FONCE + (255,), 5)
    d.ligne(pts, OR + (255,), 2.5)
    for k, (x, y) in enumerate(pts):
        r = 17 if k % 2 == 0 else 12
        etoile(d, x, y, r + 3, OR_FONCE + (255,), 4, 0.42)
        etoile(d, x, y, r, OR_CLAIR + (255,), 4, 0.4)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def mur_bas_cristaux():
    """D : pierres fendues, des cristaux percent le mur bas."""
    img, d = mur_bas_base()
    fissure(d, 140, 48, 200, 150, 21, 4, 6)
    fissure(d, 200, 150, 290, 200, 22, 3, 5)
    fissure(d, 410, 60, 380, 140, 23, 3, 5)
    for (x, y, h, l, a, t) in [(200, 160, 90, 36, -0.4, 0), (208, 162, 70, 28, 0.45, 1), (192, 168, 50, 22, -1.0, 2),
                               (382, 145, 60, 26, 0.35, 2), (374, 148, 44, 20, -0.4, 1)]:
        cristal_face(d, x, y, h, l, a, CRISTAL[t])
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def barriere_cristal():
    """B : herse de cristaux pendus sous une barre dorée (PNG transparent)."""
    W, H = 512, 256
    d = Calque(W, H, (False, False))
    r = np.random.default_rng(3)
    for k in range(11):
        x = 24 + k * 46.4
        h = 200 + r.uniform(-10, 20) if k % 2 == 0 else 170 + r.uniform(-10, 10)
        cristal_face(d, x, 30, h, 38, math.pi, CRISTAL[k % 3])
    d.rect(0, 6, W, 40, OR_FONCE + (255,))
    d.rect(4, 10, W - 4, 36, OR + (255,))
    for k in range(6):
        etoile(d, 43 + k * 85, 23, 12, OR_CLAIR + (255,), 4, 0.38)
    return d.rendu()


def barriere_lune():
    """C : grille dorée en arabesques, croissant de lune et étoiles (PNG transparent)."""
    W, H = 512, 256
    d = Calque(W, H, (False, False))
    def barre(pts, ep):
        d.ligne(pts, OR_FONCE + (255,), ep + 6)
        d.ligne(pts, OR + (255,), ep)
    for pts in [[(8, 10), (504, 10)], [(8, 246), (504, 246)], [(10, 8), (10, 248)], [(502, 8), (502, 248)]]:
        barre(pts, 10)
    for k in range(1, 8):
        x = k * 64
        if 3 <= k <= 5:
            continue
        barre([(x, 14), (x, 242)], 7)
        # volutes en S entre les barreaux
    for k in range(8):
        x0 = k * 64
        if 2 <= k <= 5:
            continue
        pts = [(x0 + 32 + 18 * math.sin(t * 2 * math.pi), 40 + t * 176) for t in np.linspace(0, 1, 30)]
        barre(pts, 4)
    # croissant de lune et étoiles au centre
    cx, cy = 256, 128
    lune = Calque(W, H, (False, False))
    lune.disque(cx, cy, 86, OR_FONCE + (255,))
    lune.disque(cx, cy, 80, OR_CLAIR + (255,))
    lune.disque(cx + 40, cy - 22, 74, (0, 0, 0, 0))
    d.ligne([(192, 14), (192, 242)], OR_FONCE + (255,), 13)
    d.ligne([(192, 14), (192, 242)], OR + (255,), 7)
    d.ligne([(320, 14), (320, 242)], OR_FONCE + (255,), 13)
    d.ligne([(320, 14), (320, 242)], OR + (255,), 7)
    # on « creuse » le croissant : le disque vide efface la partie intérieure
    li = lune.img
    d.img.alpha_composite(li)
    for (x, y, rr) in [(292, 92, 20), (318, 150, 13), (276, 186, 10)]:
        etoile(d, x, y, rr + 4, OR_FONCE + (255,), 4, 0.38)
        etoile(d, x, y, rr, OR_CLAIR + (255,), 4, 0.38)
    return d.rendu()


def pilier_torsade():
    """Pilier B : colonne nacrée entourée d'un ruban d'or en spirale."""
    W, H = 128, 768
    arr = fond_marbre(H, W, NACRE, LAV_CLAIR, 42, veines=False)
    arr = assombrir_bas(arr, 620, 0.12)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (True, False))
    # le ruban monte d'exactement un pas (96 px) sur la largeur d'une face : au bord droit,
    # il arrive à la hauteur où le ruban suivant part du bord gauche. Les faces voisines
    # et les piliers côte à côte se raccordent donc, même si une face est retournée.
    PAS = 96
    for y in range(-2 * PAS, H + 2 * PAS, PAS):
        d.poly([(0, y), (W, y - PAS), (W, y - PAS + 24), (0, y + 24)], OR_FONCE + (255,))
        d.poly([(0, y + 4), (W, y - PAS + 4), (W, y - PAS + 20), (0, y + 20)], OR + (255,))
    d.rect(0, 0, W, 70, LAV_MOY + (255,))
    d.rect(0, 62, W, 72, OR_FONCE + (255,))
    d.rect(0, 64, W, 69, OR + (255,))
    cristal_face(d, 64, 58, 50, 28, 0, CRISTAL[0])
    d.rect(0, 680, W, H, LAV_MOY + (255,))
    d.rect(0, 672, W, 682, OR_FONCE + (255,))
    d.rect(0, 674, W, 679, OR + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def bord_balustres():
    """Bord B : petite balustrade dorée peinte sur le flanc de la plateforme."""
    W, H = 512, 128
    arr = fond_marbre(H, W, LAV_CLAIR, NACRE, 62)
    arr = assombrir_bas(arr, 90, 0.12)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 14, OR_FONCE + (255,))
    d.rect(0, 3, W, 10, OR + (255,))
    d.rect(0, 22, W, 106, LAV + (255,))
    for k in range(16):
        balustre(d, 16 + k * 32, 26, 104, 11, OR, OR_FONCE)
    d.rect(0, 114, W, H, LAV_MOY + (255,))
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


def marche_cristaux():
    """Marche B : nez doré et petits cristaux incrustés."""
    W, H = 512, 64
    arr = fond_marbre(H, W, LAV, LAV_CLAIR, 52)
    arr = assombrir_bas(arr, 30, 0.15)
    img = vers_image(arr).convert("RGBA")
    d = Calque(W, H, (True, False))
    d.rect(0, 0, W, 10, OR_FONCE + (255,))
    d.rect(0, 2, W, 7, OR + (255,))
    for k in range(8):
        cristal_dessus(d, 32 + k * 64, 36, 11, CRISTAL[k % 3], 0.3 * k)
    img.alpha_composite(d.rendu())
    return img.convert("RGB")


VARIANTES.update({
    "E4_MurBas_B": mur_bas_balustres, "E4_MurBas_C": mur_bas_constellation, "E4_MurBas_D": mur_bas_cristaux,
    "E4_Barriere_B": barriere_cristal, "E4_Barriere_C": barriere_lune,
    "E4_Pilier_B": pilier_torsade, "E4_Bord_B": bord_balustres, "E4_Marche_B": marche_cristaux,
})


pieces = {
    "E4_Sol_A": sol(0), "E4_Sol_B": sol(1), "E4_Mur_A": mur(), "E4_Mur_B": mur(False), "E4_MurBas_A": mur_bas(),
    "E4_Pilier": pilier(), "E4_Marche": marche(), "E4_Bord": bord(), "E4_Barriere": barriere(),
}
pieces.update({nom: f() for nom, f in VARIANTES.items()})
for nom, im in pieces.items():
    im.save(os.path.join(OUT, nom + ".png"), optimize=True)
    print(nom, im.size, im.mode)
