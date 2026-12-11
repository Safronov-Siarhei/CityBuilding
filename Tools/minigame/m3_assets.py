"""The ore match-3's in-game pictures (mini-game 2, 2026-12-11) into Assets/_Project/UI/MiniGame/:
the six approved pieces at 128 px (M3_Stone..M3_Crystal.png, from m3_pieces.py) and the mine wall behind the board
(M3_Mine.jpg, 1280x720, from the 3D render Mine3D_Render.png). Small, in the install.

    python Tools/minigame/m3_assets.py"""
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', '_Project', 'UI', 'MiniGame')
HERE = os.path.dirname(os.path.abspath(__file__))


def load(path, name):
    src = open(path, encoding='utf-8').read()
    src = src.replace('\nmain()\n', '\n').replace("\nif __name__ == '__main__':\n    main()\n", '\n')
    g = {'__name__': name, '__file__': path}
    exec(compile(src, path, 'exec'), g)
    return g


pieces = load(os.path.join(HERE, 'm3_pieces.py'), 'pieces')
for name, base, outline, poly, table in pieces['PIECES']:
    p = pieces['piece'](base, outline, poly, table).resize((128, 128), Image.LANCZOS)
    p.save(os.path.join(OUT, f'M3_{name}.png'), optimize=True)

# the background is the 3D mine render (Tools/blender/m3_mine_bg.py, approved 2026-12-11), scaled down
render = os.path.join(ROOT, 'Design', 'concepts', 'minigame-match3', 'Mine3D_Render.png')
wall = Image.open(render).convert('RGB').resize((1280, 720), Image.LANCZOS)
wall.save(os.path.join(OUT, 'M3_Mine.jpg'), quality=85)
for f in sorted(os.listdir(OUT)):
    if f.startswith('M3_'):
        print(f, os.path.getsize(os.path.join(OUT, f)))
