"""The tower-defence mini-game's boards as data (card Design/features/daily-minigames.md). Five boards, one picked at
random each run (the user, 2026-12-10: «все эти карты, чередовать рандомно»): 1 the spiral (summer), 2 the serpentine
(autumn), 3 the figure eight with a bridge round two lakes (winter), 4 two portals (desert), 5 the river with fords
(spring). Each road is a Catmull-Rom spline through its control points, from its portal to the hall; ruins are put
beside the roads, the forest (rocks in the desert) round the field, mountains behind. Writes
Assets/_Project/MiniGame/TdBoard1..5.json, which TowerDefenseGame lays out at run time. Blender's / the picture's (x, y)
is Unity's (x, z). The proposal pictures: Tools/minigame/td_board_variants.py (same BOARDS).

    python Tools/minigame/td_board.py
"""
import json
import math
import os
import random

HALF = 0.9
MOUNT_R = 4.4    # the TdMountain model's foot from its centre, x its scale
TOWER_R = 1.3    # a tower's foot (the ruin / tower at tower_scale 1.75)
RIVER_HALF = 1.3
SEASON = {'лето': 0, 'осень': 1, 'зима': 2, 'весна': 3, 'пустыня': 0}
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'MiniGame')


def spline(pts, steps=24):
    p = [(2 * pts[0][0] - pts[1][0], 2 * pts[0][1] - pts[1][1])] + [tuple(map(float, q)) for q in pts] + \
        [(2 * pts[-1][0] - pts[-2][0], 2 * pts[-1][1] - pts[-2][1])]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t +
                                    (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t * t * t) for j in (0, 1)))
    out.append(tuple(map(float, pts[-1])))
    return out


def length(road):
    return sum(math.dist(road[i], road[i + 1]) for i in range(len(road) - 1))


def near(pts, x, y):
    return min(math.dist((x, y), p) for p in pts) if pts else 1e9


def auto_ruins(roads, ok, count, gap=2.2):
    """Ruins beside the roads, spread along them; the ones in reach of two stretches of road first."""
    allpts = [p for r in roads for p in r]
    cand = []
    for road in roads:
        total = length(road)
        acc, side = 0.0, 1
        for i in range(1, len(road)):
            acc += math.dist(road[i - 1], road[i])
            if acc < total / (count * 6):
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


def lake_pts(lakes):
    return [(cx + rx * math.cos(a / 24 * math.pi) * f, cy + ry * math.sin(a / 24 * math.pi) * f)
            for (cx, cy, rx, ry) in lakes for f in (1.0, 0.6, 0.2) for a in range(48)]


def build(b, number):
    roads = [spline(c) for c in b['roads']]
    allpts = [p for r in roads for p in r]
    river = spline(b['river']) if b.get('river') else []
    lakes = b.get('lakes', [])
    water = lake_pts(lakes) + river
    hall = b['hall']
    road_dist = lambda x, y: near(allpts, x, y)

    # the mountains round the field first: a tower spot must keep clear of their whole foot (the user, 2026-12-11:
    # a tower stood inside a mountain); TdMountain = a crag of radius 4 + a side crag reaching 4.4 from its centre
    rng = random.Random(100 + number)
    ring = []
    for k in range(26):
        x = -34 + k * 2.7 + rng.uniform(-0.8, 0.8)
        y = 13.6 + rng.uniform(-0.3, 1.5) + abs(x) * 0.05
        ring.append([k % 3, round(x, 2), round(y, 2), k * 47 % 360, round(rng.uniform(0.85, 1.25), 2)])
    for side in (-1, 1):
        for k in range(7):
            ring.append([(k + (side > 0)) % 3, round(side * (21 + rng.uniform(-1, 2)), 2), round(-2 + k * 2.8, 2), k * 61 % 360, 0.9])

    def mountain_clear(x, y, gap):
        return all(math.dist((x, y), (m[1], m[2])) > MOUNT_R * m[4] + gap for m in ring)

    portals_at = [c[0] for c in b['roads']]

    def ok(x, y):
        return (-12.6 < x < 12.6 and -8.2 < y < 9.2 and math.dist((x, y), hall) > 3.4 and near(water, x, y) > 1.8
                and mountain_clear(x, y, TOWER_R) and near(portals_at, x, y) > 3.0)

    ruins = auto_ruins(roads, ok, b['count'])

    def in_field(x, y):
        if road_dist(x, y) < 2.4 or near(ruins, x, y) < TOWER_R + 1.0 or math.dist((x, y), hall) < 2.8:
            return True
        if near(water, x, y) < (RIVER_HALF + 0.5 if river else 0.9):
            return True
        return -12.5 < x < 12.5 and -8.8 < y < 9.6 and not (abs(x) > 11.0 and abs(y) > 7.5)

    random.seed(7 + number)
    desert = b['look'] == 'пустыня'
    trees, rocks = [], []
    for _ in range(20000):
        x, y = random.uniform(-24, 24), random.uniform(-14, 14)
        if in_field(x, y):
            continue
        if any(x < -12 and abs(y - c[0][1]) < 2.6 for c in b['roads']) or near(portals_at, x, y) < 2.8:
            continue
        if desert:
            if any(math.dist((x, y), (t[1], t[2])) < 2.2 for t in rocks) or not mountain_clear(x, y, 0.5):
                continue
            rocks.append([len(rocks) % 3, round(x, 2), round(y, 2), round(random.uniform(0, 360)), round(random.uniform(0.14, 0.26), 2)])
            if len(rocks) >= 110:
                break
            continue
        if any(math.dist((x, y), (t[1], t[2])) < 1.05 for t in trees):
            continue
        trees.append([0 if len(trees) % 3 else 1, round(x, 2), round(y, 2), round(random.uniform(0, 360)), round(random.uniform(0.85, 1.35), 2)])
        if len(trees) >= 520:
            break
    bushes = [] if desert else [[x, y, round(random.uniform(0, 360))] for (x, y) in
                                ((-10.5, 1.5), (6.5, -6.0), (-6.5, 8.2), (8.6, 7.6), (1.8, -7.6), (-11.5, -5.5))
                                if road_dist(x, y) > 2 and near(water, x, y) > 2]
    mountains = list(rocks) + ring
    # the check: every tower spot clear of trees, rocks, mountains, portals, the hall, water and the roads
    for x, y in ruins:
        worst = min([math.dist((x, y), (t[1], t[2])) - 0.8 * t[4] for t in trees] +
                    [math.dist((x, y), (m[1], m[2])) - MOUNT_R * m[4] for m in mountains] + [9.0])
        assert worst > TOWER_R, f'board {number}: tower spot {x:.1f},{y:.1f} only {worst:.2f} from scenery'
        assert near(portals_at, x, y) > 3.0 and road_dist(x, y) > 2.0 and math.dist((x, y), hall) > 3.4

    # fords: the stretches of each road in the river, as distances along it (orcs wade slower there)
    fords = []
    for ri, road in enumerate(roads):
        acc, start = 0.0, None
        for i in range(len(road)):
            if i:
                acc += math.dist(road[i - 1], road[i])
            wet = bool(river) and near(river, *road[i]) < RIVER_HALF
            if wet and start is None:
                start = acc
            if not wet and start is not None:
                fords.append([ri, round(start, 2), round(acc, 2)])
                start = None

    # the portal before each road's start, facing along it; the hall's gate towards where the roads end
    portals = []
    for c in b['roads']:
        (x0, y0), (x1, y1) = c[0], c[1]
        d = math.dist((x0, y0), (x1, y1))
        ux, uy = (x1 - x0) / d, (y1 - y0) / d
        portals.append([round(x0 - ux * 0.8, 2), round(y0 - uy * 0.8, 2), round(math.degrees(math.atan2(ux, uy)))])
    ex, ey = b['roads'][0][-1]
    gate = round(math.degrees(math.atan2(-(ex - hall[0]), -(ey - hall[1]))))

    board = {
        'name': b['key'],
        'season': SEASON[b['look']],
        'land': 1 if desert else 0,  # 0 greens, 1 sands (the ground's palette zones)
        'portals': portals,
        'hall': [hall[0], hall[1], gate, 0.9],
        'road_half': HALF, 'river_half': RIVER_HALF,
        'ground': [-45, -30, 45, 45],
        'camera': {'look': [0.0, 1.0], 'pitch': 50, 'distance': 31, 'hfov': 57.2},
        'tower_scale': 1.75, 'ruin_scale': 1.75, 'orc_scale': 1.6, 'tree_scale': 1.0,
    }
    for ri, road in enumerate(roads):
        board['road' if ri == 0 else f'road{ri + 1}'] = [[round(x, 3), round(y, 3)] for x, y in road]
    board['ruins'] = [[round(x, 3), round(y, 3)] for x, y in ruins]
    for key, val in (('trees', trees), ('bushes', bushes), ('mountains', mountains), ('fords', fords),
                     ('lakes', [list(l) for l in lakes]), ('river', [[round(x, 3), round(y, 3)] for x, y in river]),
                     ('bridges', [list(x) for x in b.get('bridges', [])])):
        if val:
            board[key] = val
    path = os.path.join(OUT, f'TdBoard{number}.json')
    json.dump(board, open(path, 'w'), separators=(',', ':'))
    walk = max(length(r) for r in roads)
    print(f'{number} {b["key"]}: walk {walk:.0f} cells, roads {len(roads)}, ruins {len(ruins)}, trees {len(trees)}, '
          f'rocks {len(rocks)}, fords {len(fords)}')


BOARDS = [
    dict(key='1_Spiral', name='1. Спираль к ратуше', look='лето', grass=(108, 170, 64), forest=(58, 92, 44),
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
         hall=(-13.2, -0.6), count=12, bridges=[(0.0, 1.0, 0, 3.4, 2.4)]),
    dict(key='4_TwoPortals', name='4. Два портала', look='пустыня', grass=(226, 196, 130), forest=(170, 120, 70),
         note='каждая волна делится пополам: две дороги петляют по своим половинам поля и сходятся у ратуши',
         roads=[[(-14.4, 8.0), (-7.0, 8.2), (-4.2, 6.0), (-8.6, 4.4), (-11.0, 2.4), (-7.0, 1.6), (-1.4, 2.0), (0.6, 5.6), (5.0, 7.0), (10.4, 6.4), (11.4, 4.0), (7.6, 2.6), (7.4, -0.6), (12.2, -0.6)],
                [(-14.4, -8.6), (-7.0, -8.9), (-4.2, -7.2), (-8.6, -5.6), (-11.0, -3.6), (-7.0, -2.8), (-1.4, -3.2), (0.6, -6.8), (5.0, -8.2), (10.4, -7.6), (11.4, -5.2), (7.6, -3.8), (7.4, -0.6), (12.2, -0.6)]],
         hall=(13.0, -0.6), count=14),
    dict(key='5_River', name='5. Река и броды', look='весна', grass=(120, 186, 80), forest=(40, 110, 50),
         note='дорога петляет через реку по трём бродам; у брода орки идут медленнее',
         river=[(-1.0, 11), (0.6, 6), (-0.8, 1), (0.8, -4), (-0.4, -11)],
         roads=[[(-14.2, 6.6), (-8, 7.2), (-2, 7.6), (4, 7.4), (9.6, 6.4), (10.6, 3.0), (6, 2.0), (2, 2.4), (-3, 2.0),
                 (-8, 1.6), (-11, -0.6), (-9.6, -3.8), (-4, -4.6), (2, -4.8), (7, -4.2), (10.4, -6.6), (12.2, -6.8)]],
         hall=(13.2, -6.8), count=13),
]

if __name__ == '__main__':
    for n, b in enumerate(BOARDS, 1):
        build(b, n)
