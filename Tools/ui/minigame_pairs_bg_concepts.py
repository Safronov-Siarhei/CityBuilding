"""«Найди пару» on three rendered backgrounds (Tools/blender/pairs_bg.py; the oak table + parchment rejected 2026-12-11):
the play screen with the «Корона» back over each.
    python Tools/ui/minigame_pairs_bg_concepts.py <tavern.png> <square.png> <royal.png>
writes Design/concepts/minigame-pairs/Bg_*.png and Bg_All.png."""
import os
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_pairs_seals.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_pairs_seals.py')}
exec(compile(src, 'minigame_pairs_seals.py', 'exec'), K)
G = K['play'].__globals__
for n in ('Cottage', 'Manor'):
    G['KINDS'][n] = (214, 110, 150)
G['card_back'] = K['seal_crown']
names = [('Bg_A_Tavern', 'А. Таверна'), ('Bg_B_Square', 'Б. Площадь'), ('Bg_C_Royal', 'В. Королевский стол')]
shots = []
for path, (out, label) in zip(sys.argv[1:4], names):
    bg = Image.open(path).convert('RGBA').resize((1920, 1080), Image.LANCZOS)
    G['table'] = lambda bg=bg: bg.copy()
    img = G['play']()
    img.convert('RGB').save(G['OUT'] + out + '.png')
    shots.append((img, label))
s = Image.new('RGB', (1920, 1620), (20, 12, 6))
d = ImageDraw.Draw(s)
for i, (img, label) in enumerate(shots):
    x, y = (i % 2) * 960, (i // 2) * 540
    s.paste(img.convert('RGB').resize((960, 540)), (x, y))
    G['stroked'](d, (x + 480, y + 510), label, 40)
s.paste(Image.new('RGB', (960, 540), (20, 12, 6)), (960, 540))
s.crop((0, 0, 1920, 1080)).save(G['OUT'] + 'Bg_All.png')
