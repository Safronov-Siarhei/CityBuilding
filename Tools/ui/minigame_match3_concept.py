"""Concept for mini-game 2, ore match-3 (the user, 2026-12-11): 2D ore icons on a mine board; matches give points
(long rows, cascades, costly ore worth more) that fill a scale -- a full scale = +1 crystal, the next one longer; a
time bar drains by itself, every match tops it up, it drains faster as the run goes; more ore kinds come in over time;
no special pieces for now. Reuses the drawing kit of minigame_td_concept.py and the game's HUD skin pieces.

    python Tools/ui/minigame_match3_concept.py
writes Design/concepts/minigame-match3/M3_A_Play.png."""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_td_concept.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_td_concept.py')}
exec(compile(src, 'minigame_td_concept.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})
W, H = 1920, 1080
OUT3 = R + 'Design/concepts/minigame-match3/'
os.makedirs(OUT3, exist_ok=True)
SKIN = R + 'Assets/_Project/Resources/HudSkins/Classic/'
ICONS = UI + 'Icons/'
ORES = ['M3_Stone', 'M3_Coal', 'M3_Copper', 'M3_Iron', 'M3_Gold', 'M3_Crystal']
PIECES = R + 'Design/concepts/minigame-match3/pieces/'
rnd = random.Random(7)


def mine():
    """A dark mine wall: stone blocks, two timber frames, warm lantern light."""
    img = Image.new('RGBA', (W, H), (46, 36, 30, 255))
    d = ImageDraw.Draw(img)
    for y in range(-20, H, 70):
        off = rnd.randint(0, 90)
        for x in range(-off, W, 140):
            c = rnd.randint(52, 74)
            d.rounded_rectangle((x + 4, y + 4, x + 136, y + 66), 14, fill=(c, c - 8, c - 16, 255))
    img = img.filter(ImageFilter.GaussianBlur(2))
    d = ImageDraw.Draw(img)
    for x in (250, 1670):
        d.rectangle((x - 30, 0, x + 30, H), fill=(92, 60, 32, 255))
        d.rectangle((x - 30, 0, x - 18, H), fill=(120, 82, 44, 255))
    d.rectangle((0, 150, W, 200), fill=(92, 60, 32, 255))
    glow = Image.new('RGBA', (W, H), 0)
    g = ImageDraw.Draw(glow)
    for c in ((250, 300), (1670, 300)):
        g.ellipse((c[0] - 260, c[1] - 260, c[0] + 260, c[1] + 260), fill=(255, 170, 60, 70))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(90)))
    d = ImageDraw.Draw(img)
    for c in ((250, 300), (1670, 300)):
        d.rounded_rectangle((c[0] - 22, c[1] - 34, c[0] + 22, c[1] + 34), 8, fill=(255, 214, 120, 255), outline=(60, 36, 16, 255), width=5)
    img.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, 60)))
    return img


def skin(name, size):
    return Image.open(SKIN + name + '.png').convert('RGBA').resize(size, Image.LANCZOS)


def fit(name, size):
    p = pic(PIECES + name + '.png', height=int(size))
    if p.width > size:
        p = pic(PIECES + name + '.png', width=int(size))
    return p


def board(img, x0, y0, cell, n, kinds, grid):
    d = ImageDraw.Draw(img)
    pad = 22
    box = (x0 - pad, y0 - pad, x0 + cell * n + pad, y0 + cell * n + pad)
    shadow_box(img, box, 30, 18, 170)
    d.rounded_rectangle(box, 30, fill=(110, 70, 36, 255))
    d.rounded_rectangle((box[0] + 8, box[1] + 8, box[2] - 8, box[3] - 8), 24, fill=(70, 44, 22, 255))
    for r in range(n):
        for c in range(n):
            x, y = x0 + c * cell, y0 + r * cell
            shade = (88, 60, 34, 255) if (r + c) % 2 == 0 else (78, 52, 28, 255)
            d.rounded_rectangle((x + 3, y + 3, x + cell - 3, y + cell - 3), 12, fill=shade)
            k = grid[r][c]
            if k is None:
                continue
            put(img, fit(ORES[k], cell * 0.84), (x + cell / 2, y + cell / 2))


def play():
    img = mine()
    d = ImageDraw.Draw(img)
    n, cell = 8, 88
    x0, y0 = (W - n * cell) // 2, 150
    kinds = 5
    grid = [[rnd.randrange(kinds) for _ in range(n)] for _ in range(n)]
    # a match being made: three copper in row 4 flash, a swap hint on row 2
    for c in (2, 3, 4):
        grid[4][c] = 2
    board(img, x0, y0, cell, n, kinds, grid)
    # the matched three glow
    glow = Image.new('RGBA', (W, H), 0)
    ImageDraw.Draw(glow).rounded_rectangle((x0 + 2 * cell, y0 + 4 * cell, x0 + 5 * cell, y0 + 5 * cell), 20, fill=(255, 236, 150, 150))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(14)))
    for c in (2, 3, 4):
        put(img, fit('M3_Copper', cell * 0.9), (x0 + c * cell + cell / 2, y0 + 4 * cell + cell / 2))
    stroked(d, (x0 + 3.5 * cell, y0 + 4 * cell - 18), '+30', 46, fill=(255, 236, 150))
    stroked(d, (x0 + 6 * cell, y0 + 6.3 * cell), 'Цепочка ×2!', 44, fill=(255, 200, 80), stroke=(70, 30, 6))

    # the TIME BAR across the top of the board: drains by itself, matches top it up
    tb = (x0 - 10, 86, x0 + n * cell + 10, 126)
    shadow_box(img, tb, 20, 8, 140)
    d.rounded_rectangle(tb, 20, fill=(40, 24, 12, 255))
    k = 0.62
    d.rounded_rectangle((tb[0] + 6, tb[1] + 6, tb[0] + 6 + (tb[2] - tb[0] - 12) * k, tb[3] - 6), 14, fill=(120, 200, 70, 255))
    d.rounded_rectangle((tb[0] + 6, tb[1] + 6, tb[0] + 6 + (tb[2] - tb[0] - 12) * k, tb[1] + 16), 8, fill=(170, 230, 120, 255))
    stroked(d, ((tb[0] + tb[2]) // 2, (tb[1] + tb[3]) // 2), 'Время', 26)
    # the hourglass mark at its left end
    hx, hy = tb[0] - 4, (tb[1] + tb[3]) // 2
    round_button(img, (hx, hy), 34, (214, 160, 60))
    d.polygon([(hx - 14, hy - 18), (hx + 14, hy - 18), (hx, hy), (hx + 14, hy + 18), (hx - 14, hy + 18), (hx, hy)], fill=(70, 40, 18))

    # the POINTS SCALE on the left: fills up -> +1 crystal, the next one longer
    sx, top, bot = x0 - 150, 210, 780
    shadow_box(img, (sx - 34, top, sx + 34, bot), 34, 10, 150)
    d.rounded_rectangle((sx - 34, top, sx + 34, bot), 34, fill=(40, 24, 12, 255))
    f = 0.7
    d.rounded_rectangle((sx - 26, bot - 8 - (bot - top - 16) * f, sx + 26, bot - 8), 26, fill=(150, 90, 230, 255))
    d.rounded_rectangle((sx - 26, bot - 8 - (bot - top - 16) * f, sx - 12, bot - 8), 8, fill=(190, 150, 250, 255))
    put(img, pic(CRYSTAL, height=110), (sx, top - 40))
    stroked(d, (sx, top + 16), '+1', 34)
    stroked(d, (sx, bot + 40), '840 / 1200', 28)
    stroked(d, (sx, bot + 80), 'очков', 24)

    # HUD: the menu top left (as the other mini-game), crystals won top right, the points in the middle top
    menu = skin('round_main', (96, 96))
    put(img, menu, (70, 70))
    put(img, pic(UI + 'Glyphs/Hud_Menu.png', height=50), (70, 72))
    chip = skin('chip', (190, 66))
    put(img, chip, (W - 150, 70))
    put(img, pic(CRYSTAL, height=48), (W - 200, 70))
    d.text((W - 160, 72), '3', font=font(38), fill=(60, 36, 16), anchor='lm')
    stroked(d, (W // 2, 44), '12 450', 48)

    # on the right: the ore kinds now in play, the next one coming
    rx = x0 + n * cell + 150
    stroked(d, (rx, 240), 'Руда', 34)
    for i in range(6):
        y = 300 + i * 84
        p = fit(ORES[i], 70)
        if i >= kinds:
            p = p.convert('LA').convert('RGBA')
            a = p.getchannel('A').point(lambda v: v // 3)
            p.putalpha(a)
        put(img, p, (rx, y))
    stroked(d, (rx, 300 + 5 * 84 + 52), 'скоро', 24, fill=(200, 190, 170))

    caption(img, ['Концепт «Три в ряд»: сверху полоска времени -- сама тает, каждый ряд добавляет время.',
                  'Очки заполняют шкалу слева: полная = +1 кристалл, следующая длиннее. Длинные ряды,',
                  'цепочки и дорогая руда дают больше. Справа виды руды: со временем добавляются новые.'])
    return img


play().convert('RGB').save(OUT3 + 'M3_B_Play_Pieces.png')
print('written', OUT3)
