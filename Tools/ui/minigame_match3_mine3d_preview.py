"""Preview (2026-12-11): the 3D mine render (Tools/blender/m3_mine_bg.py) behind the match-3 board, HUD and the «Колба»
scale, as the screen will look. Writes Design/concepts/minigame-match3/Mine3D_Game.png.

    python Tools/ui/minigame_match3_mine3d_preview.py"""
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
_p = os.path.join(HERE, 'minigame_match3_bar_concepts.py')
_src = open(_p, encoding='utf-8').read().replace('\nmain()\n', '\n')
_K = {'__name__': 'barkit', '__file__': _p}
exec(compile(_src, _p, 'exec'), _K)
globals().update({k: v for k, v in _K.items() if not k.startswith('__')})

img = Image.open(OUT3 + 'Mine3D_Render.png').convert('RGBA')
common(img)
bar_glass(img)
img.convert('RGB').save(OUT3 + 'Mine3D_Game.png')
print('written')
