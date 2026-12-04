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


pieces = {
    "E4_Sol_A": sol(0), "E4_Sol_B": sol(1), "E4_Mur_A": mur(), "E4_Mur_B": mur(False), "E4_MurBas_A": mur_bas(),
    "E4_Pilier": pilier(), "E4_Marche": marche(), "E4_Bord": bord(), "E4_Barriere": barriere(),
}
for nom, im in pieces.items():
    im.save(os.path.join(OUT, nom + ".png"), optimize=True)
    print(nom, im.size, im.mode)
