"""The memory-pairs game's pictures (mini-game 4 «Найди пару», the user 2026-12-11; back «Корона» chosen):
  UI/MiniGame/Pairs_Back.png   the card back: red velvet, gold corners, gold wax seal with a crown (256x288)
  UI/MiniGame/Pairs_Inner.png  a white rounded card face, tinted by the building's kind at run time (256x288)
  UI/MiniGame/Pairs_Frame.png  the face's cream rim and ink outline, transparent inside (256x288)
  (UI/MiniGame/Pairs_Table.jpg, the background, is the 3D tavern of Tools/blender/pairs_bg.py tavern, 1920x1080
   rendered and scaled to 1280x720 -- the oak table + parchment was rejected 2026-12-11)
    python Tools/minigame/pairs_assets.py"""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
UIDIR = os.path.join(HERE, '..', 'ui')
src = open(os.path.join(UIDIR, 'minigame_pairs_seals.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(UIDIR, 'minigame_pairs_seals.py')}
exec(compile(src, 'minigame_pairs_seals.py', 'exec'), K)
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'UI', 'MiniGame') + '/'
CW, CH = 256, 288

K['seal_crown'](CW, CH).save(OUT + 'Pairs_Back.png')

inner = Image.new('RGBA', (CW, CH), 0)
d = ImageDraw.Draw(inner)
d.rounded_rectangle((10, 10, CW - 11, CH - 11), 14, fill=(214, 214, 214, 255))
glow = Image.new('RGBA', (CW, CH), 0)
ImageDraw.Draw(glow).ellipse((CW * 0.1, CH * 0.12, CW * 0.9, CH * 0.8), fill=(255, 255, 255, 255))
glow = glow.filter(ImageFilter.GaussianBlur(26))
mask = inner.getchannel('A')
lit = Image.alpha_composite(inner, Image.composite(glow, Image.new('RGBA', (CW, CH), 0), mask))
lit.putalpha(mask)
lit.save(OUT + 'Pairs_Inner.png')

frame = Image.new('RGBA', (CW, CH), 0)
d = ImageDraw.Draw(frame)
d.rounded_rectangle((0, 0, CW - 1, CH - 1), 20, fill=(250, 238, 210, 255), outline=(70, 42, 20, 255), width=6)
hole = Image.new('L', (CW, CH), 255)
ImageDraw.Draw(hole).rounded_rectangle((10, 10, CW - 11, CH - 11), 14, fill=0)
a = frame.getchannel('A')
frame.putalpha(Image.composite(a, Image.new('L', (CW, CH), 0), hole))
frame.save(OUT + 'Pairs_Frame.png')

for n in ('Pairs_Back.png', 'Pairs_Inner.png', 'Pairs_Frame.png', 'Pairs_Table.jpg'):
    print(n, os.path.getsize(OUT + n))
