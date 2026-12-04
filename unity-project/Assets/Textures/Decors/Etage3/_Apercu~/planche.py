import sys
E=sys.argv[1] if len(sys.argv)>1 else 'E4'
D='out' if E=='E4' else 'out'+E[1]
from PIL import Image
names=[E+n for n in ['_Sol_A','_Sol_B','_Mur_A','_Mur_B','_MurBas_A','_Pilier','_Marche','_Bord','_Barriere']]
ims=[Image.open(D+'/'+n+'.png').convert('RGBA') for n in names]
sheet=Image.new('RGBA',(2900,800),(60,50,80,255))
x=10
for im in ims[:6]:
    sheet.alpha_composite(im,(x,10)); x+=im.width+15
y=10
for im in ims[6:]:
    sheet.alpha_composite(im,(x,y)); y+=im.height+15
sheet.save('planche_'+E+'.png')
