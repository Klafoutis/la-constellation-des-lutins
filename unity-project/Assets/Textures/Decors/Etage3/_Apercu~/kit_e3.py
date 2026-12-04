"""Kit de décors de l'étage 3 : la machinerie (tôles rivetées, cuivre, cuves vertes, lianes).
Textures peintes à plat, raccordables, sans lumière marquée. 256 px par unité."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
SS = 4

ACIER = (112, 122, 128)
ACIER_CLAIR = (142, 152, 158)
ACIER_FONCE = (78, 86, 92)
JOINT = (44, 50, 56)
CUIVRE = (176, 106, 59)
CUIVRE_CLAIR = (214, 146, 92)
CUIVRE_FONCE = (118, 64, 34)
BLEU_VERT = (93, 125, 132)
LUEUR = (139, 224, 106)
LUEUR_PALE = (206, 250, 182)
VITRE_FONCE = (52, 96, 62)
LIANE = (58, 98, 48)
FEUILLE = (92, 150, 72)
FEUILLE_CLAIR = (128, 182, 96)
JAUNE = (222, 178, 46)
NOIR = (38, 40, 44)
ROUILLE = (140, 86, 52)
# hauteurs communes des tuyaux sur les murs hauts et les piliers (px sur 768)
# TUYAU_BAS = même hauteur que le tuyau du mur bas (120 px sur 256, soit 0,53 unité du sol)
TUYAU_HAUT, TUYAU_BAS = 150, 768 - (256 - 120)


def hexa(c):
    return np.array(c, dtype=np.float32)


def bruit(h, w, echelle, graine):
    r = np.random.default_rng(graine).standard_normal((h, w))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    n = np.real(np.fft.ifft2(np.fft.fft2(r) * np.exp(-(fx ** 2 + fy ** 2) * echelle ** 2 * 2)))
    return (n - n.mean()) / (n.std() + 1e-6)


def melange(a, b, t):
    return a * (1 - np.clip(t, 0, 1)[..., None]) + b * np.clip(t, 0, 1)[..., None]


def fond_metal(h, w, base, graine, rouille=0.0):
    """Métal peint : nuances lentes, quelques taches de rouille douces, pas de grain."""
    img = np.zeros((h, w, 3), np.float32) + hexa(base)
    img += bruit(h, w, 50, graine)[..., None] * 5
    if rouille:
        t = np.clip((bruit(h, w, 28, graine + 7) - 1.6) * 1.4, 0, 1) * rouille * 0.7
        img = melange(img, hexa(ROUILLE), t)
    return img


def vers_image(arr):
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")


def assombrir_bas(arr, depuis, force):
    h = arr.shape[0]
    t = np.clip((np.arange(h) - depuis) / max(1, h - depuis), 0, 1) ** 1.5 * force
    return arr * (1 - t[:, None, None])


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
               for t in np.linspace(0, 2 * math.pi, 24, endpoint=False)]
        self.poly(pts, fill)

    def rect(self, x0, y0, x1, y1, fill):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], fill)

    def arrondi(self, x0, y0, x1, y1, r, fill):
        for dx, dy in self._decal():
            self.d.rounded_rectangle([(x0 + dx) * SS, (y0 + dy) * SS, (x1 + dx) * SS, (y1 + dy) * SS], radius=r * SS, fill=fill)

    def rendu(self):
        return self.img.resize((self.w, self.h), Image.LANCZOS)


def rivet(c, x, y, r=5):
    c.disque(x, y, r + 1.5, JOINT + (255,))
    c.disque(x, y, r, ACIER_CLAIR + (255,))
    c.disque(x, y, r * 0.45, (170, 180, 186, 255))


def tuyau_h(c, y, ep, x0=0, x1=None, brides=()):
    """Tuyau de cuivre horizontal : bande claire au centre, bords sombres (forme, pas lumière)."""
    x1 = c.w if x1 is None else x1
    c.rect(x0, y - ep / 2 - 2, x1, y + ep / 2 + 2, CUIVRE_FONCE + (255,))
    c.rect(x0, y - ep / 2, x1, y + ep / 2, CUIVRE + (255,))
    c.rect(x0, y - ep * 0.18, x1, y + ep * 0.12, CUIVRE_CLAIR + (255,))
    for bx in brides:
        c.rect(bx - 7, y - ep / 2 - 7, bx + 7, y + ep / 2 + 7, CUIVRE_FONCE + (255,))
        c.rect(bx - 4, y - ep / 2 - 5, bx + 4, y + ep / 2 + 5, CUIVRE + (255,))


def tuyau_v(c, x, ep, y0, y1, brides=()):
    c.rect(x - ep / 2 - 2, y0, x + ep / 2 + 2, y1, CUIVRE_FONCE + (255,))
    c.rect(x - ep / 2, y0, x + ep / 2, y1, CUIVRE + (255,))
    c.rect(x - ep * 0.18, y0, x + ep * 0.12, y1, CUIVRE_CLAIR + (255,))
    for by in brides:
        c.rect(x - ep / 2 - 7, by - 7, x + ep / 2 + 7, by + 7, CUIVRE_FONCE + (255,))
        c.rect(x - ep / 2 - 5, by - 4, x + ep / 2 + 5, by + 4, CUIVRE + (255,))


def danger(c, x0, y0, x1, y1, pas=32):
    """Bande jaune et noire, raccordable si la largeur est un multiple du pas."""
    c.rect(x0, y0, x1, y1, NOIR + (255,))
    h = y1 - y0
    x = x0 - h
    while x < x1:
        c.poly([(x, y1), (x + pas / 2, y1), (x + pas / 2 + h, y0), (x + h, y0)], JAUNE + (255,))
        x += pas


def liane(c, pts, ep, graine, feuilles=True):
    """Liane qui pend : tige sinueuse et feuilles simples, lisibles de loin."""
    r = np.random.default_rng(graine)
    c.ligne(pts, (36, 66, 32, 255), ep + 4)
    c.ligne(pts, LIANE + (255,), ep)
    if feuilles:
        for i in range(1, len(pts) - 1, 2):
            x, y = pts[i]
            s = 1 if i % 4 == 1 else -1
            a = s * r.uniform(0.5, 0.9)
            c.ovale(x + s * 14, y, 15, 8, (52, 92, 44, 255), a)
            c.ovale(x + s * 14, y, 12, 6, FEUILLE + (255,), a)
            c.ovale(x + s * 12, y - 1, 5, 2.5, FEUILLE_CLAIR + (255,), a)


def courbe(x0, y0, x1, y1, amp, n=16, phase=0.0):
    return [(x0 + (x1 - x0) * t + amp * math.sin(t * 2 * math.pi * 1.3 + phase), y0 + (y1 - y0) * t) for t in np.linspace(0, 1, n)]


def plaques(arr_img, W, H, colonnes, rangs, y0=0, x_decal=0, rivets=True, raccord=(True, False)):
    """Joints et rivets d'un mur de tôles."""
    c = Calque(W, H, raccord)
    ys = [y0]
    for r in rangs:
        ys.append(ys[-1] + r)
    for i in range(len(rangs)):
        off = x_decal if i % 2 else 0
        for k in range(colonnes):
            x = off + k * W / colonnes
            c.rect(x - 2.5, ys[i], x + 2.5, ys[i + 1], JOINT + (255,))
            if rivets:
                for xx in (x + 14, x + W / colonnes - 14):
                    for yy in (ys[i] + 14, ys[i + 1] - 14):
                        rivet(c, xx, yy)
        c.rect(0, ys[i + 1] - 2.5, W, ys[i + 1] + 2.5, JOINT + (255,))
    c.rect(0, ys[0] - 2.5, W, ys[0] + 2.5, JOINT + (255,))
    arr_img.alpha_composite(c.rendu())


def stries(c, x0, y0, x1, y1, pas=32):
    """Tôle larmée : petits reliefs en chevrons alternés, lisibles de loin."""
    j = 0
    y = y0 + pas / 2
    while y < y1:
        x = x0 + pas / 2 + (pas / 2 if j % 2 else 0)
        while x < x1:
            s = 1 if (int((x - x0) // (pas / 2)) + j) % 2 else -1
            c.ligne([(x - 7, y + 4 * s), (x + 7, y - 4 * s)], ACIER_FONCE + (255,), 6)
            c.ligne([(x - 6, y + 3.5 * s - 1), (x + 6, y - 3.5 * s - 1)], ACIER_CLAIR + (255,), 3)
            x += pas
        y += pas / 2
        j += 1


def sol(variante):
    W = 512
    arr = fond_metal(W, W, ACIER, 100 + variante, rouille=0.5)
    for i in range(2):
        for j in range(2):
            arr[i * 256:(i + 1) * 256, j * 256:(j + 1) * 256] += (i * 2 + j - 1.5) * 3
    img = vers_image(arr)
    c = Calque(W, W)
    if variante == 0:
        for (x0, y0) in [(0, 0), (256, 0), (0, 256), (256, 256)]:
            stries(c, x0 + 22, y0 + 22, x0 + 234, y0 + 234)
    else:
        # caillebotis central : fentes sombres, sans lueur (ne doit pas passer pour un piège)
        for (x0, y0) in [(0, 0), (256, 0), (0, 256)]:
            stries(c, x0 + 22, y0 + 22, x0 + 234, y0 + 234)
        gx0, gy0 = 256 + 26, 256 + 26
        c.rect(gx0 - 6, gy0 - 6, gx0 + 210, gy0 + 210, ACIER_FONCE + (255,))
        c.rect(gx0, gy0, gx0 + 204, gy0 + 204, (30, 34, 38, 255))
        for k in range(9):
            x = gx0 + 6 + k * 24
            c.rect(x, gy0, x + 10, gy0 + 204, ACIER + (255,))
        c.rect(gx0, gy0 + 96, gx0 + 204, gy0 + 108, ACIER + (255,))
        # mousse qui sort des joints
        for (x, y, rx) in [(250, 120, 22), (256, 380, 18), (120, 256, 26), (500, 250, 16)]:
            c.ovale(x, y, rx, 7, LIANE + (255,), 0.2)
            c.ovale(x + 3, y - 1, rx * 0.6, 4, FEUILLE + (255,), 0.2)
    img.alpha_composite(c.rendu())
    j = Calque(W, W)
    for p in (0, 256):
        j.rect(p - 3, 0, p + 3, W, JOINT + (255,))
        j.rect(0, p - 3, W, p + 3, JOINT + (255,))
    for x in (0, 256):
        for y in (0, 256):
            for dx, dy in [(12, 12), (244, 12), (12, 244), (244, 244)]:
                rivet(j, x + dx, y + dy, 5)
    img.alpha_composite(j.rendu())
    return img.convert("RGB")


def mur(variante):
    W, H = 512, 768
    arr = fond_metal(H, W, ACIER, 200 + variante, rouille=0.6)
    arr[:64] = arr[:64] * 0.8 + hexa(BLEU_VERT) * 0.2
    arr = assombrir_bas(arr, 560, 0.15)
    img = vers_image(arr)
    plaques(img, W, H, 2, [160, 160, 160, 160], y0=64, x_decal=128)
    c = Calque(W, H, (True, False))
    # haut : grille d'aération
    c.rect(0, 0, W, 64, ACIER_FONCE + (255,))
    for k in range(16):
        x = 8 + k * 32
        c.arrondi(x, 14, x + 18, 50, 6, NOIR + (255,))
    c.rect(0, 58, W, 66, JOINT + (255,))
    # bas : socle
    c.rect(0, 704, W, H, ACIER_FONCE + (255,))
    c.rect(0, 718, W, 724, JOINT + (255,))
    c.rect(0, 700, W, 706, JOINT + (255,))
    if variante == 0:
        # deux tuyaux de cuivre, un coude qui descend, un manomètre
        tuyau_h(c, TUYAU_HAUT, 34, brides=(96, 416))
        tuyau_h(c, TUYAU_BAS, 22, brides=(64, 448))
        tuyau_v(c, 352, 22, TUYAU_HAUT, TUYAU_BAS, brides=(330,))
        c.disque(170, 360, 46, JOINT + (255,))
        c.disque(170, 360, 40, CUIVRE_FONCE + (255,))
        c.disque(170, 360, 33, (226, 222, 206, 255))
        for a in np.linspace(math.pi * 0.8, math.pi * 2.2, 7):
            c.ligne([(170 + 25 * math.cos(a), 360 + 25 * math.sin(a)), (170 + 31 * math.cos(a), 360 + 31 * math.sin(a))], NOIR + (255,), 3)
        c.ligne([(170, 360), (170 + 24 * math.cos(-0.5), 360 + 24 * math.sin(-0.5))], (200, 40, 40, 255), 4)
        c.disque(170, 360, 5, NOIR + (255,))
        tuyau_v(c, 170, 14, TUYAU_HAUT, 314)
        img.alpha_composite(c.rendu())
        l = Calque(W, H, (True, False))
        liane(l, courbe(470, 66, 450, 420, 16, phase=0.5), 9, 3)
        img.alpha_composite(l.rendu())
    else:
        # cuve verte lumineuse au centre, lianes qui l'enlacent
        # mêmes hauteurs de tuyaux que le mur A, pour qu'ils se raccordent d'un mur à l'autre
        tuyau_h(c, TUYAU_HAUT, 34, brides=(96, 416))
        tuyau_h(c, TUYAU_BAS, 22, brides=(64, 448))
        cx, top, bas, lg = 256, 214, 504, 220
        # la cuve est alimentée par le tuyau du haut et se vide dans celui du bas
        tuyau_v(c, cx, 22, TUYAU_HAUT, top - 10, brides=(top - 24,))
        tuyau_v(c, cx, 18, bas + 10, TUYAU_BAS)
        c.arrondi(cx - lg / 2 - 16, top - 16, cx + lg / 2 + 16, bas + 16, 40, JOINT + (255,))
        c.arrondi(cx - lg / 2 - 10, top - 10, cx + lg / 2 + 10, bas + 10, 36, CUIVRE_FONCE + (255,))
        c.arrondi(cx - lg / 2 - 4, top - 4, cx + lg / 2 + 4, bas + 4, 32, CUIVRE + (255,))
        c.arrondi(cx - lg / 2 + 6, top + 6, cx + lg / 2 - 6, bas - 6, 26, VITRE_FONCE + (255,))
        c.arrondi(cx - lg / 2 + 22, top + 40, cx + lg / 2 - 22, bas - 22, 20, (96, 178, 84, 255))
        c.arrondi(cx - lg / 2 + 44, top + 70, cx + lg / 2 - 44, bas - 50, 16, LUEUR + (255,))
        # liquide : niveau et bulles
        c.rect(cx - lg / 2 + 22, top + 40, cx + lg / 2 - 22, top + 56, (70, 140, 70, 255))
        r = np.random.default_rng(7)
        for _ in range(12):
            c.disque(cx + r.uniform(-70, 70), r.uniform(top + 90, bas - 40), r.uniform(5, 12), LUEUR_PALE + (255,))
        # cerclages
        for y in (top + 95, bas - 95):
            c.rect(cx - lg / 2 - 10, y - 7, cx + lg / 2 + 10, y + 7, CUIVRE_FONCE + (255,))
            rivet(c, cx - lg / 2 - 2, y, 4)
            rivet(c, cx + lg / 2 + 2, y, 4)
        img.alpha_composite(c.rendu())
        l = Calque(W, H, (True, False))
        liane(l, courbe(40, 66, 70, 600, 22), 10, 5)
        liane(l, courbe(130, 66, 200, 420, 30, phase=2.0), 8, 6)
        liane(l, courbe(400, 66, 330, 300, 20, phase=1.0), 8, 8)
        img.alpha_composite(l.rendu())
    return img.convert("RGB")


def mur_bas():
    W, H = 512, 256
    arr = fond_metal(H, W, ACIER, 300, rouille=0.5)
    arr = assombrir_bas(arr, 170, 0.15)
    img = vers_image(arr)
    plaques(img, W, H, 2, [168], y0=36, x_decal=0)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 36, ACIER_FONCE + (255,))
    for k in range(8):
        rivet(c, 32 + k * 64, 18, 5)
    c.rect(0, 204, W, H, ACIER_FONCE + (255,))
    tuyau_h(c, 120, 22, brides=(64, 448))
    img.alpha_composite(c.rendu())
    l = Calque(W, H, (True, False))
    liane(l, courbe(300, 36, 270, 200, 10, n=10), 8, 9)
    img.alpha_composite(l.rendu())
    return img.convert("RGB")


def pilier():
    """Colonne d'acier rivetée. Les manchons de cuivre sont à la hauteur des tuyaux des murs :
    les tuyaux semblent traverser le pilier au lieu de s'y arrêter."""
    W, H = 128, 768
    arr = fond_metal(H, W, ACIER, 400, rouille=0.4)
    arr = assombrir_bas(arr, 620, 0.15)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    # panneau central en creux, bordé de deux bandes rivetées
    c.rect(26, 48, W - 26, 712, JOINT + (255,))
    c.rect(29, 51, W - 29, 709, ACIER_FONCE + (255,))
    for y in range(72, 700, 48):
        rivet(c, 13, y, 4)
        rivet(c, W - 13, y, 4)
    # chapiteau et socle
    c.rect(0, 0, W, 48, ACIER_FONCE + (255,))
    c.rect(0, 40, W, 48, JOINT + (255,))
    for x in (20, 64, 108):
        rivet(c, x, 22, 5)
    c.rect(0, 712, W, H, ACIER_FONCE + (255,))
    c.rect(0, 712, W, 720, JOINT + (255,))
    for x in (20, 64, 108):
        rivet(c, x, 742, 5)
    # manchons de cuivre à la hauteur des tuyaux
    for y, ep in ((TUYAU_HAUT, 34), (TUYAU_BAS, 22)):
        e = ep / 2 + 9
        c.rect(0, y - e - 3, W, y + e + 3, CUIVRE_FONCE + (255,))
        c.rect(0, y - e, W, y + e, CUIVRE + (255,))
        c.rect(0, y - e * 0.25, W, y + e * 0.15, CUIVRE_CLAIR + (255,))
        for x in (16, 64, 112):
            rivet(c, x, y - e + 7, 3.5)
            rivet(c, x, y + e - 7, 3.5)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def marche():
    W, H = 512, 64
    arr = fond_metal(H, W, ACIER_FONCE, 500)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    danger(c, 0, 0, W, 22)
    c.rect(0, 22, W, 26, JOINT + (255,))
    for k in range(8):
        rivet(c, 32 + k * 64, 44, 5)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def bord():
    """Poutre ajourée au bord des plateformes, avec un tuyau dessous."""
    W, H = 512, 128
    arr = fond_metal(H, W, ACIER, 600, rouille=0.4)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 16, ACIER_FONCE + (255,))
    c.rect(0, 14, W, 18, JOINT + (255,))
    c.rect(0, 96, W, 100, JOINT + (255,))
    for k in range(4):
        x = 64 + k * 128
        c.disque(x, 56, 30, JOINT + (255,))
        c.disque(x, 56, 26, (34, 40, 44, 255))
        for s in (-1, 1):
            rivet(c, x + s * 64, 30, 4)
            rivet(c, x + s * 64, 82, 4)
    tuyau_h(c, 112, 20, brides=(0, 256))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def barriere():
    """Herse en fer ajourée (PNG transparent) : barreaux rivetés, traverses, bande de danger."""
    W, H = 512, 256
    FER, FER_CLAIR = (52, 56, 62), (88, 96, 102)
    c = Calque(W, H, (False, False))
    for k in range(8):
        x = 32 + k * 64
        c.rect(x - 11, 0, x + 11, 240, JOINT + (255,))
        c.rect(x - 8, 0, x + 8, 240, FER + (255,))
        c.rect(x - 2, 0, x + 3, 240, FER_CLAIR + (255,))
        c.poly([(x - 11, 236), (x + 11, 236), (x, 256)], JOINT + (255,))
        c.poly([(x - 8, 236), (x + 8, 236), (x, 251)], FER + (255,))
    for y in (18, 150):
        c.rect(0, y - 16, W, y + 16, JOINT + (255,))
        c.rect(3, y - 13, W - 3, y + 13, FER + (255,))
        for k in range(8):
            rivet(c, 32 + k * 64, y, 5)
    c.rect(0, 188, W, 214, JOINT + (255,))
    danger(c, 3, 191, W - 3, 211, 32)
    return c.rendu()


# ---------------------------------------------------------------------------
# Variantes : sols C à F, murs C à F.
# Tous les murs gardent les deux tuyaux aux hauteurs TUYAU_HAUT et TUYAU_BAS,
# pour qu'ils continuent d'un mur à l'autre et à travers les piliers.
# ---------------------------------------------------------------------------
CARREAU = (122, 146, 140)
CARREAU_JOINT = (84, 100, 96)
HUILE = (40, 44, 54)
AMBRE = (232, 172, 64)
CYAN = (110, 206, 206)
VERRE = (206, 232, 224)


def sol_base3(graine, avec_stries=True, plaques_stries=((0, 0), (256, 0), (0, 256), (256, 256))):
    W = 512
    arr = fond_metal(W, W, ACIER, graine, rouille=0.5)
    r = np.random.default_rng(graine)
    for i in range(2):
        for j in range(2):
            arr[i * 256:(i + 1) * 256, j * 256:(j + 1) * 256] += r.uniform(-5, 5)
    img = vers_image(arr)
    c = Calque(W, W)
    if avec_stries:
        for (x0, y0) in plaques_stries:
            stries(c, x0 + 22, y0 + 22, x0 + 234, y0 + 234)
    img.alpha_composite(c.rendu())
    j = Calque(W, W)
    for p in (0, 256):
        j.rect(p - 3, 0, p + 3, W, JOINT + (255,))
        j.rect(0, p - 3, W, p + 3, JOINT + (255,))
    for x in (0, 256):
        for y in (0, 256):
            for dx, dy in [(12, 12), (244, 12), (12, 244), (244, 244)]:
                rivet(j, x + dx, y + dy, 5)
    img.alpha_composite(j.rendu())
    return img


def tache(img, couleur, graine, echelle, seuil, centre=None, rayon=None, coeur=None, force=1.0):
    """Tache à bord doux (mousse, flaque). Sans centre, elle est raccordable."""
    h, w = img.size[1], img.size[0]
    n = bruit(h, w, echelle, graine)
    if centre is not None:
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        dist = np.hypot(xx - centre[0], yy - centre[1]) / rayon
        n = n * 0.3 + (1 - dist) * 2.2
    a = np.clip((n - seuil) * 3, 0, 1) * force
    arr = np.array(img.convert("RGB")).astype(np.float32)
    arr = melange(arr, hexa(couleur), a)
    if coeur is not None:
        arr = melange(arr, hexa(coeur[0]), np.clip((n - seuil - coeur[1]) * 3, 0, 1) * force)
    return vers_image(arr), a


def sol_lianes():
    """C : tôles envahies par la mousse et les racines."""
    img = sol_base3(110)
    img, masque = tache(img, LIANE, 111, 75, 0.5, coeur=(FEUILLE, 0.7))
    c = Calque(512, 512)
    for (x0, y0, x1, y1, ph, g) in [(-20, 80, 300, 200, 0.3, 1), (200, 300, 540, 420, 1.4, 2), (100, 400, 260, 530, 2.2, 3)]:
        liane(c, courbe(x0, y0, x1, y1, 18, n=14, phase=ph), 7, g, feuilles=True)
    r = np.random.default_rng(5)
    ys, xs = np.nonzero(masque[::16, ::16] > 0.6)
    for k in r.choice(len(xs), size=min(26, len(xs)), replace=False):
        x, y = xs[k] * 16, ys[k] * 16
        a = r.uniform(0, math.pi)
        c.ovale(x, y, 13, 7, (52, 92, 44, 255), a)
        c.ovale(x, y, 10, 5, FEUILLE_CLAIR + (255,), a)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def dechirure(c, pts, ep=5):
    """Cassure dans la tôle : fente sombre bordée d'une lèvre claire (le métal plié)."""
    c.ligne(pts, ACIER_CLAIR + (255,), ep + 5)
    c.ligne(pts, (26, 30, 34, 255), ep)


def sol_casse():
    """D : les mêmes tôles lisses que le sol E, mais cassées : fentes, rustine boulonnée,
    et un trou où l'on voit un tuyau passer sous le sol."""
    img = sol_base3(150, avec_stries=False)
    c = Calque(512, 512, (False, False))
    # trou dans la plaque du haut à droite : bords déchiquetés, vide sombre, tuyau dessous
    trou = [(318, 118), (350, 96), (388, 110), (420, 98), (446, 132), (430, 170), (448, 204), (408, 226),
            (372, 212), (338, 228), (310, 196), (326, 160)]
    lev = [(x + (x - 380) * 0.12, y + (y - 162) * 0.12) for x, y in trou]
    c.poly(lev, ACIER_CLAIR + (255,))
    c.poly(trou, (22, 26, 30, 255))
    masque = Image.new("L", c.img.size, 0)
    ImageDraw.Draw(masque).polygon([(x * SS, y * SS) for x, y in trou], fill=255)
    t = Calque(512, 512, (False, False))
    t.rect(300, 140, 460, 176, CUIVRE_FONCE + (255,))
    t.rect(300, 144, 460, 172, (130, 76, 42, 255))
    t.rect(300, 152, 460, 160, (150, 92, 54, 255))
    im = t.img.copy()
    im.putalpha(Image.composite(im.getchannel("A"), Image.new("L", masque.size, 0), masque))
    c.img.alpha_composite(im)
    # fentes qui partent du trou et d'un coin
    dechirure(c, [(318, 196), (290, 232), (296, 262), (262, 300), (240, 352)], 5)
    dechirure(c, [(420, 226), (440, 270), (470, 290)], 4)
    dechirure(c, [(60, 380), (96, 400), (110, 440), (150, 458)], 4)
    dechirure(c, [(150, 60), (170, 96), (160, 128)], 3)
    # rustine : une petite plaque boulonnée de travers sur une ancienne cassure
    rust = [(60, 318), (196, 304), (208, 430), (72, 446)]
    c.poly([(x + dx, y + dy) for (x, y), (dx, dy) in zip(rust, [(-4, -4), (4, -4), (4, 4), (-4, 4)])], JOINT + (255,))
    c.poly(rust, ACIER_FONCE + (255,))
    for (x, y) in [(76, 330), (184, 318), (194, 418), (86, 432)]:
        rivet(c, x, y, 5)
    dechirure(c, [(40, 470), (66, 446)], 3)
    # rivet arraché
    c.disque(244, 268, 7, (26, 30, 34, 255))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def sol_flaque():
    """E : tôle lisse avec une flaque (claire et brillante, pour ne pas passer pour un trou) et une coulée verte."""
    img = sol_base3(130, avec_stries=False)
    img, _ = tache(img, (92, 110, 138), 131, 55, 0.55, centre=(300, 310), rayon=150, coeur=((76, 94, 124), 0.5))
    img, _ = tache(img, (82, 160, 68), 132, 40, 0.9, centre=(120, 120), rayon=70, coeur=(LUEUR, 0.5))
    c = Calque(512, 512, (False, False))
    # reflets de l'huile : deux traînées violette et bleu-vert, discrètes
    c.ligne(courbe(240, 260, 360, 300, 10, n=10), (150, 130, 190, 140), 6)
    c.ligne(courbe(250, 340, 380, 360, 8, n=10, phase=1), (120, 190, 196, 130), 5)
    # reflets brillants : c'est du liquide, pas un trou
    for (x0, y0, x1, y1, ep, a) in [(262, 262, 312, 250, 9, 210), (322, 248, 340, 246, 6, 180), (318, 372, 358, 364, 7, 160)]:
        c.ligne([(x0, y0), (x1, y1)], (236, 242, 250, a), ep)
    c.disque(250, 272, 6, (236, 242, 250, 200))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def sol_trappe():
    """F : grande trappe ronde rivetée avec son volant, au centre de la case."""
    img = sol_base3(140)
    c = Calque(512, 512, (False, False))
    cx = cy = 256
    c.disque(cx, cy, 200, JOINT + (255,))
    c.disque(cx, cy, 194, ACIER_FONCE + (255,))
    for k in range(16):
        a = k * math.pi / 8
        rivet(c, cx + 178 * math.cos(a), cy + 178 * math.sin(a), 6)
    c.disque(cx, cy, 160, JOINT + (255,))
    c.disque(cx, cy, 156, ACIER + (255,))
    c.rect(cx - 156, cy - 14, cx + 156, cy + 14, ACIER_FONCE + (255,))
    c.rect(cx - 14, cy - 156, cx + 14, cy + 156, ACIER_FONCE + (255,))
    # charnière
    c.rect(cx - 50, cy - 214, cx + 50, cy - 186, JOINT + (255,))
    c.rect(cx - 46, cy - 210, cx + 46, cy - 190, ACIER_CLAIR + (255,))
    # volant de cuivre
    c.disque(cx, cy, 76, CUIVRE_FONCE + (255,))
    c.disque(cx, cy, 68, CUIVRE + (255,))
    c.disque(cx, cy, 56, CUIVRE_FONCE + (255,))
    c.disque(cx, cy, 52, ACIER + (255,))
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        c.ligne([(cx, cy), (cx + 60 * math.cos(a), cy + 60 * math.sin(a))], CUIVRE_FONCE + (255,), 14)
        c.ligne([(cx, cy), (cx + 60 * math.cos(a), cy + 60 * math.sin(a))], CUIVRE + (255,), 8)
    c.disque(cx, cy, 18, CUIVRE_FONCE + (255,))
    c.disque(cx, cy, 12, CUIVRE_CLAIR + (255,))
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_base3(graine, plaques_visibles=True):
    W, H = 512, 768
    arr = fond_metal(H, W, ACIER, graine, rouille=0.6)
    arr[:64] = arr[:64] * 0.8 + hexa(BLEU_VERT) * 0.2
    arr = assombrir_bas(arr, 560, 0.15)
    img = vers_image(arr)
    if plaques_visibles:
        plaques(img, W, H, 2, [160, 160, 160, 160], y0=64, x_decal=128)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 64, ACIER_FONCE + (255,))
    for k in range(16):
        x = 8 + k * 32
        c.arrondi(x, 14, x + 18, 50, 6, NOIR + (255,))
    c.rect(0, 58, W, 66, JOINT + (255,))
    c.rect(0, 704, W, H, ACIER_FONCE + (255,))
    c.rect(0, 718, W, 724, JOINT + (255,))
    c.rect(0, 700, W, 706, JOINT + (255,))
    return img, c


def tuyaux_communs(c):
    tuyau_h(c, TUYAU_HAUT, 34, brides=(96, 416))
    tuyau_h(c, TUYAU_BAS, 22, brides=(64, 448))


def mur_controle():
    """C : panneau de contrôle (écran, voyants, leviers), alimenté par deux câbles."""
    W, H = 512, 768
    img, c = mur_base3(210)
    x0, y0, x1, y1 = 104, 214, 408, 576
    # câbles qui descendent du tuyau du haut
    for (xa, xb, ph) in [(170, 150, 0.0), (350, 370, 1.5)]:
        pts = [(xa + (xb - xa) * t + 10 * math.sin(t * 6 + ph), TUYAU_HAUT + (y0 + 4 - TUYAU_HAUT) * t) for t in np.linspace(0, 1, 10)]
        c.ligne(pts, NOIR + (255,), 9)
    c.arrondi(x0 - 6, y0 - 6, x1 + 6, y1 + 6, 16, JOINT + (255,))
    c.arrondi(x0, y0, x1, y1, 12, ACIER_FONCE + (255,))
    c.arrondi(x0 + 12, y0 + 12, x1 - 12, y1 - 12, 8, (66, 74, 80, 255))
    for (x, y) in [(x0 + 14, y0 + 14), (x1 - 14, y0 + 14), (x0 + 14, y1 - 14), (x1 - 14, y1 - 14)]:
        rivet(c, x, y, 4)
    # écran
    c.arrondi(126, 244, 276, 384, 8, JOINT + (255,))
    c.arrondi(132, 250, 270, 378, 6, (22, 44, 30, 255))
    for k in range(1, 6):
        c.rect(132, 250 + k * 21, 270, 251 + k * 21, (40, 80, 50, 255))
        c.rect(132 + k * 23, 250, 133 + k * 23, 378, (40, 80, 50, 255))
    c.ligne([(136 + t * 130, 314 - 34 * math.sin(t * 14) * math.exp(-t * 1.2)) for t in np.linspace(0, 1, 60)], LUEUR + (255,), 4)
    # voyants
    for i, coul in enumerate([LUEUR, (226, 70, 60), JAUNE]):
        for k in range(3):
            x, y = 308 + k * 34, 266 + i * 40
            c.disque(x, y, 13, JOINT + (255,))
            allume = (i + k) % 2 == 0
            c.disque(x, y, 10, (coul if allume else tuple(int(v * 0.45) for v in coul)) + (255,))
            if allume:
                c.disque(x - 3, y - 3, 3.5, (255, 255, 255, 200))
    # leviers
    for k, pos in enumerate([0.2, 0.75, 0.45]):
        x = 160 + k * 56
        c.arrondi(x - 9, 420, x + 9, 540, 8, NOIR + (255,))
        yb = 430 + pos * 100
        c.ligne([(x, 480), (x, yb)], ACIER_CLAIR + (255,), 8)
        c.disque(x, yb, 15, (120, 30, 30, 255))
        c.disque(x, yb, 12, (204, 58, 52, 255))
    # boutons
    for k in range(3):
        c.disque(326, 440 + k * 40, 14, JOINT + (255,))
        c.disque(326, 440 + k * 40, 11, [CUIVRE, ACIER_CLAIR, CUIVRE][k] + (255,))
        c.rect(348, 434 + k * 40, 380, 446 + k * 40, (40, 46, 50, 255))
    tuyaux_communs(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def engrenage(c, x, y, r, dents, teinte, rot=0.0):
    clair, moyen, fonce = teinte
    pts = []
    for k in range(dents):
        a = rot + k * 2 * math.pi / dents
        da = math.pi / dents
        for (aa, rr) in [(a - da * 0.55, r - 16), (a - da * 0.3, r), (a + da * 0.3, r), (a + da * 0.55, r - 16)]:
            pts.append((x + rr * math.cos(aa), y + rr * math.sin(aa)))
    c.poly(pts, fonce + (255,))
    pts2 = [(x + (px - x) * (r - 5) / r, y + (py - y) * (r - 5) / r) for px, py in pts]
    c.poly(pts2, moyen + (255,))
    c.disque(x, y, r * 0.72, fonce + (255,))
    c.disque(x, y, r * 0.66, moyen + (255,))
    for k in range(5):
        a = rot + k * 2 * math.pi / 5 + 0.3
        c.disque(x + r * 0.42 * math.cos(a), y + r * 0.42 * math.sin(a), r * 0.15, (40, 44, 48, 255))
    c.disque(x, y, r * 0.2, fonce + (255,))
    c.disque(x, y, r * 0.14, clair + (255,))
    c.disque(x, y, r * 0.06, fonce + (255,))


def mur_engrenages():
    """D : une grande roue dentée d'acier et une plus petite en cuivre, qui s'engrènent."""
    img, c = mur_base3(220)
    engrenage(c, 296, 404, 118, 15, (ACIER_CLAIR, (86, 94, 100), JOINT), 0.1)
    engrenage(c, 162, 312, 64, 9, (CUIVRE_CLAIR, CUIVRE, CUIVRE_FONCE), 0.2)
    tuyaux_communs(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def fiole(c, x, bas, kind, liquide, h=1.0):
    """Fiole posée sur une étagère : verre clair, liquide coloré, bouchon."""
    if kind == "ronde":
        r = 34 * h
        c.rect(x - 9, bas - 2 * r - 42, x + 9, bas - 2 * r + 8, VERRE + (255,))
        c.disque(x, bas - r, r + 3, (60, 80, 76, 255))
        c.disque(x, bas - r, r, VERRE + (255,))
        c.disque(x, bas - r * 0.8, r * 0.78, liquide + (255,))
        c.rect(x - r * 0.78, bas - r * 0.9, x + r * 0.78, bas - r * 0.8, liquide + (255,))
        c.rect(x - 11, bas - 2 * r - 52, x + 11, bas - 2 * r - 40, CUIVRE + (255,))
        c.disque(x - r * 0.3, bas - r * 0.95, 6, (255, 255, 255, 170))
    elif kind == "tube":
        hh = 120 * h
        c.arrondi(x - 15, bas - hh, x + 15, bas, 14, (60, 80, 76, 255))
        c.arrondi(x - 12, bas - hh + 3, x + 12, bas - 3, 11, VERRE + (255,))
        c.arrondi(x - 12, bas - hh * 0.6, x + 12, bas - 3, 11, liquide + (255,))
        c.rect(x - 14, bas - hh - 12, x + 14, bas - hh + 2, CUIVRE + (255,))
    else:  # erlenmeyer
        hh = 100 * h
        c.poly([(x - 44, bas), (x + 44, bas), (x + 12, bas - hh * 0.6), (x + 12, bas - hh), (x - 12, bas - hh), (x - 12, bas - hh * 0.6)], (60, 80, 76, 255))
        c.poly([(x - 39, bas - 3), (x + 39, bas - 3), (x + 9, bas - hh * 0.6), (x + 9, bas - hh + 3), (x - 9, bas - hh + 3), (x - 9, bas - hh * 0.6)], VERRE + (255,))
        c.poly([(x - 39, bas - 3), (x + 39, bas - 3), (x + 22, bas - hh * 0.35), (x - 22, bas - hh * 0.35)], liquide + (255,))
        c.rect(x - 11, bas - hh - 10, x + 11, bas - hh + 2, CUIVRE + (255,))


def mur_fioles():
    """E : deux étagères de fioles lumineuses sur le mur de tôles commun."""
    W, H = 512, 768
    # même fond de tôles rivetées que les autres murs, derrière les étagères
    img, c = mur_base3(230)
    # étagères et fioles
    for (y, objets) in [(372, [("ronde", 140, LUEUR, 0.8), ("tube", 198, CYAN, 1.0), ("tube", 234, AMBRE, 0.8),
                              ("erlen", 300, LUEUR, 1.0), ("ronde", 376, AMBRE, 0.7)]),
                        (580, [("erlen", 152, CYAN, 0.9), ("ronde", 238, LUEUR, 0.95), ("tube", 300, LUEUR, 0.9),
                               ("tube", 336, CYAN, 1.1), ("ronde", 380, CYAN, 0.7)])]:
        for (kind, x, coul, hh) in objets:
            fiole(c, x, y, kind, coul, hh)
        c.rect(100, y, 412, y + 14, JOINT + (255,))
        c.rect(102, y + 2, 410, y + 11, CUIVRE_FONCE + (255,))
        for x in (122, 390):
            c.poly([(x - 6, y + 14), (x + 6, y + 14), (x + 6, y + 50), (x - 6, y + 26)], ACIER_FONCE + (255,))
    tuyaux_communs(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_rideau():
    """F : mur presque recouvert de lianes ; le métal et les tuyaux se devinent dessous."""
    W, H = 512, 768
    img, c = mur_base3(240)
    tuyaux_communs(c)
    img.alpha_composite(c.rendu())
    img, _ = tache(img, LIANE, 241, 80, 0.6, coeur=(FEUILLE, 0.8), force=0.85)
    l = Calque(W, H, (True, False))
    r = np.random.default_rng(242)
    for k in range(11):
        x = k * 512 / 11 + r.uniform(-10, 10)
        bas = r.uniform(380, 690)
        liane(l, courbe(x, 60, x + r.uniform(-30, 30), bas, r.uniform(10, 24), n=18, phase=r.uniform(0, 6)), r.uniform(7, 11), 300 + k)
    # bourrelet de mousse sur la grille du haut
    for k in range(14):
        x = k * 38 + r.uniform(-8, 8)
        l.ovale(x, 62, 30, 14, LIANE + (255,), 0)
        l.ovale(x + 4, 58, 18, 8, FEUILLE + (255,), 0)
    img.alpha_composite(l.rendu())
    return img.convert("RGB")


VARIANTES = {
    "E3_Sol_C": sol_lianes, "E3_Sol_D": sol_casse, "E3_Sol_E": sol_flaque, "E3_Sol_F": sol_trappe,
    "E3_Mur_C": mur_controle, "E3_Mur_D": mur_engrenages, "E3_Mur_E": mur_fioles, "E3_Mur_F": mur_rideau,
}


# ---------------------------------------------------------------------------
# Variantes des petites pièces : murs bas, barrières, pilier, bord, marche.
# Tous les murs bas gardent le tuyau à 120 px (raccord dans les coins avec le
# tuyau du bas des murs hauts), le couronnement (0-36) et le socle (204-256).
# ---------------------------------------------------------------------------


def mur_bas_base3(graine, plaques_visibles=True):
    W, H = 512, 256
    arr = fond_metal(H, W, ACIER, graine, rouille=0.5)
    arr = assombrir_bas(arr, 170, 0.15)
    img = vers_image(arr)
    if plaques_visibles:
        plaques(img, W, H, 2, [168], y0=36, x_decal=0)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 36, ACIER_FONCE + (255,))
    for k in range(8):
        rivet(c, 32 + k * 64, 18, 5)
    c.rect(0, 204, W, H, ACIER_FONCE + (255,))
    return img, c


def tuyau_bas_commun(c):
    tuyau_h(c, 120, 22, brides=(64, 448))


def mur_bas_ventilation():
    """B : grande grille de ventilation à lames, le tuyau passe devant."""
    img, c = mur_bas_base3(310)
    for x0 in (24, 280):
        c.arrondi(x0 - 6, 46, x0 + 214, 196, 10, JOINT + (255,))
        c.arrondi(x0, 52, x0 + 208, 190, 8, ACIER_FONCE + (255,))
        for k in range(7):
            y = 62 + k * 18
            c.rect(x0 + 10, y, x0 + 198, y + 10, NOIR + (255,))
            c.rect(x0 + 10, y + 10, x0 + 198, y + 14, ACIER + (255,))
        for (x, y) in [(x0 + 10, 60), (x0 + 198, 60), (x0 + 10, 182), (x0 + 198, 182)]:
            rivet(c, x, y, 3.5)
    tuyau_bas_commun(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def mur_bas_lianes():
    """C : mur bas envahi de mousse et de lianes."""
    img, c = mur_bas_base3(320)
    tuyau_bas_commun(c)
    img.alpha_composite(c.rendu())
    img, _ = tache(img, LIANE, 321, 60, 0.4, coeur=(FEUILLE, 0.8), force=0.85)
    l = Calque(512, 256, (True, False))
    r = np.random.default_rng(322)
    for k in range(7):
        x = k * 512 / 7 + r.uniform(-10, 10)
        liane(l, courbe(x, 30, x + r.uniform(-20, 20), r.uniform(150, 230), r.uniform(6, 14), n=10, phase=r.uniform(0, 6)), 7, 330 + k)
    for k in range(14):
        x = k * 38 + r.uniform(-6, 6)
        l.ovale(x, 34, 26, 11, LIANE + (255,), 0)
        l.ovale(x + 3, 31, 15, 6, FEUILLE + (255,), 0)
    img.alpha_composite(l.rendu())
    return img.convert("RGB")


def mur_bas_hublots():
    """D : trois hublots sur des cuves vertes, au-dessus du tuyau."""
    img, c = mur_bas_base3(330)
    for x in (96, 256, 416):
        c.disque(x, 72, 34, JOINT + (255,))
        c.disque(x, 72, 30, CUIVRE_FONCE + (255,))
        c.disque(x, 72, 26, CUIVRE + (255,))
        c.disque(x, 72, 20, VITRE_FONCE + (255,))
        c.disque(x, 75, 16, (96, 178, 84, 255))
        c.disque(x, 77, 11, LUEUR + (255,))
        c.disque(x - 5, 70, 3.5, LUEUR_PALE + (255,))
        c.disque(x + 4, 80, 2.5, LUEUR_PALE + (255,))
        for k in range(8):
            a = k * math.pi / 4
            c.disque(x + 28 * math.cos(a), 72 + 28 * math.sin(a), 2.2, CUIVRE_FONCE + (255,))
    # chaque hublot est relié au tuyau par une courte prise sous lui
    for x in (96, 256, 416):
        tuyau_v(c, x, 12, 104, 120)
    tuyau_bas_commun(c)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def barriere_grillage():
    """B : grillage en losanges dans un cadre rivé (PNG transparent)."""
    W, H = 512, 256
    c = Calque(W, H, (False, False))
    fer, fer_clair = (52, 56, 62), (96, 104, 110)
    # grillage : diagonales dans les deux sens
    for k in range(-16, 32):
        x = k * 32
        c.ligne([(x, 14), (x + 228, 242)], fer + (255,), 6)
        c.ligne([(x, 242), (x + 228, 14)], fer + (255,), 6)
    for k in range(-16, 32):
        x = k * 32
        c.ligne([(x, 14), (x + 228, 242)], fer_clair + (255,), 2.5)
        c.ligne([(x, 242), (x + 228, 14)], fer_clair + (255,), 2.5)
    # on rogne ce qui dépasse du cadre
    masque = Image.new("L", c.img.size, 0)
    ImageDraw.Draw(masque).rectangle([14 * SS, 14 * SS, (W - 14) * SS, (H - 14) * SS], fill=255)
    c.img.putalpha(Image.composite(c.img.getchannel("A"), Image.new("L", masque.size, 0), masque))
    for (x0, y0, x1, y1) in [(0, 0, W, 18), (0, H - 18, W, H), (0, 0, 18, H), (W - 18, 0, W, H), (0, 120, W, 136), (248, 0, 264, H)]:
        c.rect(x0, y0, x1, y1, JOINT + (255,))
        c.rect(x0 + 3, y0 + 3, x1 - 3, y1 - 3, fer + (255,))
    for (x, y) in [(9, 9), (W - 9, 9), (9, H - 9), (W - 9, H - 9), (256, 128), (9, 128), (W - 9, 128), (256, 9), (256, H - 9)]:
        rivet(c, x, y, 5)
    return c.rendu()


def barriere_laser():
    """C : barrière d'énergie verte entre deux bornes (PNG transparent, lueur semi-transparente)."""
    W, H = 512, 256
    c = Calque(W, H, (False, False))
    lueur = Calque(W, H, (False, False))
    for y in (40, 88, 136, 184, 228):
        lueur.rect(30, y - 12, W - 30, y + 12, LUEUR + (70,))
    c.img.alpha_composite(lueur.img)
    coeur = Calque(W, H, (False, False))
    for y in (40, 88, 136, 184, 228):
        coeur.rect(30, y - 4, W - 30, y + 4, LUEUR + (230,))
        coeur.rect(30, y - 1.5, W - 30, y + 1.5, LUEUR_PALE + (255,))
    c.img.alpha_composite(coeur.img)
    for x0 in (0, W - 34):
        c.rect(x0, 0, x0 + 34, H, JOINT + (255,))
        c.rect(x0 + 3, 3, x0 + 31, H - 3, ACIER_FONCE + (255,))
        for y in (40, 88, 136, 184, 228):
            c.disque(x0 + 17, y, 9, NOIR + (255,))
            c.disque(x0 + 17, y, 6, LUEUR + (255,))
        danger(c, x0 + 3, 4, x0 + 31, 18, 16)
    return c.rendu()


def pilier_lianes():
    """Pilier B : la colonne d'acier envahie de lianes ; les manchons restent aux hauteurs des tuyaux."""
    img = pilier().convert("RGBA")
    img, _ = tache(img, LIANE, 351, 50, 0.6, coeur=(FEUILLE, 0.8), force=0.85)
    l = Calque(128, 768, (True, False))
    for (x, ph, g) in [(30, 0.0, 361), (96, 2.5, 362)]:
        liane(l, courbe(x, 40, x + 10, 700, 16, n=30, phase=ph), 7, g)
    img.alpha_composite(l.rendu())
    return img.convert("RGB")


def bord_caillebotis():
    """Bord B : flanc en caillebotis (fentes sombres entre deux longerons rivés)."""
    W, H = 512, 128
    arr = fond_metal(H, W, ACIER, 610, rouille=0.4)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 18, ACIER_FONCE + (255,))
    c.rect(0, 16, W, 20, JOINT + (255,))
    c.rect(0, 92, W, H, ACIER_FONCE + (255,))
    c.rect(0, 90, W, 94, JOINT + (255,))
    for k in range(32):
        x = k * 16
        c.rect(x + 4, 26, x + 12, 86, (30, 34, 38, 255))
    for k in range(8):
        rivet(c, 32 + k * 64, 9, 4)
        rivet(c, 32 + k * 64, 110, 4)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


def marche_cuivre():
    """Marche B : nez de marche en cuivre, sans bande de danger."""
    W, H = 512, 64
    arr = fond_metal(H, W, ACIER_FONCE, 510)
    img = vers_image(arr)
    c = Calque(W, H, (True, False))
    c.rect(0, 0, W, 16, CUIVRE_FONCE + (255,))
    c.rect(0, 2, W, 12, CUIVRE + (255,))
    c.rect(0, 5, W, 8, CUIVRE_CLAIR + (255,))
    c.rect(0, 16, W, 20, JOINT + (255,))
    for k in range(8):
        rivet(c, 32 + k * 64, 40, 5)
    img.alpha_composite(c.rendu())
    return img.convert("RGB")


VARIANTES.update({
    "E3_MurBas_B": mur_bas_ventilation, "E3_MurBas_C": mur_bas_lianes, "E3_MurBas_D": mur_bas_hublots,
    "E3_Barriere_B": barriere_grillage, "E3_Barriere_C": barriere_laser,
    "E3_Pilier_B": pilier_lianes, "E3_Bord_B": bord_caillebotis, "E3_Marche_B": marche_cuivre,
})


pieces = {
    "E3_Sol_A": sol(0), "E3_Sol_B": sol(1), "E3_Mur_A": mur(0), "E3_Mur_B": mur(1),
    "E3_MurBas_A": mur_bas(), "E3_Pilier": pilier(), "E3_Marche": marche(), "E3_Bord": bord(),
    "E3_Barriere": barriere(),
}
pieces.update({nom: f() for nom, f in VARIANTES.items()})
for nom, im in pieces.items():
    im.save(os.path.join(OUT, nom + ".png"), optimize=True)
    print(nom, im.size, im.mode)
