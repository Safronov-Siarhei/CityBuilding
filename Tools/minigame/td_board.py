"""The tower-defence mini-game's board as data (approved concept board v2, the user 2026-12-10; card
Design/features/daily-minigames.md): the smooth road (Catmull-Rom through the control points), the 10 ruins kept clear
of it, the portal, the Town Hall, the forest round the field, the mountains behind, the fixed camera. Writes
Assets/_Project/MiniGame/TdBoard.json, which TowerDefenseGame lays out at run time. Same layout as the concept render
(Tools/blender/minigame_td_concept.py); Blender's (x, y) is Unity's (x, z).

    python Tools/minigame/td_board.py
"""
import json
import math
import os
import random

# scheme B «Спираль к ратуше» (the user picked it 2026-12-10, Design/concepts/minigame-td/TD_Map_B_Spiral.png): the
# road comes in at the top-left corner and winds almost twice round the Town Hall in the middle (114 cells, x2.4)
CTRL = [(-14.0, 8.0), (-8, 8.4), (0, 8.6), (8, 8.0), (12.0, 4.5), (12.0, -2.5), (9, -7.0), (2, -7.6), (-6, -7.4),
        (-11.6, -4.5), (-11.8, 1.5), (-8.5, 4.4), (-2, 4.6), (4.6, 4.0), (7.4, 0.6), (6.0, -3.0), (1.5, -3.8),
        (-3.5, -3.2), (-6.0, -0.6), (-4.2, 0.6), (-2.2, 0.2)]
RUIN_COUNT = 13
HALF = 0.9
PORTAL = (-14.8, 8.0)
HALL = (0.6, 0.0)


def spline(pts, steps=24):
    v = lambda a: (float(a[0]), float(a[1]))
    p = [(2 * pts[0][0] - pts[1][0], 2 * pts[0][1] - pts[1][1])] + [v(q) for q in pts] + \
        [(2 * pts[-1][0] - pts[-2][0], 2 * pts[-1][1] - pts[-2][1])]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t +
                                    (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t * t * t) for j in (0, 1)))
    out.append(v(pts[-1]))
    return out


ROAD = spline(CTRL)


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def road_dist(x, y):
    return min(dist((x, y), p) for p in ROAD)


def auto_ruins(count, gap=2.2):
    """Ruins beside the road, spread along it; the ones in reach of two stretches of road first."""
    total = sum(dist(ROAD[i - 1], ROAD[i]) for i in range(1, len(ROAD)))
    cand, acc, side = [], 0.0, 1
    for i in range(1, len(ROAD)):
        acc += dist(ROAD[i - 1], ROAD[i])
        if acc < total / (count * 6):
            continue
        acc = 0.0
        (x0, y0), (x1, y1) = ROAD[i - 1], ROAD[i]
        d = dist((x0, y0), (x1, y1)) or 1
        nx, ny = -(y1 - y0) / d, (x1 - x0) / d
        for s in (side, -side):
            x, y = x1 + nx * gap * s, y1 + ny * gap * s
            if road_dist(x, y) < 2.05 or not (-12.3 < x < 12.3 and -8.4 < y < 9.2) or dist((x, y), HALL) < 3.4:
                continue
            cand.append((sum(1 for p in ROAD[::6] if dist((x, y), p) < 3.6), x, y))
        side = -side
    cand.sort(key=lambda c: -c[0])
    out = []
    for _, x, y in cand:
        if all(dist((x, y), r) > 3.0 for r in out):
            out.append((x, y))
        if len(out) == count:
            break
    return out


RUINS = auto_ruins(RUIN_COUNT)


def in_field(x, y):
    if road_dist(x, y) < 2.4:
        return True
    if min(dist((x, y), r) for r in RUINS) < 2.0:
        return True
    return -12.5 < x < 12.5 and -8.8 < y < 9.6 and not (abs(x) > 11.0 and abs(y) > 7.5)


random.seed(7)
trees = []
for _ in range(20000):
    x, y = random.uniform(-24, 24), random.uniform(-14, 14)
    if in_field(x, y):
        continue
    if x < -12 and abs(y - PORTAL[1]) < 2.6:
        continue
    if any(dist((x, y), (t[1], t[2])) < 1.05 for t in trees):
        continue
    trees.append([0 if len(trees) % 3 else 1, round(x, 2), round(y, 2), round(random.uniform(0, 360)), round(random.uniform(0.85, 1.35), 2)])
    if len(trees) >= 520:
        break
bushes = [[x, y, round(random.uniform(0, 360))] for (x, y) in
          ((-10.5, 1.5), (6.5, -6.0), (-6.5, 8.2), (8.6, 7.6), (1.8, -7.6), (-11.5, -5.5)) if road_dist(x, y) > 2]
mountains = []
for k in range(26):
    x = -34 + k * 2.7 + random.uniform(-0.8, 0.8)
    y = 13.2 + random.uniform(-0.5, 1.5) + abs(x) * 0.05
    mountains.append([k % 3, round(x, 2), round(y, 2), k * 47 % 360, round(random.uniform(0.85, 1.25), 2)])
for side in (-1, 1):
    for k in range(7):
        mountains.append([(k + (side > 0)) % 3, round(side * (21 + random.uniform(-1, 2)), 2), round(-2 + k * 2.8, 2), k * 61 % 360, 0.9])

board = {
    'road': [[round(x, 3), round(y, 3)] for x, y in ROAD],
    'road_half': HALF,
    'ruins': [[round(x, 3), round(y, 3)] for x, y in RUINS],
    'portal': [PORTAL[0], PORTAL[1], 90],
    'hall': [HALL[0], HALL[1], 90, 0.9],  # its gate to the left, where the road ends (the user, 2026-12-10)
    'trees': trees, 'bushes': bushes, 'mountains': mountains,
    'ground': [-45, -30, 45, 45],
    'camera': {'look': [0.0, 1.0], 'pitch': 50, 'distance': 31, 'hfov': 57.2},
    'tower_scale': 1.75, 'ruin_scale': 1.75, 'orc_scale': 1.6, 'tree_scale': 1.0,
}
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'MiniGame', 'TdBoard.json')
json.dump(board, open(out, 'w'), separators=(',', ':'))
print('road', len(ROAD), 'ruins', len(RUINS), 'trees', len(trees), 'mountains', len(mountains), '->', out)
