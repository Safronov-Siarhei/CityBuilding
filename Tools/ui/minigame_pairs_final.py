"""«Найди пару» play + peek screens with the chosen back: «Корона» (red velvet, gold seal with a crown; the user,
2026-12-11). The homes' face colour moves from red to rose so a face never reads as a back.
    python Tools/ui/minigame_pairs_final.py -> Design/concepts/minigame-pairs/Pairs_C_Crown.png"""
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_pairs_seals.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_pairs_seals.py')}
exec(compile(src, 'minigame_pairs_seals.py', 'exec'), K)
G = K['play'].__globals__          # play/peek live in the concept module's own namespace
for n in ('Cottage', 'Manor'):
    G['KINDS'][n] = (214, 110, 150)
G['card_back'] = K['seal_crown']
a, b = K['play'](), K['peek']()
s = Image.new('RGB', (1920, 540))
s.paste(b.convert('RGB').resize((960, 540)), (0, 0))
s.paste(a.convert('RGB').resize((960, 540)), (960, 0))
ImageDraw.Draw(s).rectangle((958, 0, 961, 540), fill=(20, 12, 6))
s.save(K['OUT'] + 'Pairs_C_Crown.png')
