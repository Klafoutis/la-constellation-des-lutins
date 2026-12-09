# Palette des modèles maison : copie de la texture KayKit Dungeon (CC0) dont la bande grise du bas à droite
# (cases 5 à 7 de la dernière ligne) est remplacée par nos teintes : mousse terne, lichen, bois gobelin (étage 2).
import bpy, os
RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace(chr(92), "/")
src = RACINE + "/unity-project/Assets/ThirdParty/KayKit_Dungeon/dungeon_texture.png"
dst = os.environ.get("PALETTE_LUTINS") or RACINE + "/unity-project/Assets/Modeles/palette_lutins.png"
im = bpy.data.images.load(src)
W, H = im.size
px = list(im.pixels)
def lin(c): return [((x / 255) ** 2.2) if False else x / 255 for x in c]
def case(col, haut, bas):
    # ligne 3 (en bas de l'image) = y pixels 0..255 (Blender : origine en bas)
    for y in range(0, 256):
        t = y / 255  # 0 en bas (sombre), 1 en haut (clair)
        c = [bas[i] + (haut[i] - bas[i]) * t for i in range(3)]
        for x in range(col * 128, col * 128 + 128):
            i = (y * W + x) * 4
            px[i:i + 3] = [v / 255 for v in c]
            px[i + 3] = 1.0
case(5, (128, 140, 92), (52, 70, 42))     # mousse terne (vert olive)
case(6, (150, 156, 118), (78, 88, 64))    # lichen (gris-vert)
case(7, (214, 160, 92), (62, 34, 18))     # bois gobelin : miel clair (récent) -> brun verni (ancien)
out = bpy.data.images.new("palette", W, H)
out.pixels = px
out.filepath_raw = dst; out.file_format = 'PNG'; out.save()
print("OK", dst)
