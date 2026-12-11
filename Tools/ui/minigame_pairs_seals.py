"""Four seal card backs for «Найди пару» (the user: the seal, but another look, 2026-12-11).
    python Tools/ui/minigame_pairs_seals.py -> Design/concepts/minigame-pairs/Seals_All.png"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_pairs_backs.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_pairs_backs.py')}
exec(compile(src, 'minigame_pairs_backs.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})


def wax(c, cx, cy, r, col, dark, light):
    """A wax blob with a soft rim, a pressed ring and a shine."""
    lay = Image.new('RGBA', c.size, 0)
    d = ImageDraw.Draw(lay)
    pts = []
    for k in range(28):
        a = k * 2 * math.pi / 28
        rr = r * (1.0 + 0.07 * math.sin(k * 2.3) + 0.04 * math.cos(k * 5.1))
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    sh = Image.new('RGBA', c.size, 0)
    ImageDraw.Draw(sh).polygon([(x + 4, y + 6) for x, y in pts], fill=(0, 0, 0, 110))
    c.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5)))
    d.polygon(pts, fill=col, outline=dark)
    d.ellipse((cx - r * 0.74, cy - r * 0.74, cx + r * 0.74, cy + r * 0.74), fill=dark)
    d.ellipse((cx - r * 0.68, cy - r * 0.68, cx + r * 0.68, cy + r * 0.68), fill=col)
    d.ellipse((cx - r * 0.62, cy - r * 0.62, cx + r * 0.62, cy + r * 0.62), outline=light, width=2)
    c.alpha_composite(lay)
    shine = Image.new('RGBA', c.size, 0)
    ImageDraw.Draw(shine).ellipse((cx - r * 0.7, cy - r * 0.85, cx - r * 0.1, cy - r * 0.45), fill=(255, 255, 255, 90))
    c.alpha_composite(shine.filter(ImageFilter.GaussianBlur(4)))
    return ImageDraw.Draw(c)


def corners(d, w, h, col):
    for (x, y, sx, sy) in ((22, 22, 1, 1), (w - 23, 22, -1, 1), (22, h - 23, 1, -1), (w - 23, h - 23, -1, -1)):
        d.line((x, y, x + sx * 34, y), fill=col, width=4)
        d.line((x, y, x, y + sy * 34), fill=col, width=4)
        d.ellipse((x + sx * 8 - 5, y + sy * 8 - 5, x + sx * 8 + 5, y + sy * 8 + 5), fill=col)


def seal_crown(w, h):
    """A: deep red velvet, gold corner fittings, a GOLD seal with a crown."""
    c, d = frame(w, h, (128, 30, 34, 255), GOLD)
    for y in range(16, h - 14, 6):
        d.line((16, y, w - 16, y), fill=(118, 26, 30, 255), width=2)
    corners(d, w, h, GOLD)
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.27
    d = wax(c, cx, cy, r, (222, 176, 72, 255), (150, 104, 36, 255), (255, 226, 150, 255))
    k = r * 0.5
    d.polygon([(cx - k, cy + k * 0.5), (cx - k, cy - k * 0.4), (cx - k * 0.5, cy), (cx, cy - k * 0.7), (cx + k * 0.5, cy),
               (cx + k, cy - k * 0.4), (cx + k, cy + k * 0.5)], fill=(150, 104, 36, 255))
    for x in (cx - k, cx, cx + k):
        y = cy - k * 0.4 if x != cx else cy - k * 0.7
        d.ellipse((x - 5, y - 9, x + 5, y + 1), fill=(150, 104, 36, 255))
    return c


def seal_castle(w, h):
    """B: dark green leather with stitching, a RED seal with a castle gate."""
    c, d = frame(w, h, (44, 86, 60, 255), (200, 170, 110, 255))
    for i in range(24, w - 22, 14):
        d.line((i, 22, i + 6, 22), fill=(200, 180, 130, 255), width=2)
        d.line((i, h - 23, i + 6, h - 23), fill=(200, 180, 130, 255), width=2)
    for j in range(24, h - 22, 14):
        d.line((22, j, 22, j + 6), fill=(200, 180, 130, 255), width=2)
        d.line((w - 23, j, w - 23, j + 6), fill=(200, 180, 130, 255), width=2)
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.27
    d = wax(c, cx, cy, r, (178, 36, 32, 255), (110, 18, 16, 255), (236, 120, 100, 255))
    k = r * 0.48
    col = (110, 18, 16, 255)
    d.rectangle((cx - k, cy - k * 0.4, cx + k, cy + k * 0.7), fill=col)
    for i in range(4):
        bx = cx - k + i * (2 * k) / 3.5
        d.rectangle((bx, cy - k * 0.75, bx + k * 0.32, cy - k * 0.4), fill=col)
    d.pieslice((cx - k * 0.35, cy - k * 0.1, cx + k * 0.35, cy + k * 0.6), 180, 360, fill=(178, 36, 32, 255))
    d.rectangle((cx - k * 0.35, cy + k * 0.25, cx + k * 0.35, cy + k * 0.7), fill=(178, 36, 32, 255))
    return c


def seal_ribbon(w, h):
    """C: navy cloth crossed by a gold ribbon, a RED seal with a house on the ribbon's knot."""
    c, d = frame(w, h, (40, 56, 104, 255), GOLD)
    d.rectangle((w / 2 - 16, 14, w / 2 + 16, h - 14), fill=(214, 170, 70, 255))
    d.rectangle((14, h / 2 - 16, w - 14, h / 2 + 16), fill=(214, 170, 70, 255))
    d.line((w / 2 - 10, 14, w / 2 - 10, h - 14), fill=(240, 206, 120, 255), width=3)
    d.line((14, h / 2 - 10, w - 14, h / 2 - 10), fill=(240, 206, 120, 255), width=3)
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=GOLD, width=4)
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.25
    d = wax(c, cx, cy, r, (178, 36, 32, 255), (110, 18, 16, 255), (236, 120, 100, 255))
    k = r * 0.5
    col = (110, 18, 16, 255)
    d.polygon([(cx - k, cy), (cx, cy - k * 0.85), (cx + k, cy)], fill=col)
    d.rectangle((cx - k * 0.7, cy, cx + k * 0.7, cy + k * 0.75), fill=col)
    d.rectangle((cx - k * 0.18, cy + k * 0.3, cx + k * 0.18, cy + k * 0.75), fill=(178, 36, 32, 255))
    return c


def seal_wood(w, h):
    """D: an oak board with iron bands, a BLUE-violet seal with a crystal (the game's prize)."""
    c, d = frame(w, h, (138, 92, 52, 255), (90, 60, 30, 255))
    for x in range(14, w - 14, 30):
        d.line((x, 14, x, h - 14), fill=(112, 74, 40, 255), width=3)
    for y in (h * 0.22, h * 0.78):
        d.rectangle((14, y - 12, w - 14, y + 12), fill=(96, 100, 110, 255))
        for x in (30, w - 30):
            d.ellipse((x - 5, y - 5, x + 5, y + 5), fill=(170, 176, 186, 255))
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=(90, 60, 30, 255), width=4)
    cx, cy, r = w / 2, h / 2, min(w, h) * 0.27
    d = wax(c, cx, cy, r, (120, 70, 190, 255), (70, 36, 120, 255), (200, 160, 250, 255))
    k = r * 0.52
    col = (70, 36, 120, 255)
    d.polygon([(cx, cy - k), (cx + k * 0.55, cy - k * 0.25), (cx + k * 0.38, cy + k * 0.8), (cx - k * 0.38, cy + k * 0.8),
               (cx - k * 0.55, cy - k * 0.25)], fill=col)
    d.line((cx, cy - k, cx, cy + k * 0.8), fill=(150, 100, 220, 255), width=2)
    return c


def main():
    cw, ch = 300, 336
    backs = [('А. Корона', seal_crown), ('Б. Замок', seal_castle), ('В. Лента', seal_ribbon), ('Г. Кристалл', seal_wood)]
    img = table()
    d = ImageDraw.Draw(img)
    for i, (name, fn) in enumerate(backs):
        x = 300 + i * 440
        place(img, fn(cw, ch), (x, 470))
        stroked(d, (x, 700), name, 40)
    for i, (name, fn) in enumerate(backs):
        x = 300 + i * 440
        b = fn(164, 184)
        place(img, b, (x - 88, 880))
        place(img, b, (x + 88, 880))
    img.convert('RGB').save(OUT + 'Seals_All.png')


main()
