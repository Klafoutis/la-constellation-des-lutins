import sys
from PIL import Image
D, E = sys.argv[1], sys.argv[2]
def o(n): return Image.open(f'{D}/{E}_{n}.png').convert('RGBA')
fond=(60,46,36)
a=Image.new('RGB',(6*522+10,512+768+30),fond)
for i,v in enumerate('ABCDEF'):
    a.paste(o('Sol_'+v).convert('RGB'),(10+i*522,10)); a.paste(o('Mur_'+v).convert('RGB'),(10+i*522,532))
a.save(f'planche_{E}_grands.png')
b=Image.new('RGB',(4*522+10+2*138, 256*2+128*2+64*2+80),fond)
for i,v in enumerate('ABCD'): b.paste(o('MurBas_'+v).convert('RGB'),(10+i*522,10))
for i,v in enumerate(['', '_B', '_C']):
    im=o('Barriere'+v); bg=Image.new('RGBA',im.size,(150,120,90,255)); bg.alpha_composite(im); b.paste(bg.convert('RGB'),(10+i*522,276))
for i,v in enumerate(['', '_B']):
    b.paste(o('Bord'+v).convert('RGB'),(10+i*522,542)); b.paste(o('Marche'+v).convert('RGB'),(10+i*522,680))
    b.paste(o('Pilier'+v).convert('RGB').resize((128,768)).crop((0,0,128,700)),(10+4*522+i*138,10))
b.save(f'planche_{E}_petites.png')
