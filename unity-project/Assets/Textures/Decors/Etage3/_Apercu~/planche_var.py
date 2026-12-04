import sys
from PIL import Image
E, D = sys.argv[1], sys.argv[2]
sols=[f'{D}/{E}_Sol_{v}.png' for v in ('CDE' if E=='E4' else 'CDEF')]; murs=[f'{D}/{E}_Mur_{v}.png' for v in 'CDEF']
sh=Image.new('RGB',(4*522+10, 512+768+30),(60,50,80))
for i,f in enumerate(sols): sh.paste(Image.open(f).convert('RGB'),(10+i*522,10))
for i,f in enumerate(murs): sh.paste(Image.open(f).convert('RGB'),(10+i*522,532))
sh.save(f'variantes_{E}.png')
