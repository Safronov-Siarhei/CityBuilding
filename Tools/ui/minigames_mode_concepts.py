"""Concepts for a «Мини-игры» MODE on the modes screen (the user, 2026-12-10: «сделать эти миниигры как отдельный режим,
чтобы игрок легче находил его в логичном месте»). A seventh banner in the row, in the other banners' rich style, with
three emblem variants: А dice, Б a target with an arrow, В a tower piece on a chequered board. Draws on the row concept
the user approved (Design/ui/ModeWheel_3_Row.png), banner art from make_mode_banners.py via mode_wheel_concepts.py.

    python Tools/ui/minigames_mode_concepts.py
writes Design/ui/MiniGamesMode_Emblems.png and Design/ui/MiniGamesMode_Row_<A|B|C>.png."""
import os
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
SHOT = os.path.join(ROOT, 'Design', 'ui', 'ModeWheel_3_Row.png')

src = open(os.path.join(HERE, 'mode_wheel_concepts.py'), encoding='utf-8').read()
src = src.replace('\nmain()\n', '\n')
W = {'__name__': 'wheel', '__file__': os.path.join(HERE, 'mode_wheel_concepts.py')}
sys.argv = [sys.argv[0], SHOT]
exec(compile(src, 'mode_wheel_concepts.py', 'exec'), W)
B, p, SS = W['B'], W['p'], W['SS']
OUT = W['OUT']
IVORY, PIP, RED, CREAM, GOLD, GOLD_HI = (250, 242, 222, 255), (63, 34, 16, 255), (196, 52, 44, 255), (250, 238, 206, 255), (224, 168, 58, 255), (246, 207, 115, 255)


def dice(d, cx, cy, ink):
    """А «Кости»: two dice, one tilted behind the other."""
    def die(x, y, s, angle, pips):
        import math
        c, s_ = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        def rp(dx, dy):
            return (x + dx * c - dy * s_, y + dx * s_ + dy * c)
        sq = [rp(-s, -s), rp(s, -s), rp(s, s), rp(-s, s)]
        d.polygon([p(*q) for q in [(a + 4, b + 6) for a, b in sq]], fill=(47, 26, 12, 255))
        d.polygon([p(*q) for q in sq], fill=ink)
        inner = [rp(-s + 5, -s + 5), rp(s - 5, -s + 5), rp(s - 5, s - 5), rp(-s + 5, s - 5)]
        d.polygon([p(*q) for q in inner], fill=IVORY)
        for px, py in pips:
            qx, qy = rp(px * s * 0.5, py * s * 0.5)
            r = s * 0.17
            d.ellipse([p(qx - r, qy - r), p(qx + r, qy + r)], fill=RED if len(pips) == 1 else PIP)
    die(cx - 22, cy - 14, 30, -16, [(-1, -1), (0, 0), (1, 1)])
    die(cx + 24, cy + 18, 30, 12, [(-1, -1), (1, -1), (0, 0), (-1, 1), (1, 1)])


def target(d, cx, cy, ink):
    """Б «Мишень»: a straw target in red rings with an arrow in the gold."""
    for r, col in ((62, ink), (57, IVORY), (45, RED), (33, IVORY), (21, RED), (10, GOLD)):
        d.ellipse([p(cx - r, cy - r), p(cx + r, cy + r)], fill=col)
    d.line([p(cx + 4, cy - 2), p(cx + 64, cy - 56)], fill=ink, width=7 * SS)
    for k in (0, 1, 2):
        bx, by = cx + 50 + k * 6, cy - 44 - k * 6
        d.polygon([p(bx, by), p(bx + 2, by - 18), p(bx + 10, by - 12)], fill=RED)
        d.polygon([p(bx, by), p(bx + 18, by - 2), p(bx + 12, by - 10)], fill=RED)
    d.ellipse([p(cx - 5, cy - 5), p(cx + 5, cy + 5)], fill=ink)


def tower_board(d, cx, cy, ink):
    """В «Башенка на доске»: a game piece shaped as a tower on a chequered board seen a little from above."""
    # a 5 x 2 chequered board, sheared a little so it reads as lying flat
    n, s, h = 5, 18, 13
    x0, y0 = cx - n * s / 2 - 6, cy + 10
    sh = lambda x, y: p(x + (y - y0) * 0.6, y)
    d.polygon([sh(x0 - 4, y0 - 4), sh(x0 + n * s + 4, y0 - 4), sh(x0 + n * s + 4, y0 + 2 * h + 4), sh(x0 - 4, y0 + 2 * h + 4)], fill=ink)
    for i in range(n):
        for k in range(2):
            col = CREAM if (i + k) % 2 else (150, 104, 58, 255)
            d.polygon([sh(x0 + i * s, y0 + k * h), sh(x0 + (i + 1) * s, y0 + k * h),
                       sh(x0 + (i + 1) * s, y0 + (k + 1) * h), sh(x0 + i * s, y0 + (k + 1) * h)], fill=col)
    # the piece: a rook-like tower with merlons, in gold
    d.rounded_rectangle([p(cx - 22, cy + 8), p(cx + 22, cy + 20)], radius=4 * SS, fill=ink)
    d.polygon([p(cx - 15, cy + 10), p(cx - 11, cy - 34), p(cx + 11, cy - 34), p(cx + 15, cy + 10)], fill=ink)
    d.polygon([p(cx - 11, cy + 6), p(cx - 8, cy - 30), p(cx + 8, cy - 30), p(cx + 11, cy + 6)], fill=GOLD)
    d.rectangle([p(cx - 20, cy - 46), p(cx + 20, cy - 32)], fill=ink)
    for mx in (-16, -3, 10):
        d.rectangle([p(cx + mx, cy - 58), p(cx + mx + 7, cy - 44)], fill=ink)
    d.rectangle([p(cx - 16, cy - 43), p(cx + 16, cy - 35)], fill=GOLD_HI)
    d.rectangle([p(cx - 3, cy - 22), p(cx + 3, cy - 10)], fill=ink)


CLOTH = ((176, 52, 96, 255), (98, 24, 52, 255), B['GOLD_HI'], W['WOOD'] if 'WOOD' in W else B['MODES']['Sandbox'][3], B['MODES']['Sandbox'][4], False)
VARIANTS = [('A', 'Кости', dice), ('B', 'Мишень', target), ('C', 'Башенка на доске', tower_board)]
cards = {}
for key, _, emblem in VARIANTS:
    B['shield_crest'] = emblem
    B['banner']('MiniGames' + key, CLOTH)
    cards[key] = W['card']('MiniGames' + key, 'Мини-игры', 'Энергия: 3', False)

# the three banners side by side
sheet = Image.new('RGBA', (3 * 420 + 40, 800), (44, 36, 46, 255))
d = ImageDraw.Draw(sheet)
for j, (key, name, _) in enumerate(VARIANTS):
    sheet.alpha_composite(cards[key].resize((380, 660), Image.LANCZOS), (40 + j * 420, 30))
    d.text((230 + j * 420, 740), f'{"АБВ"[j]}. {name}', font=W['font'](40), fill=(255, 230, 190, 255), anchor='mm')
sheet.convert('RGB').save(os.path.join(OUT, 'MiniGamesMode_Emblems.png'))

# the row with the new banner after «Нашествие», centred (it is the picked one)
shot = Image.open(SHOT).convert('RGBA')
bg = W['background'](shot)
# paint out the shot's own dots, motto and caption (the row draws its own dots; the motto is the mini-games')
import cv2
import numpy as np
arr = np.array(bg.convert('RGB'))[:, :, ::-1].copy()
mask = np.zeros(arr.shape[:2], np.uint8)
cv2.rectangle(mask, (430, 566), (910, 634), 255, -1)
cv2.rectangle(mask, (10, 540), (570, 626), 255, -1)
arr = cv2.inpaint(arr, mask, 9, cv2.INPAINT_TELEA)
bg = Image.fromarray(arr[:, :, ::-1]).convert('RGBA')
base = [W['card'](*m) for m in W['MODES']]
for key, name, _ in VARIANTS:
    row_cards = base[:4] + [cards[key]] + base[4:]
    img = W['row'](bg, shot, row_cards, 4, title=('Мини-игры — седьмое знамя', f'эмблема «{name}»'))
    ImageDraw.Draw(img).text((671, 616), 'Новая игра каждый день', font=W['font'](24), fill=(255, 246, 226, 255),
                             anchor='mm', stroke_width=3, stroke_fill=(40, 22, 10, 255))
    img.convert('RGB').save(os.path.join(OUT, f'MiniGamesMode_Row_{key}.png'))
print('written to', OUT)
