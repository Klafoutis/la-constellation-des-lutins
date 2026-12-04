"""Aperçu d'une salle de l'étage 4 en isométrique, montée avec les textures du kit."""
import sys
import numpy as np
from PIL import Image, ImageDraw

SRC, OUT = sys.argv[1], sys.argv[2]
E = sys.argv[3] if len(sys.argv) > 3 else "E4"
CIEL = {"E4": ((185, 200, 255), (246, 239, 255)), "E3": ((34, 40, 46), (70, 82, 86)), "E2": ((46, 32, 26), (92, 66, 48))}[E]
DESSUS, DESSUS2 = {"E4": ((168, 150, 222, 255), (196, 182, 234, 255)), "E3": ((78, 86, 92, 255), (112, 122, 128, 255)), "E2": ((90, 58, 34, 255), (122, 82, 50, 255))}[E]
tex = {n: Image.open(f"{SRC}/{E}_{n}.png").convert("RGBA") for n in
       ["Sol_A", "Sol_B", "Mur_A", "Mur_B", "MurBas_A", "Pilier", "Marche", "Bord", "Barriere"]}
VARIANTES = len(sys.argv) > 4 and sys.argv[4] == "variantes"
if VARIANTES:
    for n in ["Sol_C", "Sol_D", "Sol_E"] + ([] if E == "E4" else ["Sol_F"]) + ["Mur_C", "Mur_D", "Mur_E", "Mur_F"]:
        tex[n] = Image.open(f"{SRC}/{E}_{n}.png").convert("RGBA")
    for n in ["MurBas_B", "MurBas_C", "MurBas_D", "Barriere_B", "Barriere_C", "Pilier_B", "Bord_B", "Marche_B"]:
        tex[n] = Image.open(f"{SRC}/{E}_{n}.png").convert("RGBA")


def mb(k):
    """Mur bas de la position k : les variantes tournent si on montre les variantes."""
    return ["MurBas_B", "MurBas_C", "MurBas_D", "MurBas_A"][k % 4] if VARIANTES else "MurBas_A"


PIL_B = "Pilier_B" if VARIANTES else "Pilier"
BORD = "Bord_B" if VARIANTES else "Bord"
MARCHE = "Marche_B" if VARIANTES else "Marche"
BARR = (sys.argv[5] if len(sys.argv) > 5 else "Barriere_B") if VARIANTES else "Barriere"
K = 2  # suréchantillonnage
k = 58 * K  # pixels écran par unité
W, H = 1600 * K, 1000 * K
ox, oy = 800 * K, 170 * K


def ecran(p):
    x, y, z = p
    return np.array([ox + (x - y) * k * 0.866, oy + (x + y) * k * 0.5 - z * k])


ciel = np.zeros((H, W, 3), np.float32)
t = np.linspace(0, 1, H)[:, None]
for c0, c1 in [CIEL]:
    ciel[:] = (np.array(c0) * (1 - t) + np.array(c1) * t)[:, None, :][:, 0][:, None, :]
img = Image.fromarray(ciel.astype(np.uint8)).convert("RGBA")


def face(texture, O, U, V, teinte=1.0):
    """Plaque la texture : coin haut-gauche en O, largeur le long de U, hauteur le long de V (monde)."""
    O, U, V = map(np.array, (O, U, V))
    tw, th = texture.size
    so = ecran(O)
    su = (ecran(O + U) - so) / tw
    sv = (ecran(O + V) - so) / th
    M = np.array([[su[0], sv[0]], [su[1], sv[1]]])
    Mi = np.linalg.inv(M)
    a, b = Mi[0]
    d, e = Mi[1]
    c = -(a * so[0] + b * so[1])
    f = -(d * so[0] + e * so[1])
    t = texture
    if teinte != 1.0:
        arr = np.array(t).astype(np.float32)
        arr[..., :3] *= teinte
        t = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    out = t.transform((W, H), Image.AFFINE, (a, b, c, d, e, f), resample=Image.BICUBIC, fillcolor=(0, 0, 0, 0))
    img.alpha_composite(out)


def plat(couleur, pts):
    ImageDraw.Draw(img).polygon([tuple(ecran(p)) for p in pts], fill=couleur)


N = 6  # 6 × 6 dalles de 2 unités
# sol : variantes A et B mêlées
rng = np.random.default_rng(2)
for i in range(N):
    for j in range(N):
        if VARIANTES:
            # une pièce maîtresse (C) au centre, quelques dalles spéciales, le reste en A, B et E
            if E == "E4":
                special = {(2, 2): "Sol_C", (1, 4): "Sol_E", (4, 1): "Sol_E"}
                remplissage = ["Sol_A", "Sol_A", "Sol_B", "Sol_D", "Sol_D"]
            elif E == "E2":
                # E2 : tapis au centre ; un coin de galerie (terre battue et rails) relié au plancher par un plancher cassé
                special = {(2, 2): "Sol_C", (2, 4): "Sol_D", (4, 3): "Sol_B"}
                for jj in range(3, 6):
                    special[(0, jj)] = "Sol_F"
                    special[(1, jj)] = "Sol_E"
                remplissage = ["Sol_A", "Sol_A", "Sol_B"]
            else:
                # E3 : la flaque et la trappe sont des pièces uniques, les lianes vont par plaques ;
                # les tôles cassées (D) : une case, hors du centre
                special = {(2, 2): "Sol_F", (4, 4): "Sol_E", (1, 1): "Sol_D", (0, 3): "Sol_C", (0, 4): "Sol_C", (1, 4): "Sol_C", (1, 5): "Sol_C"}
                remplissage = ["Sol_A", "Sol_A", "Sol_A", "Sol_B"]
            nom = special.get((i, j)) or rng.choice(remplissage)
            t = tex[nom]
        else:
            t = tex["Sol_B"] if rng.random() < 0.3 else tex["Sol_A"]
        face(t, (2 * i, 2 * j, 0), (2, 0, 0), (0, 2, 0))

# mur haut au fond (y = 0), face tournée vers la caméra
for i in range(N):
    nom_mur = ["Mur_C", "Mur_D", "Mur_E", "Mur_F", "Mur_A", "Mur_B"][i] if VARIANTES else ("Mur_A" if i % 2 else "Mur_B")
    face(tex[nom_mur], (2 * i, 0, 3), (2, 0, 0), (0, 0, -3), 0.97)
plat(DESSUS, [(0, -0.3, 3), (12, -0.3, 3), (12, 0, 3), (0, 0, 3)])
# mur bas à gauche (x = 0)
for j in range(N):
    face(tex[mb(j)], (0, 2 * j + 2, 1), (0, -2, 0), (0, 0, -1), 0.86)
plat(DESSUS, [(-0.3, 0, 1), (0, 0, 1), (0, 12, 1), (-0.3, 12, 1)])
# piliers entre les murs du fond
for i in range(0, N + 1, 2):
    x = 2 * i - 0.25
    # pilier de 0,5 × 0,5 engagé dans le mur : il ne dépasse que de 0,125 devant (côté caché par le mur non dessiné)
    nom_p = PIL_B if i % 4 == 2 else "Pilier"
    face(tex[nom_p], (x, 0.125, 3.1), (0.5, 0, 0), (0, 0, -3.1), 1.0)
    face(tex[nom_p].crop((0, 0, 32, 768)), (x + 0.5, 0.125, 3.1), (0, -0.125, 0), (0, 0, -3.1), 0.86)
    plat(DESSUS2, [(x, -0.375, 3.1), (x + 0.5, -0.375, 3.1), (x + 0.5, 0.125, 3.1), (x, 0.125, 3.1)])

# estrade au fond à droite : 2 × 4 unités, hauteur 1, quatre marches devant
px0, px1, py0, py1 = 8, 12, 0, 2
for xx in (8, 10):
    face(tex["Sol_A"], (xx, py0, 1), (2, 0, 0), (0, 2, 0))
    face(tex[BORD], (xx, py1, 1), (2, 0, 0), (0, 0, -0.5), 0.92)
for xx in (8, 10):
    face(tex["MurBas_A"], (xx, py1, 0.5), (2, 0, 0), (0, 0, -0.5), 0.92)
# marches de 0,25 de haut et 0,5 de profondeur devant l'estrade, sur 2 de large (x 8 → 10)
for s in range(4):
    h = 1 - s * 0.25
    y = py1 + s * 0.5
    face(tex["Sol_A"].crop((0, 0, 512, 128)), (8, y, h), (2, 0, 0), (0, 0.5, 0))
    face(tex[MARCHE], (8, y + 0.5, h), (2, 0, 0), (0, 0, -0.25), 0.92)
    face(tex[MARCHE], (10, y + 0.5, h), (0, -0.5, 0), (0, 0, -h), 0.82)

# lutins
for (lx, ly, col) in [(5.2, 6.4, (230, 38, 38)), (7.0, 7.6, (40, 110, 230))]:
    c = ecran((lx, ly, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([c[0] - 0.5 * k, c[1] - 0.22 * k, c[0] + 0.5 * k, c[1] + 0.22 * k], fill=(40, 30, 70, 90))
    d.rounded_rectangle([c[0] - 0.32 * k, c[1] - 1.2 * k, c[0] + 0.32 * k, c[1]], radius=0.3 * k, fill=col + (255,))

# murs bas côté caméra : y = 12 (avec le passage et la barrière) et x = 12
for i in range(N):
    if i == 3:
        # passage de 1,6 au centre de la dalle : montants du mur bas et barrière
        face(tex["MurBas_A"].crop((0, 0, 26, 256)), (6, 12, 1), (0.2, 0, 0), (0, 0, -1), 0.92)
        face(tex["MurBas_A"].crop((486, 0, 512, 256)), (7.8, 12, 1), (0.2, 0, 0), (0, 0, -1), 0.92)
        face(tex[BARR], (6.2, 12, 1), (1.6, 0, 0), (0, 0, -1), 1.0)
        continue
    face(tex[mb(i + 1)], (2 * i, 12, 1), (2, 0, 0), (0, 0, -1), 0.92)
plat(DESSUS, [(0, 12, 1), (6, 12, 1), (6, 12.3, 1), (0, 12.3, 1)])
plat(DESSUS, [(8, 12, 1), (12, 12, 1), (12, 12.3, 1), (8, 12.3, 1)])
for j in range(N):
    face(tex[mb(j + 2)], (12, 2 * j + 2, 1), (0, -2, 0), (0, 0, -1), 0.84)
plat(DESSUS, [(12, 0, 1), (12.3, 0, 1), (12.3, 12.3, 1), (12, 12.3, 1)])

img = img.resize((W // K, H // K), Image.LANCZOS)
img.convert("RGB").save(OUT)
