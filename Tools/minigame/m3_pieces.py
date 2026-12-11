"""The ore match-3's pieces (mini-game 2, 2026-12-11): six faceted 2D gems, each with its OWN colour AND shape so they
read at a glance on a phone -- stone (grey square block), coal (near-black octagon), copper (orange triangle), iron
(steel-blue hexagon), gold (yellow rhombus), crystal (purple tall gem). Drawn with PIL at 4x and scaled down: a
bevelled rim of facets lit from the top left, a flat table in the middle, a dark outline, a sparkle.

    python Tools/minigame/m3_pieces.py [out_dir]
writes <out_dir>/M3_<Name>.png (256 px) and Design/concepts/minigame-match3/M3_Pieces.png (the approval sheet)."""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SIZE = 256
SS = 4
LIGHT = (-0.6, -0.8)   # from the top left (screen y down)


def regular(n, r, rot=0.0, sx=1.0, sy=1.0):
    return [(math.cos(rot + 2 * math.pi * i / n) * r * sx, math.sin(rot + 2 * math.pi * i / n) * r * sy) for i in range(n)]


PIECES = [
    # name, base colour, outline, outer polygon (unit, centre 0), table scale
    ('Stone', (150, 150, 158), (60, 60, 70), [(-0.78, -0.62), (-0.62, -0.78), (0.62, -0.78), (0.78, -0.62),
                                             (0.78, 0.62), (0.62, 0.78), (-0.62, 0.78), (-0.78, 0.62)], 0.62),
    ('Coal', (58, 60, 72), (14, 14, 20), regular(8, 0.86, math.pi / 8), 0.58),
    ('Copper', (230, 120, 50), (110, 46, 14), [(0, -0.9), (0.9, 0.72), (-0.9, 0.72)], 0.5),
    ('Iron', (110, 150, 196), (36, 54, 86), regular(6, 0.88, 0), 0.58),
    ('Gold', (250, 204, 52), (130, 84, 10), [(0, -0.92), (0.8, 0), (0, 0.92), (-0.8, 0)], 0.52),
    ('Crystal', (168, 92, 236), (64, 24, 110), [(0, -0.96), (0.5, -0.5), (0.5, 0.5), (0, 0.96), (-0.5, 0.5), (-0.5, -0.5)], 0.5),
]


def mix(c, k):
    """k > 0 towards white, k < 0 towards black."""
    if k >= 0:
        return tuple(round(v + (255 - v) * k) for v in c)
    return tuple(round(v * (1 + k)) for v in c)


def piece(base, outline, poly, table):
    n = SIZE * SS
    img = Image.new('RGBA', (n, n), 0)
    d = ImageDraw.Draw(img)
    r = n * 0.5 * 0.96
    cx = cy = n / 2
    # centre the shape's centroid a touch low for triangles: use the bbox middle
    xs = [p[0] for p in poly]
    ys = [p[1] for p in poly]
    ox, oy = -(max(xs) + min(xs)) / 2, -(max(ys) + min(ys)) / 2
    outer = [(cx + (x + ox) * r, cy + (y + oy) * r) for x, y in poly]
    inner = [(cx + (x + ox) * r * table, cy + (y + oy) * r * table - n * 0.02) for x, y in poly]
    # a soft drop shadow
    sh = Image.new('RGBA', (n, n), 0)
    ImageDraw.Draw(sh).polygon([(x + n * 0.02, y + n * 0.035) for x, y in outer], fill=(0, 0, 0, 120))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(n * 0.02)))
    d = ImageDraw.Draw(img)
    # the outline
    d.polygon(outer, fill=outline + (255,))
    grow = [(cx + (x - cx) * 0.93, cy + (y - cy) * 0.93) for x, y in outer]
    # the bevel facets, lit by their outward normal
    m = len(poly)
    for i in range(m):
        a, b = grow[i], grow[(i + 1) % m]
        ia, ib = inner[i], inner[(i + 1) % m]
        ex, ey = b[0] - a[0], b[1] - a[1]
        nx, ny = ey, -ex
        ln = math.hypot(nx, ny) or 1
        nx, ny = nx / ln, ny / ln
        # make the normal point outwards
        mx, my = (a[0] + b[0]) / 2 - cx, (a[1] + b[1]) / 2 - cy
        if nx * mx + ny * my < 0:
            nx, ny = -nx, -ny
        lit = -(nx * LIGHT[0] + ny * LIGHT[1])      # 1 facing the light, -1 away
        d.polygon([a, b, ib, ia], fill=mix(base, 0.45 * lit if lit > 0 else 0.5 * lit) + (255,))
    # the table: the base colour, a light gradient band on its upper half
    d.polygon(inner, fill=mix(base, 0.12) + (255,))
    hi = Image.new('RGBA', (n, n), 0)
    hd = ImageDraw.Draw(hi)
    hd.polygon(inner, fill=mix(base, 0.5) + (150,))
    cut = Image.new('L', (n, n), 0)
    ImageDraw.Draw(cut).rectangle((0, 0, n, min(y for _, y in inner) + (max(y for _, y in inner) - min(y for _, y in inner)) * 0.42), fill=255)
    hi.putalpha(Image.composite(hi.getchannel('A'), Image.new('L', (n, n), 0), cut))
    img.alpha_composite(hi.filter(ImageFilter.GaussianBlur(n * 0.01)))
    d = ImageDraw.Draw(img)
    # facet edge lines (thin, darker) for the cut-gem look
    for i in range(m):
        d.line([grow[i], inner[i]], fill=mix(base, -0.35) + (140,), width=max(2, n // 220))
    d.polygon(inner, outline=mix(base, -0.3) + (160,))
    # the sparkle
    sx, sy = cx - r * 0.28, cy - r * 0.3
    s = n * 0.07
    d.polygon([(sx, sy - s), (sx + s * 0.25, sy - s * 0.25), (sx + s, sy), (sx + s * 0.25, sy + s * 0.25),
               (sx, sy + s), (sx - s * 0.25, sy + s * 0.25), (sx - s, sy), (sx - s * 0.25, sy - s * 0.25)], fill=(255, 255, 255, 230))
    return img.resize((SIZE, SIZE), Image.LANCZOS)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'Design', 'concepts', 'minigame-match3', 'pieces')
    os.makedirs(out, exist_ok=True)
    pics = []
    for name, base, outline, poly, table in PIECES:
        p = piece(base, outline, poly, table)
        p.save(os.path.join(out, f'M3_{name}.png'))
        pics.append((name, p))
    # the approval sheet: big pieces, then a dark board strip as on the phone
    sheet = Image.new('RGBA', (1920, 760), (46, 36, 30, 255))
    d = ImageDraw.Draw(sheet)
    from PIL import ImageFont
    font = ImageFont.truetype(os.path.join(ROOT, 'Assets/_Project/Resources/Fonts/Rubik-ExtraBold.ttf'), 34)
    names = {'Stone': 'Камень', 'Coal': 'Уголь', 'Copper': 'Медь', 'Iron': 'Железо', 'Gold': 'Золото', 'Crystal': 'Кристалл'}
    for i, (name, p) in enumerate(pics):
        x = 160 + i * 320
        sheet.alpha_composite(p, (x - 128, 60))
        d.text((x, 350), names[name], font=font, fill=(255, 238, 206), anchor='mm', stroke_width=3, stroke_fill=(40, 22, 10))
    # phone-size strip: 88 px cells like the concept
    cell = 88
    order = [0, 1, 2, 3, 4, 5, 2, 0, 4, 1, 3, 5, 0, 2, 1, 4, 3, 2, 5, 0]
    x0 = (1920 - cell * len(order)) // 2
    for row in range(2):
        for j, k in enumerate(order):
            x, y = x0 + j * cell, 440 + row * cell
            d.rounded_rectangle((x + 3, y + 3, x + cell - 3, y + cell - 3), 12, fill=(88, 60, 34) if (j + row) % 2 == 0 else (78, 52, 28))
            sheet.alpha_composite(pics[(k + row * 3) % 6][1].resize((76, 76), Image.LANCZOS), (x + 6, y + 6))
    d.text((960, 670), 'В размере клетки на поле (88 px при 1920x1080)', font=font, fill=(220, 200, 170), anchor='mm')
    path = os.path.join(ROOT, 'Design', 'concepts', 'minigame-match3', 'M3_Pieces.png')
    sheet.convert('RGB').save(path)
    print('written', out, path)


main()
