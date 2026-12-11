"""Four card-back variants for «Найди пару» (the user disliked the red tower crest, 2026-12-11).
    python Tools/ui/minigame_pairs_backs.py  -> Design/concepts/minigame-pairs/Backs_All.png"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_pairs_concept.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_pairs_concept.py')}
exec(compile(src, 'minigame_pairs_concept.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})
INK2 = (70, 42, 20, 255)
GOLD = (214, 170, 70, 255)
GOLD_D = (150, 104, 36, 255)


def frame(w, h, fill, border):
    c = Image.new('RGBA', (w, h), 0)
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((0, 0, w - 1, h - 1), 18, fill=fill, outline=INK2, width=5)
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=border, width=4)
    return c, d


def back_compass(w, h):
    """1: a compass rose on parchment -- the map table's own sign."""
    c, d = frame(w, h, (236, 214, 168, 255), (176, 130, 60, 255))
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.34
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=GOLD_D, width=4)
    d.ellipse((cx - r * 0.72, cy - r * 0.72, cx + r * 0.72, cy + r * 0.72), outline=(176, 130, 60, 255), width=2)
    for k in range(8):
        a = k * math.pi / 4
        L = r * (1.05 if k % 2 == 0 else 0.62)
        tip = (cx + L * math.sin(a), cy - L * math.cos(a))
        s1 = (cx + r * 0.16 * math.sin(a + math.pi / 2), cy - r * 0.16 * math.cos(a + math.pi / 2))
        s2 = (cx + r * 0.16 * math.sin(a - math.pi / 2), cy - r * 0.16 * math.cos(a - math.pi / 2))
        d.polygon([tip, s1, (cx, cy)], fill=(150, 40, 40, 255) if k == 0 else (90, 60, 34, 255))
        d.polygon([tip, s2, (cx, cy)], fill=(200, 70, 60, 255) if k == 0 else GOLD)
    d.ellipse((cx - 8, cy - 8, cx + 8, cy + 8), fill=GOLD, outline=INK2, width=2)
    return c


def back_seal(w, h):
    """2: blue cloth with a gold lattice and a red wax seal in the middle."""
    c, d = frame(w, h, (52, 84, 140, 255), GOLD)
    for i in range(-h, w + h, 34):
        d.line((i, 14, i + h, h - 14), fill=(72, 108, 168, 255), width=3)
        d.line((i + h, 14, i, h - 14), fill=(72, 108, 168, 255), width=3)
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=GOLD, width=4)
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.24
    blob = [(cx + (r + (6 if k % 2 else 0)) * math.cos(k * math.pi / 8), cy + (r + (6 if k % 2 else 0)) * math.sin(k * math.pi / 8)) for k in range(16)]
    d.polygon(blob, fill=(176, 40, 36, 255), outline=(100, 20, 16, 255))
    d.ellipse((cx - r * 0.7, cy - r * 0.7, cx + r * 0.7, cy + r * 0.7), outline=(230, 120, 100, 255), width=3)
    # a little house on the seal
    hw = r * 0.6
    d.polygon([(cx - hw, cy + hw * 0.1), (cx, cy - hw * 0.8), (cx + hw, cy + hw * 0.1)], fill=(240, 160, 140, 255))
    d.rectangle((cx - hw * 0.65, cy + hw * 0.1, cx + hw * 0.65, cy + hw * 0.75), fill=(240, 160, 140, 255))
    return c


def back_tools(w, h):
    """3: the builder's sign -- a crossed hammer and trowel on green wood."""
    c, d = frame(w, h, (70, 120, 64, 255), GOLD)
    for y in range(16, h - 14, 26):
        d.line((16, y, w - 16, y), fill=(60, 104, 54, 255), width=2)
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=GOLD, width=4)
    cx, cy = w / 2, h / 2
    L = min(w, h) * 0.34
    lay = Image.new('RGBA', (w, h), 0)
    ld = ImageDraw.Draw(lay)
    # hammer
    ld.rounded_rectangle((cx - 6, cy - L, cx + 6, cy + L), 5, fill=(150, 100, 52, 255), outline=INK2, width=3)
    ld.rounded_rectangle((cx - 34, cy - L - 8, cx + 34, cy - L + 22), 6, fill=(170, 176, 186, 255), outline=INK2, width=3)
    hammer = lay.rotate(35, center=(cx, cy), resample=Image.BICUBIC)
    lay2 = Image.new('RGBA', (w, h), 0)
    ld2 = ImageDraw.Draw(lay2)
    ld2.rounded_rectangle((cx - 6, cy + 0, cx + 6, cy + L), 5, fill=(150, 100, 52, 255), outline=INK2, width=3)
    ld2.polygon([(cx, cy - L - 6), (cx + 26, cy - 6), (cx - 26, cy - 6)], fill=(200, 206, 214, 255), outline=INK2)
    trowel = lay2.rotate(-35, center=(cx, cy), resample=Image.BICUBIC)
    c.alpha_composite(trowel)
    c.alpha_composite(hammer)
    return c


def back_roofs(w, h):
    """4: a pattern of little red roofs, like a town seen from above, with a gold frame."""
    c, d = frame(w, h, (240, 224, 190, 255), (176, 130, 60, 255))
    for row, y in enumerate(range(22, h - 20, 30)):
        off = 0 if row % 2 == 0 else 18
        for x in range(18 + off, w - 46, 36):
            d.polygon([(x, y + 10), (x + 14, y - 4), (x + 28, y + 10)], fill=(200, 84, 62, 255))
            d.rectangle((x + 4, y + 10, x + 24, y + 22), fill=(228, 206, 160, 255))
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.26
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(240, 224, 190, 255), outline=GOLD_D, width=5)
    stroked(d, (cx, cy + 2), '?', int(r * 1.3), fill=(214, 160, 60), stroke=(70, 42, 20))
    return c


def main():
    cw, ch = 300, 336
    backs = [('1. Роза ветров', back_compass), ('2. Печать', back_seal), ('3. Молот и мастерок', back_tools), ('4. Крыши и «?»', back_roofs)]
    img = table()
    d = ImageDraw.Draw(img)
    for i, (name, fn) in enumerate(backs):
        x = 300 + i * 440
        place(img, fn(cw, ch), (x, 470))
        stroked(d, (x, 700), name, 40)
    # a small board row of each under it, real card size
    for i, (name, fn) in enumerate(backs):
        x = 300 + i * 440
        b = fn(164, 184)
        place(img, b, (x - 60, 880))
        place(img, b, (x + 60, 880))
    img.convert('RGB').save(OUT + 'Backs_All.png')


main()
