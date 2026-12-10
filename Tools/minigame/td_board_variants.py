"""More boards for the tower-defence mini-game (the user, 2026-12-10: «нужно добавить больше вариаций карт, чтобы
человеку не наскучил режим в первые разы»). Draws the proposals top-down, all on the same screen as the spiral and
each with a road of at least 71 cells (x1.5 of the first board's 47), into Design/concepts/minigame-td/TD_Var_*.png,
plus a contact sheet TD_Var_All.png. Each board gets its own look (season / land) so they differ at a glance.

    python Tools/minigame/td_board_variants.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Design', 'concepts', 'minigame-td')
HALF = 0.9
VIEW = (-16, -10, 16, 11)
FIELD = (-13.5, -8.4, 13.5, 9.4)


def spline(pts, steps=24):
    p = [(2 * pts[0][0] - pts[1][0], 2 * pts[0][1] - pts[1][1])] + list(pts) + \
        [(2 * pts[-1][0] - pts[-2][0], 2 * pts[-1][1] - pts[-2][1])]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t +
                                    (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t * t * t) for j in (0, 1)))
    out.append(tuple(pts[-1]))
    return out


def length(road):
    return sum(math.dist(road[i], road[i + 1]) for i in range(len(road) - 1))


def near(pts, x, y):
    return min(math.dist((x, y), p) for p in pts)


def auto_ruins(roads, ok, count, gap=2.2):
    allpts = [p for r in roads for p in r]
    cand = []
    for road in roads:
        total = length(road)
        acc, side = 0.0, 1
        for i in range(1, len(road)):
            acc += math.dist(road[i - 1], road[i])
            if acc < total / (count * 5):
                continue
            acc = 0.0
            (x0, y0), (x1, y1) = road[i - 1], road[i]
            d = math.dist((x0, y0), (x1, y1)) or 1
            nx, ny = -(y1 - y0) / d, (x1 - x0) / d
            for s in (side, -side):
                x, y = x1 + nx * gap * s, y1 + ny * gap * s
                if near(allpts, x, y) < 2.05 or not ok(x, y):
                    continue
                cand.append((sum(1 for p in allpts[::6] if math.dist((x, y), p) < 3.6), x, y))
            side = -side
    cand.sort(key=lambda c: -c[0])
    out = []
    for _, x, y in cand:
        if all(math.dist((x, y), r) > 3.0 for r in out):
            out.append((x, y))
        if len(out) == count:
            break
    return out


# ------------------------------------------------------------------------------------------------ the boards
# roads: lists of control points, each from a portal to the hall; walk = the length one orc walks (the longest road)

BOARDS = [
    dict(key='1_Spiral', name='1. Спираль к ратуше (уже в игре)', look='лето', grass=(108, 170, 64), forest=(58, 92, 44),
         note='ратуша в центре, почти два витка',
         roads=[[(-14.0, 8.0), (-8, 8.4), (0, 8.6), (8, 8.0), (12.0, 4.5), (12.0, -2.5), (9, -7.0), (2, -7.6), (-6, -7.4),
                 (-11.6, -4.5), (-11.8, 1.5), (-8.5, 4.4), (-2, 4.6), (4.6, 4.0), (7.4, 0.6), (6.0, -3.0), (1.5, -3.8),
                 (-3.5, -3.2), (-6.0, -0.6), (-4.2, 0.6), (-2.2, 0.2)]],
         hall=(0.6, 0.0), count=13),
    dict(key='2_Serpentine', name='2. Серпантин', look='осень', grass=(150, 160, 70), forest=(120, 70, 30),
         note='дорога трижды пересекает поле; руины между петлями бьют по двум участкам',
         roads=[[(-13.8, 7.0), (-6, 7.4), (2, 6.8), (8.5, 7.0), (11.6, 4.8), (10.8, 1.6), (6, 0.6), (-1, 1.2), (-7.5, 0.6),
                 (-11.4, -1.4), (-10.6, -4.6), (-5, -5.8), (2, -5.2), (7.5, -5.8), (10.6, -5.6)]],
         hall=(12.6, -5.6), count=13),
    dict(key='3_Eight', name='3. Восьмёрка с мостом', look='зима', grass=(214, 226, 232), forest=(60, 96, 80),
         note='дорога обходит два озера и дважды проходит по мосту в центре: башня у моста бьёт по оркам дважды',
         lakes=[(-6.5, -1.0, 3.2, 2.6), (6.5, 0.5, 3.2, 2.6)],
         roads=[[(-14.2, 7.6), (-8, 7.4), (-2.6, 5.4), (0, 1.0), (2.6, -3.4), (6.5, -5.6), (11.0, -3.0), (11.6, 2.6),
                 (8.0, 6.0), (3.4, 4.8), (0, 1.0), (-3.4, -3.4), (-7.5, -5.6), (-11.6, -3.6), (-12.4, -0.6)]],
         hall=(-13.2, -0.6), count=12),
    dict(key='4_TwoPortals', name='4. Два портала', look='пустыня', grass=(226, 196, 130), forest=(170, 120, 70),
         note='каждая волна делится пополам: две дороги петляют по своим половинам поля и сходятся у ратуши',
         roads=[[(-14.4, 8.0), (-7.0, 8.2), (-4.2, 6.0), (-8.6, 4.4), (-11.0, 2.4), (-7.0, 1.6), (-1.4, 2.0), (0.6, 5.6), (5.0, 7.0), (10.4, 6.4), (11.4, 4.0), (7.6, 2.6), (7.4, -0.6), (12.2, -0.6)],
                [(-14.4, -9.2), (-7.0, -9.4), (-4.2, -7.2), (-8.6, -5.6), (-11.0, -3.6), (-7.0, -2.8), (-1.4, -3.2), (0.6, -6.8), (5.0, -8.2), (10.4, -7.6), (11.4, -5.2), (7.6, -3.8), (7.4, -0.6), (12.2, -0.6)]],
         hall=(13.0, -0.6), count=14),
    dict(key='5_River', name='5. Река и броды', look='весна', grass=(120, 186, 80), forest=(40, 110, 50),
         note='дорога петляет через реку по трём бродам; у брода орки идут медленнее',
         river=[(-1.0, 11), (0.6, 6), (-0.8, 1), (0.8, -4), (-0.4, -11)],
         roads=[[(-14.2, 6.6), (-8, 7.2), (-2, 7.6), (4, 7.4), (9.6, 6.4), (10.6, 3.0), (6, 2.0), (2, 2.4), (-3, 2.0),
                 (-8, 1.6), (-11, -0.6), (-9.6, -3.8), (-4, -4.6), (2, -4.8), (7, -4.2), (10.4, -6.6), (12.2, -6.8)]],
         hall=(13.2, -6.8), count=13),
]


def draw(b):
    x0, y0, x1, y1 = VIEW
    w, h = 1920, 1080
    img = Image.new('RGB', (w, h), b['forest'])
    d = ImageDraw.Draw(img)
    s = min((w - 80) / (x1 - x0), (h - 270) / (y1 - y0))
    ox, oy = w / 2 - (x0 + x1) / 2 * s, 205 + (h - 270) / 2 + (y0 + y1) / 2 * s
    P = lambda x, y: (ox + x * s, oy - y * s)
    fx0, fy0, fx1, fy1 = FIELD
    d.rounded_rectangle([P(fx0 - 0.5, fy1 + 0.5), P(fx1 + 0.5, fy0 - 0.5)], radius=int(2.2 * s), fill=b['grass'])
    water = []
    for (cx, cy, rx, ry) in b.get('lakes', []):
        d.ellipse([P(cx - rx, cy + ry), P(cx + rx, cy - ry)], fill=(80, 150, 210), outline=(50, 110, 170), width=4)
        water += [(cx + rx * math.cos(a / 20 * math.pi), cy + ry * math.sin(a / 20 * math.pi)) for a in range(40)] + [(cx, cy)]
    if b.get('river'):
        rv = spline(b['river'])
        for x, y in rv:
            px, py = P(x, y)
            r = 1.3 * s
            d.ellipse([px - r, py - r, px + r, py + r], fill=(80, 150, 210))
        water += rv
    roads = [spline(c) for c in b['roads']]
    fx = lambda x, y: fx0 + 1.0 < x < fx1 - 1.0 and fy0 + 1.0 < y < fy1 - 1.0 and math.dist((x, y), b['hall']) > 3.0 and \
        (not water or near(water, x, y) > 1.6)
    ruins = auto_ruins(roads, fx, b['count'])
    for half, col in ((HALF + 0.14, (150, 112, 70)), (HALF, (226, 190, 132))):
        r = half * s
        for road in roads:
            for x, y in road:
                px, py = P(x, y)
                d.ellipse([px - r, py - r, px + r, py + r], fill=col)
    # bridges / fords where a road crosses water or itself
    if b.get('lakes') or b.get('river'):
        for road in roads:
            for x, y in road[::4]:
                if water and near(water, x, y) < (1.25 if b.get('river') else 0.2):
                    px, py = P(x, y)
                    r = HALF * s
                    d.ellipse([px - r, py - r, px + r, py + r], fill=(150, 120, 90) if b.get('lakes') else (150, 190, 220))
    if b['key'] == '3_Eight':
        px, py = P(0, 1.0)
        d.rounded_rectangle([px - 1.6 * s, py - 1.1 * s, px + 1.6 * s, py + 1.1 * s], radius=8, fill=(150, 112, 70), outline=(90, 64, 40), width=4)
        d.text((px - 30, py - 16), 'мост', font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 26), fill=(255, 240, 210))
    for road in roads:
        acc, nxt = 0.0, 3.0
        for i in range(1, len(road) - 2):
            acc += math.dist(road[i - 1], road[i])
            if acc < nxt:
                continue
            nxt += 3.0
            (ax, ay), (bx, by) = road[i - 1], road[i + 1]
            dd = math.dist((ax, ay), (bx, by)) or 1
            ux, uy = (bx - ax) / dd, (by - ay) / dd
            cx, cy = road[i]
            d.polygon([P(cx + ux * 0.45, cy + uy * 0.45), P(cx - ux * 0.3 - uy * 0.35, cy - uy * 0.3 + ux * 0.35),
                       P(cx - ux * 0.3 + uy * 0.35, cy - uy * 0.3 - ux * 0.35)], fill=(176, 132, 82))
    for x, y in ruins:
        px, py = P(x, y)
        r = 0.75 * s
        d.ellipse([px - r, py - r, px + r, py + r], fill=(196, 192, 182), outline=(110, 104, 96), width=3)
        d.ellipse([px - r * 0.45, py - r * 0.45, px + r * 0.45, py + r * 0.45], fill=(150, 146, 138))
    for road, ctrl in zip(roads, b['roads']):
        px, py = P(ctrl[0][0] - 0.8, ctrl[0][1])
        d.rounded_rectangle([px - 0.8 * s, py - 1.0 * s, px + 0.8 * s, py + 1.0 * s], radius=10, fill=(52, 30, 66), outline=(170, 90, 230), width=5)
    px, py = P(*b['hall'])
    d.rectangle([px - 1.3 * s, py - 1.3 * s, px + 1.3 * s, py + 1.3 * s], fill=(120, 130, 150), outline=(54, 66, 104), width=6)
    d.polygon([(px - 1.5 * s, py - 0.9 * s), (px, py - 1.9 * s), (px + 1.5 * s, py - 0.9 * s)], fill=(70, 96, 160))
    font = lambda n: ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', n)
    d.rectangle([0, 0, w, 196], fill=(60, 36, 16))
    d.text((40, 18), b['name'], font=font(56), fill=(255, 238, 200))
    walk = max(length(r) for r in roads)
    d.text((40, 92), f'Путь орка: {walk:.0f} клеток (×{walk / 47.45:.1f} от первой карты)   Руин: {len(ruins)}   '
                     f'Порталов: {len(roads)}   Вид: {b["look"]}', font=font(36), fill=(255, 214, 120))
    d.text((40, 146), b['note'], font=font(30), fill=(236, 220, 190))
    path = os.path.join(OUT, f'TD_Var_{b["key"]}.png')
    img.save(path)
    print(b['key'], round(walk, 1), 'x', round(walk / 47.45, 2), 'ruins', len(ruins))
    return img


os.makedirs(OUT, exist_ok=True)
imgs = [draw(b) for b in BOARDS]
sheet = Image.new('RGB', (1920, 540 * ((len(imgs) + 1) // 2)))
for i, im in enumerate(imgs):
    sheet.paste(im.resize((960, 540)), ((i % 2) * 960, (i // 2) * 540))
sheet.save(os.path.join(OUT, 'TD_Var_All.png'))
