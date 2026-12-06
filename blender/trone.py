# Trône de pierre sur son estrade (salle du trône vide, étage 1), style KayKit : formes massives à facettes,
# chanfreins francs, peu de triangles ; mousse à facettes (salle abandonnée), un accoudoir écorné.
# Repère Blender : z en haut, face vers -y. Estrade 5 x 3 x 0.3 m centrée sur l'origine ; trône reculé de 0.5 m
# (comme dans le jeu : estrade en z = 7.5, trône en z = 8). Dossier jusqu'à 2.7 m.
# Usage : blender -b --factory-startup -P trone.py -- apercu.png [sortie.fbx]
import sys, os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lib_lutins as L
from lib_lutins import transformer as T, boite as B

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = next((a for a in args if a.endswith(".png")), os.path.dirname(os.path.abspath(__file__)) + "/trone.png")
FBX = next((a for a in args if a.endswith(".fbx")), None)
Y = 0.5   # recul du trône sur l'estrade

L.reset()
racine = L.vide("Trone")
estrade = [B(5.0, 3.0, 0.3, 0.04, (1, 1), True),
           T(B(3.2, 0.5, 0.15, 0.03, (1, 1), True), (0, -1.75, 0))]                   # marche devant
ob_e = L.objet("Estrade", L.fusionner(*estrade), racine); L.plat(ob_e)
L.peindre(ob_e, L.PIERRE_SOMBRE, 0.0, 0.3, clair=0.2, sombre=0.7)

z0 = 0.3
t = [T(B(1.5, 1.1, 0.5, 0.05, (1, 1), True), (0, Y, z0)),                              # socle du siège
     T(B(1.6, 1.2, 0.14, 0.04, (1, 1), True), (0, Y - 0.02, z0 + 0.5)),                 # assise
     T(B(1.6, 0.34, 1.75, 0.05, (0.92, 1), True), (0, Y + 0.45, z0 + 0.64)),            # dossier
     T(B(1.1, 0.3, 0.28, 0.04, (0.55, 1), True), (0, Y + 0.45, z0 + 2.39)),            # fronton du dossier
     T(B(0.3, 0.3, 0.3, 0.03, (0.5, 0.5), True), (0, Y + 0.45, z0 + 2.66))]            # pointe
for s in (-1, 1):
    t.append(T(B(0.26, 1.15, 0.5, 0.04, (1, 1), True), (s * 0.78, Y - 0.02, z0 + 0.62)))   # accoudoir
    t.append(T(B(0.34, 0.34, 0.34, 0.04, (1, 1), True), (s * 0.78, Y - 0.5, z0 + 1.1)))     # pommeau
    t.append(T(B(0.24, 0.42, 2.0, 0.04, (1, 1), True), (s * 0.72, Y + 0.45, z0 + 0.5)))     # montant du dossier
    t.append(T(B(0.32, 0.5, 0.26, 0.04, (0.6, 0.7), True), (s * 0.72, Y + 0.45, z0 + 2.5)))  # chapiteau du montant
t = L.couper_pieces(t, [T(L.boite(0.4, 0.4, 0.4), (0.92, Y - 0.62, z0 + 1.35), (30, 20, 35))])  # pommeau écorné
ob_t = L.objet("Siege", L.fusionner(*t), racine); L.plat(ob_t)
L.peindre(ob_t, L.PIERRE, 0.0, 3.0, clair=0.15, sombre=0.75)

L.mousse_nappes(ob_e, [((-2.0, -1.0), 0.6), ((2.1, 0.9), 0.5), ((1.5, -1.2), 0.35), ((-2.2, 1.1), 0.4)],
                graine=5, epaisseur=0.03, boite=(2.5, 1.5, 0.3), segs=14, rangs=3, facettes=True, coulure=0.2)
L.mousse_nappes(ob_t, [((-0.45, Y - 0.3), 0.35)], graine=9, epaisseur=0.025,
                boite=(0.8, 0.6, z0 + 0.64), segs=12, rangs=3, facettes=True, coulure=0.1)

print("TRIANGLES", L.triangles())
L.apercu(SORTIE, taille=380, vues=2, yaw=35, pitch=30, marge=0.8)
if FBX: L.exporter(FBX)
