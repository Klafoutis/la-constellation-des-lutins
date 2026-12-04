import sys
from PIL import Image
E, D, FOND = sys.argv[1], sys.argv[2], tuple(int(v) for v in sys.argv[3].split(','))
def o(n): return Image.open(f'{D}/{E}_{n}.png').convert('RGBA')
sh=Image.new('RGBA',(1100+300, 1150),(60,50,80,255))
y=10
for n in ['MurBas_A','MurBas_B','MurBas_C','MurBas_D']:
    sh.alpha_composite(o(n),(10,y)); y+=266
y=10
for n in ['Barriere','Barriere_B','Barriere_C']:
    bg=Image.new('RGBA',(512,256),FOND+(255,)); bg.alpha_composite(o(n)); sh.alpha_composite(bg,(532,y)); y+=266
x=1060
for n in ['Pilier','Pilier_B']:
    sh.alpha_composite(o(n),(x,10)); x+=140
y=810
for n in ['Bord','Bord_B']:
    sh.alpha_composite(o(n),(532,y)); y+=138
for n in ['Marche','Marche_B']:
    sh.alpha_composite(o(n),(532,y)); y+=74
sh.convert('RGB').save(f'petites_{E}.png')
