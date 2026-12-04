import sys
from PIL import Image
E, D = sys.argv[1], sys.argv[2]
seq = sys.argv[3].split(',')
ims=[Image.open(f'{D}/{E}_{n}.png').convert('RGB') for n in seq]
b=Image.new('RGB',(512*len(ims),256))
for i,im in enumerate(ims): b.paste(im,(512*i,0))
b.save(f'bande_{E}.png')
