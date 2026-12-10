"""Proposals for a longer tower-defence road (the user, 2026-12-10: «карта слишком маленькая, путь орков длиннее как
минимум в 1,5 раза»). Draws the current board and three new schemes top-down, the same scale, into
Design/concepts/minigame-td/TD_Map_*.png. The road length is measured in cells (1 unit = 1 cell).

    python Tools/minigame/td_board_schemes.py
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Design', 'concepts', 'minigame-td')
HALF = 0.9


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


def road_dist(road, x, y):
    return min(math.dist((x, y), p) for p in road)


def auto_ruins(road, field, count, gap=2.2):
    """Ruins beside the road, spread evenly along it; the ones that touch two stretches of road are kept first."""
    cand = []
    total = length(road)
    acc, step, side = 0.0, total / (count * 3), 1
    for i in range(1, len(road)):
        acc += math.dist(road[i - 1], road[i])
        if acc < step:
            continue
        acc = 0.0
        (x0, y0), (x1, y1) = road[i - 1], road[i]
        d = math.dist((x0, y0), (x1, y1)) or 1
        nx, ny = -(y1 - y0) / d, (x1 - x0) / d
        for s in (side, -side):
            x, y = x1 + nx * gap * s, y1 + ny * gap * s
            if road_dist(road, x, y) < 2.05 or not field(x, y):
                continue
            near = sum(1 for p in road[::6] if math.dist((x, y), p) < 3.6)
            cand.append((near, i, x, y))
        side = -side
    cand.sort(key=lambda c: -c[0])
    ruins = []
    for near, i, x, y in cand:
        if all(math.dist((x, y), r) > 3.0 for r in ruins):
            ruins.append((x, y))
        if len(ruins) == count:
            break
    return ruins


# ------------------------------------------------------------------------------------------------ the boards

CURRENT = dict(
    name='Сейчас', note='для сравнения: нынешнее поле', ctrl=[(-13.5, 4.0), (-11, 4.0), (-7.5, 4.6), (-5.2, 1.0), (-6.4, -3.4), (-2.4, -5.0), (1.4, -2.2),
                         (0.4, 2.6), (4.2, 5.0), (8.0, 2.4), (7.6, -2.2), (9.8, -3.6), (10.8, -3.6)],
    ruins=[(-8.8, 7.0), (-2.6, 2.0), (-9.0, -1.2), (-4.0, -7.6), (4.0, 1.4), (-2.0, -1.6), (3.6, 7.6), (11.0, 2.2),
           (4.8, -2.6), (10.0, -7.2)],
    portal=(-14.2, 4.0), hall=(12.6, -3.6), view=(-16, -10, 16, 11), count=10)

A = dict(
    name='А. Серпантин', note='тот же экран; дорога трижды пересекает поле, руины между её петлями бьют по двум участкам',
    ctrl=[(-13.8, 7.0), (-6, 7.4), (2, 6.8), (8.5, 7.0), (11.6, 4.8), (10.8, 1.6), (6, 0.6), (-1, 1.2), (-7.5, 0.6),
          (-11.4, -1.4), (-10.6, -4.6), (-5, -5.8), (2, -5.2), (7.5, -5.8), (10.6, -5.6)],
    portal=(-14.6, 7.0), hall=(12.6, -5.6), view=(-16, -10, 16, 11), count=13)

B = dict(
    name='Б. Спираль к ратуше', note='тот же экран; ратуша в центре, дорога заходит с края и делает почти два витка',
    ctrl=[(-14.0, 8.0), (-8, 8.4), (0, 8.6), (8, 8.0), (12.0, 4.5), (12.0, -2.5), (9, -7.0), (2, -7.6), (-6, -7.4),
          (-11.6, -4.5), (-11.8, 1.5), (-8.5, 4.4), (-2, 4.6), (4.6, 4.0), (7.4, 0.6), (6.0, -3.0), (1.5, -3.8),
          (-3.5, -3.2), (-6.0, -0.6), (-3.6, 1.2), (-1.0, 0.4)],
    portal=(-14.8, 8.0), hall=(0.2, 0.0), view=(-16, -10, 16, 11), count=13)

C = dict(
    name='В. Длинная долина', note='поле шире в 1,6 раза, экран листается пальцем влево-вправо; плотность как сейчас',
    ctrl=[(-23.5, 3.0), (-19, 3.6), (-15, 1.0), (-16, -3.6), (-12, -5.6), (-7.5, -3.0), (-8.2, 1.8), (-4.6, 5.0),
          (0, 3.2), (1, -1.6), (4.6, -5.4), (9.4, -4.0), (10.2, 0.6), (13.4, 4.6), (18, 3.6), (19.4, -1.0), (22.6, -3.4)],
    portal=(-24.4, 3.0), hall=(24.4, -3.4), view=(-26, -10, 26, 11), count=14)


def draw(board, path, scale=34, screen=None):
    x0, y0, x1, y1 = board['view']
    w, h = 1920, 1080
    img = Image.new('RGB', (w, h), (58, 92, 44))
    d = ImageDraw.Draw(img)
    s = min((w - 80) / (x1 - x0), (h - 270) / (y1 - y0)) if scale is None else scale
    ox, oy = w / 2 - (x0 + x1) / 2 * s, 205 + (h - 270) / 2 + (y0 + y1) / 2 * s
    P = lambda x, y: (ox + x * s, oy - y * s)
    # the field (the grass the camera sees) and the forest round it
    fx0, fy0, fx1, fy1 = x0 + 2.5, y0 + 1.6, x1 - 2.5, y1 - 1.6
    d.rounded_rectangle([P(fx0, fy1), P(fx1, fy0)], radius=int(2.2 * s), fill=(108, 170, 64))
    if screen:
        sx0, sx1 = screen
        d.rectangle([P(sx0, fy1 + 0.4), P(sx1, fy0 - 0.4)], outline=(255, 246, 214), width=5)
    road = spline(board['ctrl'])
    field = lambda x, y: fx0 + 1.2 < x < fx1 - 1.2 and fy0 + 1.2 < y < fy1 - 1.2
    ruins = board.get('ruins') or auto_ruins(road, field, board['count'])
    for half, col in ((HALF + 0.14, (150, 112, 70)), (HALF, (226, 190, 132))):
        r = half * s
        for x, y in road:
            px, py = P(x, y)
            d.ellipse([px - r, py - r, px + r, py + r], fill=col)
    # the direction of march
    L = length(road)
    acc, nxt = 0.0, 3.0
    for i in range(1, len(road)):
        acc += math.dist(road[i - 1], road[i])
        if acc >= nxt and i + 2 < len(road):
            nxt += 3.0
            (ax, ay), (bx, by) = road[i - 1], road[i + 1]
            dd = math.dist((ax, ay), (bx, by)) or 1
            ux, uy = (bx - ax) / dd, (by - ay) / dd
            cx, cy = road[i]
            tip = P(cx + ux * 0.45, cy + uy * 0.45)
            l = P(cx - ux * 0.3 - uy * 0.35, cy - uy * 0.3 + ux * 0.35)
            rr = P(cx - ux * 0.3 + uy * 0.35, cy - uy * 0.3 - ux * 0.35)
            d.polygon([tip, l, rr], fill=(176, 132, 82))
    for i, (x, y) in enumerate(ruins):
        px, py = P(x, y)
        r = 0.75 * s
        d.ellipse([px - r, py - r, px + r, py + r], fill=(196, 192, 182), outline=(110, 104, 96), width=3)
        d.ellipse([px - r * 0.45, py - r * 0.45, px + r * 0.45, py + r * 0.45], fill=(150, 146, 138))
    px, py = P(*board['portal'])
    d.rounded_rectangle([px - 0.8 * s, py - 1.0 * s, px + 0.8 * s, py + 1.0 * s], radius=10, fill=(52, 30, 66), outline=(170, 90, 230), width=5)
    px, py = P(*board['hall'])
    d.rectangle([px - 1.3 * s, py - 1.3 * s, px + 1.3 * s, py + 1.3 * s], fill=(120, 130, 150), outline=(54, 66, 104), width=6)
    d.polygon([(px - 1.5 * s, py - 0.9 * s), (px, py - 1.9 * s), (px + 1.5 * s, py - 0.9 * s)], fill=(70, 96, 160))
    font = lambda n: ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', n)
    d.rectangle([0, 0, w, 196], fill=(60, 36, 16))
    d.text((40, 18), board['name'], font=font(56), fill=(255, 238, 200))
    ratio = L / 47.45
    d.text((40, 92), f'Путь орков: {L:.0f} клеток  (×{ratio:.2f} от нынешнего)   Руин: {len(ruins)}', font=font(36),
           fill=(255, 214, 120) if ratio >= 1.5 or board['name'] == 'Сейчас' else (255, 140, 120))
    if board.get('note'):
        d.text((40, 146), board['note'], font=font(30), fill=(236, 220, 190))
    # the legend
    lx, ly = 40, h - 46
    for text, col in (('портал', (170, 90, 230)), ('ратуша', (70, 96, 160)), ('руина = место под башню', (196, 192, 182)),
                      ('стрелки: куда идут орки', (176, 132, 82))):
        d.rectangle([lx, ly, lx + 28, ly + 28], fill=col)
        d.text((lx + 38, ly - 2), text, font=font(26), fill=(255, 246, 214))
        lx += 60 + d.textlength(text, font=font(26))
    if screen:
        d.text((lx + 20, ly - 2), 'рамка: что видно на экране сразу', font=font(26), fill=(255, 246, 214))
    img.save(path)
    print(board['name'], round(L, 1), 'x', round(ratio, 2), 'ruins', len(ruins), '->', path)


os.makedirs(OUT, exist_ok=True)
draw(CURRENT, os.path.join(OUT, 'TD_Map_0_Now.png'), scale=None)
draw(A, os.path.join(OUT, 'TD_Map_A_Serpentine.png'), scale=None)
draw(B, os.path.join(OUT, 'TD_Map_B_Spiral.png'), scale=None)
draw(C, os.path.join(OUT, 'TD_Map_C_Valley.png'), scale=None, screen=(-16, 16))
