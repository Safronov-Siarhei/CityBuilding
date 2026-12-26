"""Styles 5 and 11 on a real map (the user, 2026-12-26: «больше разных зданий в стиле 5 и 11 и покажи сравнение на карте»).
Eleven building kinds on Map 3's start meadow, the same town, light and camera for every look. Renders only, saves nothing.

    blender --background Blender/Map-3-Summer.blend --python Tools/blender/soft_town.py -- <out> <atlas dir> paint|flat|old
"""
import csv
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector as V

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import soft_mobile as k  # noqa: E402
from soft_mobile import Lean, arch, at, barrel, door, g, gables, house, log, roof, tiles3d, window  # noqa: E402

OUT, SKIN, CHUNKY = k.OUT, k.SKIN, k.CHUNKY
sc = bpy.context.scene


def rect(m, a, b, cell, nu, nv, frame=None):
    """A wall quad from a (lower left) to b (upper right), the cell repeated nu x nv."""
    a, b = V(a), V(b)
    d, z = V((b.x - a.x, b.y - a.y, 0)), V((0, 0, b.z - a.z))
    for i in range(nu):
        for j in range(nv):
            p, q = a + d * (i / nu) + z * (j / nv), a + d * ((i + 1) / nu) + z * ((j + 1) / nv)
            m.face([p, V((q.x, q.y, p.z)), q, V((p.x, p.y, q.z))], cell, [(0, 0), (1, 0), (1, 1), (0, 1)])


def walls(m, x0, x1, y0, y1, z0, z1, cell, size=.62, top=None):
    r = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    nv = max(1, round((z1 - z0) / size))
    for (ax, ay), (bx, by) in zip(r, r[1:] + r[:1]):
        L = math.hypot(bx - ax, by - ay)
        n = max(1, round(L / size))
        rect(m, (ax, ay, z0), (bx, by, z1), cell, 1 if CHUNKY else n, 1 if CHUNKY else nv)
        if CHUNKY and cell == 'plaster':      # the beams are real here
            t = V((bx - ax, by - ay, 0)) / L
            for i in range(n):
                c = V((ax, ay, 0)) + t * (L * i / n)
                m.box((c.x, c.y, (z0 + z1) / 2), (.045, .045, (z1 - z0) / 2), 'dark')
        if CHUNKY and cell == 'castle':       # a few raised blocks
            t = V((bx - ax, by - ay, 0)) / L
            nr = V((t.y, -t.x, 0))
            for i in range(int(L * 1.6)):
                c = V((ax, ay, 0)) + t * (.25 + (i * .73) % max(.3, L - .5)) + nr * .012
                h = abs(t.x) > .5
                m.box((c.x, c.y, z0 + .2 + (i * .47) % max(.2, z1 - z0 - .4)), (.14 if h else .04, .04 if h else .14, .07), 'stone', ch=.015)
    if top:
        m.face([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], top, [(0, 0), (1, 0), (1, 1), (0, 1)])


def beam(m, x0, x1, y0, y1, z, cell='dark', h=.045, o=.04):
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, z), ((x1 - x0) / 2 + o, (y1 - y0) / 2 + o, h), cell)


def footing(m, x0, x1, y0, y1):
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, .07), ((x1 - x0) / 2 + .08, (y1 - y0) / 2 + .08, .07), 'stone', ch=.03, band=.33)


def chimney(m, x, y, z):
    m.box((x, y, z), (.12, .12, .3), 'stone')
    m.box((x, y, z + .33), (.16, .16, .05), 'stone', ch=.025, cap='iron', band=.33)


def crate(m, x, y, s=.15, z=0, rot=0):
    m.box((x, y, z + s), (s, s, s), 'plank', ch=.02, rot=rot)


def hat(m, x, y, z, r, rise, cell, dark, n=10):
    """A round turret's cone, curling out at the eave."""
    def P(u, v):
        a = 2 * math.pi * u
        return V((x + r * v * math.cos(a), y + r * v * math.sin(a), z + rise * g(v)))
    for half in (0, 1):
        m.grid(lambda u, v: P((u + half) / 2, .03 + .97 * v), n // 2, 3, dark if CHUNKY else cell)
    if CHUNKY:
        tiles3d(m, lambda u, v: P(u, .05 + .95 * min(v, 1)), 3, 8, cell, dark, True)
    m.grid(lambda u, v: P(u, 1) - V((0, 0, .08 * v)), n, 1, dark, loop=True, uv=(.3, .4, .7, .6))
    m.ball((x, y, z + rise), .075, 'gold', 1)


def turret(m, x, y, r, h, rise=1.0, n=10, cell='slate', dark='ridge_s'):
    def P(u, v):
        a = 2 * math.pi * u
        q = r * (1.12 if v > .93 else 1)
        return V((x + q * math.cos(a), y + q * math.sin(a), h * (1 - v)))
    rows = 1 if CHUNKY else 3
    for half in (0, 1):
        for j in range(rows):
            m.grid(lambda u, v: P((u + half) / 2, (j + v) / rows * .999), n // 2, 1, 'castle')
    m.grid(lambda u, v: V((x, y, 0)) + V(((r + .09) * math.cos(6.2832 * u), (r + .09) * math.sin(6.2832 * u), h - .16 * v)), n, 1, 'stone', loop=True, uv=(0, 0, 1, .33))
    m.face([(x + (r + .09) * math.cos(.6283 * i), y + (r + .09) * math.sin(.6283 * i), h) for i in range(10)], 'stone', [(.4, .4)] * 10)
    hat(m, x, y, h + .02, r + .17, rise, cell, dark, n)
    for z in (h * .42, h * .72):
        m.slab(at(arch(.17, .27), x, z), y - r * .96, .04, 'slit')


def flag(m, x, y, z, h=.5, cell='red'):
    m.box((x, y, z + h / 2), (.016, .016, h / 2), 'dark')
    for s in (1, -1):
        q = [(x + .01, y - .001 * s, z + h), (x + .01, y - .001 * s, z + h - .2), (x + .36, y - .001 * s, z + h - .1)]
        m.face(q[::s], cell, [(.45, .45)] * 3)


def castle():
    m = Lean("Castle")
    m.box((0, 0, .06), (2.44, 2.44, .06), 'stone', ch=.04, band=.2)
    # the low outer wall with a gap for the gate
    for c, h in (((-1.45, -2.2, .3), (.75, .12, .26)), ((1.45, -2.2, .3), (.75, .12, .26)), ((-2.2, 0, .3), (.12, 1.9, .26)), ((2.2, 0, .3), (.12, 1.9, .26)), ((0, 2.2, .3), (1.9, .12, .26))):
        m.box(c, h, 'castle', ch=.03, cap='stone')
    x0, x1, y0, y1, top = -1.5, 1.5, -1.15, 1.45, 1.95
    walls(m, x0, x1, y0, y1, .1, top, 'castle', .95)
    m.box((0, .15, top + .05), (1.6, 1.4, .07), 'stone', ch=.03, band=.2)
    for i in range(6):
        x = -1.05 + i * .42
        m.box((x, -1.17, top + .2), (.11, .09, .11), 'castle', ch=.02, cap='stone')
    roof(m, .2, 1.3, 1.12, top + .08, top + 1.25, 'slate', 'ridge_s', reps=2, rows=1)
    gables(m, .2, 1.0, 1.24, top + .1, top + 1.25, 1.12, top + .08)
    for sx in (-1, 1):
        for y in (-1.25, 1.5):
            turret(m, sx * 1.62, y, .46, 2.55)
    # the gate, its porch and the arms over it
    m.box((0, -1.2, .75), (.6, .12, .75), 'castle', ch=.04, cap='stone')
    m.slab(at(arch(.8, 1.06), 0, .1), -1.32, .05, 'door')
    m.box((0, -1.62, .1), (.55, .3, .08), 'stone', ch=.03, band=.33)
    m.box((0, -2.02, .06), (.55, .3, .06), 'stone', ch=.03, band=.33)
    m.slab([(0, 1.24), (.17, 1.42), (.17, 1.74), (-.17, 1.74), (-.17, 1.42)], -1.33, .04, 'ridge_b', side='gold')
    m.box((0, -1.39, 1.56), (.035, .02, .12), 'gold')
    m.box((0, -1.39, 1.58), (.1, .02, .035), 'gold')
    for x in (-.92, .92):
        m.slab(at(arch(.36, .5), x, 1.05), y0, .05, 'window')
        m.slab([(x - .13, .32), (x, .24), (x + .13, .32), (x + .13, .9), (x - .13, .9)], y0, .03, 'ridge_b', side='gold')
    flag(m, 0, .2, top + 1.3, .75, 'ridge_b')
    return m


def halftimber(m, x0, x1, y0, y1, low, top, base='castle'):
    footing(m, x0, x1, y0, y1)
    walls(m, x0, x1, y0, y1, .1, low, base)
    beam(m, x0, x1, y0, y1, low)
    walls(m, x0 - .05, x1 + .05, y0 - .05, y1 + .05, low + .04, top, 'plaster', .56)


def cottage():
    m = Lean("Cottage")
    x0, x1, y0, y1, low, top = -.68, .68, -.34, .64, .74, 1.4
    yc = (y0 + y1) / 2
    halftimber(m, x0, x1, y0, y1, low, top)
    roof(m, yc, .86, .62, top - .02, top + .68, 'roof', 'ridge_r')
    gables(m, yc, .53, x1 + .04, top - .04, top + .68, .62, top - .02)
    door(m, -.3, .1, y0, .42, .62)
    window(m, .3, .3, y0)
    for x in (-.32, .32):
        m.slab(at(arch(.3, .32), x, .9), y0 - .05, .05, 'window')
    m.box((-.3, y0 - .18, .05), (.24, .12, .05), 'stone', ch=.025, band=.33)
    chimney(m, .42, .42, top + .55)
    m.box((-.72, -.72, .07), (.2, .12, .07), 'plank')
    m.box((-.72, -.72, .15), (.17, .09, .05), 'flower')
    m.ball((-.8, -.42, .13), .15, 'leaf')
    m.box((.42, -.72, .13), (.26, .07, .025), 'plank')
    for x in (.24, .6):
        m.box((x, -.72, .05), (.03, .05, .06), 'dark')
    return m


def barracks():
    m = Lean("Barracks")
    m.face([(-1.42, -1.38, .012), (1.42, -1.38, .012), (1.42, .2, .012), (-1.42, .2, .012)], 'sand', [(.1, .1), (.9, .1), (.9, .9), (.1, .9)])
    x0, x1, y0, y1, low, top = -1.24, 1.24, .22, 1.22, .7, 1.34
    yc = (y0 + y1) / 2
    halftimber(m, x0, x1, y0, y1, low, top)
    roof(m, yc, 1.42, .63, top - .02, top + .66, 'blue', 'ridge_b', reps=2)
    gables(m, yc, .53, x1 + .04, top - .04, top + .66, .63, top - .02)
    door(m, 0, .1, y0, .5, .66)
    for x in (-.85, .85):
        m.slab(at(arch(.28, .32), x, .28), y0, .05, 'window')
    for x in (-.9, -.3, .3, .9):
        m.slab(at(arch(.28, .3), x, .86), y0 - .05, .05, 'window')
    for x in (-.42, .42):
        m.slab([(x - .09, .3), (x, .22), (x + .09, .3), (x + .09, .68), (x - .09, .68)], y0, .04, 'ridge_b', side='gold')
    chimney(m, -.7, .95, top + .5), chimney(m, .7, .95, top + .5)
    for x, y in ((-1.0, -.55), (-.45, -.85)):       # straw dummies
        m.box((x, y, .16), (.025, .025, .16), 'dark')
        m.box((x, y, .36), (.09, .06, .12), 'sand', ch=.03)
        m.box((x, y, .4), (.2, .025, .025), 'wood')
        m.ball((x, y, .56), .085, 'sand', 1)
    m.tube([(.95, -.72, .36), (.95, -.66, .36)], .2, 'red', 10, 'red')
    m.tube([(.95, -.75, .36), (.95, -.7, .36)], .13, 'trim', 10, 'trim')
    m.tube([(.95, -.78, .36), (.95, -.72, .36)], .06, 'red', 8, 'red')
    m.box((.95, -.62, .14), (.03, .03, .14), 'dark')
    m.box((.3, -.3, .3), (.36, .03, .03), 'wood')
    for x in (-.02, .62):
        m.box((x, -.3, .16), (.03, .04, .16), 'dark')
    for x in (.1, .3, .5):
        m.box((x, -.34, .32), (.014, .014, .3), 'wood')
        m.box((x, -.34, .66), (.035, .014, .06), 'steel', top=.1)
    flag(m, 1.32, -.15, 0, 1.15, 'ridge_b')
    return m


def warehouse():
    m = Lean("Warehouse")
    x0, x1, y0, y1, top = -.68, .68, -.36, .66, 1.0
    yc = (y0 + y1) / 2
    if CHUNKY:
        house(m, x0, x1, y0, y1, top)
    else:
        footing(m, x0, x1, y0, y1)
        walls(m, x0, x1, y0, y1, .1, top, 'palis', .7)
        for x in (x0, x1):
            for y in (y0, y1):
                m.box((x, y, top / 2), (.06, .06, top / 2 - .06), 'dark')
    roof(m, yc, .84, .64, top - .1, top + .62, 'crimson', 'ridge_c')
    gables(m, yc, .5, x1 - .02, top - .06, top + .62, .64, top - .1)
    f = y0 - (.13 if CHUNKY else 0)
    door(m, 0, .1, f, .74, .76, 'gate')
    m.box((0, f - .05, .24), (.3, .03, .13), 'plank')
    crate(m, .62, -.72), crate(m, .84, -.52, .11, rot=20), crate(m, .6, -.72, .1, .3, 15)
    barrel(m, .3, -.8)
    for x, z in ((-.82, .08), (-.66, .08), (-.74, .21)):
        log(m, (x, -.7, z), 'y', .22, .078)
    m.ball((-.35, -.72, .06), .12, 'sand'), m.ball((-.18, -.78, .05), .11, 'sand')
    return m


def tavern():
    m = Lean("Tavern")
    x0, x1, y0, y1, low, top = -.76, .76, -.2, .36, .62, 1.2
    yc = (y0 + y1) / 2
    halftimber(m, x0, x1, y0, y1, low, top)
    roof(m, yc, .92, .4, top - .02, top + .5, 'violet', 'ridge_v')
    gables(m, yc, .32, x1 + .04, top - .04, top + .5, .4, top - .02)
    door(m, -.1, .1, y0, .34, .5)
    for x in (-.5, .46):
        m.slab(at(arch(.28, .3), x, .24), y0, .05, 'window')
    for x in (-.5, 0, .5):
        m.slab(at(arch(.26, .28), x, .76), y0 - .05, .05, 'window')
    chimney(m, .5, .2, top + .42)
    m.box((.2, -.36, .68), (.02, .12, .02), 'dark')
    m.tube([(.2, -.42, .55), (.2, -.36, .55)], .1, 'gold', 8, 'gold')
    for x, y, z in ((-.76, -.36, .1), (-.56, -.38, .1), (-.66, -.37, .27)):
        m.tube([(x, y - .1, z), (x, y + .1, z)], .095, 'palis', 7)
    m.box((.55, -.38, .12), (.24, .06, .025), 'plank')
    for x in (.38, .72):
        m.box((x, -.38, .05), (.03, .045, .06), 'dark')
    return m


def church():
    m = Lean("Church")
    # the nave runs front to back: the gable roof is built along x and turned
    x0, x1, y0, y1, top = -.62, .62, -.55, 1.3, 1.15
    footing(m, x0, x1, y0, y1)
    walls(m, x0, x1, y0, y1, .1, top, 'castle', .62)
    yc = (y0 + y1) / 2
    m.M = Matrix.Translation((0, yc, 0)) @ Matrix.Rotation(math.radians(90), 4, 'Z')
    roof(m, 0, 1.0, .86, top - .1, top + .95, 'violet', 'ridge_v')
    gables(m, 0, .62, .92, top - .12, top + .95, .86, top - .1)
    m.M = Matrix()
    for y in (-.1, .45, 1.0):
        for n, p in (('+x', y), ('-x', -y)):
            m.slab(at(arch(.24, .5), p, .4), .62 if n == '+x' else -.62, .05, 'window', n)
    # the bell tower in front
    t = .36
    m.box((0, -.88, .07), (t + .09, t + .09, .07), 'stone', ch=.03, band=.33)
    walls(m, -t, t, -.88 - t, -.88 + t, .1, 1.95, 'castle', .7)
    beam(m, -t, t, -.88 - t, -.88 + t, 1.36, 'stone', .04)
    beam(m, -t, t, -.88 - t, -.88 + t, 1.98, 'stone', .05, .07)

    def P(u, v):
        a = 2 * math.pi * u
        c, s = math.cos(a), math.sin(a)
        q = (abs(c) ** 6 + abs(s) ** 6) ** (-1 / 6)
        r = .47 * (1 + (q - 1) * v) * v
        return V((r * c, -.88 + r * s, 2.02 + .85 * g(v)))
    for half in (0, 1):
        m.grid(lambda u, v: P((u + half) / 2, .04 + .96 * v), 8, 3, 'ridge_v' if CHUNKY else 'violet')
    if CHUNKY:
        tiles3d(m, lambda u, v: P(u, .05 + .95 * min(v, 1)), 3, 10, 'violet', 'ridge_v', True)
    m.grid(lambda u, v: P(u, 1) - V((0, 0, .08 * v)), 16, 1, 'ridge_v', loop=True, uv=(.3, .4, .7, .6))
    m.box((0, -.88, 3.02), (.025, .025, .18), 'gold')
    m.box((0, -.88, 3.06), (.1, .025, .025), 'gold')
    f = -.88 - t
    door(m, 0, .1, f, .44, .66)
    m.slab([(.13 * math.cos(.785 * i), 1.08 + .13 * math.sin(.785 * i)) for i in range(8)], f, .05, 'window')
    m.slab(at(arch(.34, .4), 0, 1.45), f, .04, 'gate')
    m.ball((0, f - .03, 1.6), .09, 'gold', 1)
    m.box((0, f - .14, .05), (.26, .1, .05), 'stone', ch=.025, band=.33)
    for x in (-.85, .85):
        m.box((x, -1.0, .1), (.04, .04, .1), 'dark')
        m.ball((x, -1.0, .36), .2, 'leaf', 1.1)
    return m


def well():
    m = Lean("Well")
    m.grid(lambda u, v: V((.34 * math.cos(6.2832 * u), .34 * math.sin(6.2832 * u), .34 * (1 - v))), 10, 1, 'stone', loop=True)
    m.grid(lambda u, v: V(((.26 + .08 * v) * math.cos(6.2832 * u), (.26 + .08 * v) * math.sin(6.2832 * u), .34)), 10, 1, 'stone', loop=True, uv=(0, 0, 1, .3))
    m.face([(.27 * math.cos(.6283 * i), .27 * math.sin(.6283 * i), .31) for i in range(10)], 'water', [(.5 + .4 * math.cos(.6283 * i), .5 + .4 * math.sin(.6283 * i)) for i in range(10)])
    for x in (-.32, .32):
        m.box((x, 0, .42), (.035, .045, .42), 'dark')
    log(m, (0, 0, .62), 'x', .34, .045)
    roof(m, 0, .42, .3, .78, 1.06, 'roof', 'ridge_r', .03)
    m.box((.02, 0, .47), (.055, .055, .055), 'plank')
    return m


def farm():
    m = Lean("Farm")
    m.box((0, 0, .05), (.47, .47, .05), 'dark', ch=.02)
    for j in range(4):
        y = -.34 + j * .227
        for i in range(5):
            if j == 3 and i == 4:
                continue
            m.box((-.36 + i * .18 + .03 * (j % 2), y, .2), (.085, .075, .12), 'gold', top=.25, rot=14 * ((i + j) % 3 - 1))
    x, y = .34, .34
    m.box((x, y, .25), (.022, .022, .2), 'dark')
    m.box((x, y, .38), (.15, .02, .02), 'wood')
    m.box((x, y, .38), (.06, .045, .09), 'red', ch=.02)
    m.ball((x, y, .53), .065, 'sand', 1)
    m.box((x, y, .575), (.085, .085, .045), 'wood', top=.1)
    return m


KINDS = dict(Castle=castle, Church=church, Barracks=barracks, Cottage=cottage, Warehouse=warehouse, Tavern=tavern, Well=well, Farm=farm,
             Hovel=k.hovel, Sawmill=k.sawmill, Tower=k.tower)
SIZE = dict(Castle=(5, 5), Church=(2.4, 3), Barracks=(3, 3), Tavern=(2, 1), Well=(1, 1), Farm=(1, 1), Tower=(1, 1))
tris = lambda me: sum(len(p.vertices) - 2 for p in me.polygons)
models = {}
if SKIN == "old":
    with bpy.data.libraries.load(os.path.join(ROOT, "Blender", "Buildings-Size1-Models.blend"), link=False) as (src, dst):
        want = [n + "1-lvl1" for n in KINDS] + [n for n in src.objects if n in ("Tree1", "Tree2", "Tree3", "Tree-1")]
        print("TREES", [n for n in src.objects if n.startswith("Tree")][:12])
        dst.objects = [n for n in want if n in src.objects]
    for o in dst.objects:
        models[o.name.replace("1-lvl1", "") if "lvl" in o.name else "Tree"] = o
else:
    mt = k.material()
    for nd in mt.node_tree.nodes:      # a lighter foot than in the concept sheets: stone stood in the dark
        if nd.type == "MIX":
            nd.inputs["B"].default_value = (.8, .73, .84, 1)
    for name, fn in list(KINDS.items()) + [("Tree", k.tree)]:
        b = fn()
        me = bpy.data.meshes.new(name)
        b.bm.to_mesh(me)
        me.materials.append(mt)
        models[name] = bpy.data.objects.new(name, me)
for n, o in models.items():
    print("MODEL", n, tris(o.data))

# ---- the map: Map 3 as it is, with its grass, flowers and stones
CX, CY = -40, -46
for o in sc.objects:
    if o.name.endswith(("-TreesArea", "-RocksArea", "-NoBuildArea", "-PlaceForWaterObjects")) or "-DecorKit-" in o.name:
        o.hide_render = True
town = [("Castle", 0, 3.2), ("Church", 4.1, 3.4), ("Barracks", -4.3, 3.5), ("Cottage", 6.6, 3.3), ("Hovel", -7.1, 3.2),
        ("Cottage", -6.6, -1.1), ("Hovel", -4.3, -1.1), ("Cottage", -2.0, -1.1), ("Well", 0, -1.0), ("Tavern", 2.1, -1.1), ("Cottage", 4.5, -1.1), ("Hovel", 6.8, -1.1),
        ("Warehouse", -5.6, -4.1), ("Sawmill", -3.2, -4.1), ("Farm", -.6, -3.8), ("Farm", .4, -3.8), ("Farm", 1.4, -3.8), ("Farm", -.6, -4.8), ("Farm", .4, -4.8), ("Farm", 1.4, -4.8),
        ("Warehouse", 3.6, -4.1), ("Sawmill", 6.0, -4.1), ("Tower", -8.4, .9), ("Tower", 8.6, 1.0), ("Tower", -8.0, -4.2), ("Tower", 8.3, -4.2),
        ("Cottage", -5.6, 6.4), ("Hovel", 4.4, 6.5), ("Tavern", 6.9, 6.2), ("Hovel", -3.3, 6.9)]
trees = [(-9.8, 4.6), (-10.6, 3.2), (-9.4, 6.2), (-11.2, -1.2), (-10.3, -2.6), (10.2, 3.6), (11, 4.8), (9.6, 5.9), (10.7, -1.3), (11.6, -2.4), (-7.6, 8.4), (-1.2, 8.3), (.6, 8.8),
         (2.2, 8.4), (8.8, 8.3), (-10, -6), (10.4, -5.8), (-4.4, -7), (4.6, -7.2), (-12.4, .8), (12.6, .9), (-8.6, 7.4)]
total, spent = 0, []


def put(name, x, y, rot=0, s=1.0):
    global total
    o = models.get(name)
    if not o:
        return
    c = o.copy()
    c.location, c.rotation_euler, c.scale, c.hide_render = (CX + x, CY + y, Z), (0, 0, math.radians(rot)), (s, s, s), False
    sc.collection.objects.link(c)
    if name != "Tree":
        total += tris(o.data)


dg = bpy.context.evaluated_depsgraph_get()
hit = sc.ray_cast(dg, V((CX, CY, 40)), V((0, 0, -1)))
Z = hit[1].z + .01
for n, x, y in town:
    put(n, x, y)
for i, (x, y) in enumerate(trees):
    put("Tree", x, y, i * 47, .95 + .13 * (i % 3))
print("TOWN", len(town), total)
with open(os.path.join(ROOT, "Blender", "Map-3-Summer-decor.csv"), encoding="utf-8") as f:
    for r in csv.DictReader(f):
        x, y = float(r["x"]), float(r["y"])
        if abs(x - CX) > 24 or abs(y - CY) > 24:
            continue
        if any(abs(x - CX - tx) < SIZE.get(n, (2, 2))[0] / 2 + .15 and abs(y - CY - ty) < SIZE.get(n, (2, 2))[1] / 2 + .15 for n, tx, ty in town):
            continue
        o = bpy.data.objects.get("Map-3-DecorKit-%s_%s" % (r["kind"], r["variant"]))
        if o:
            c = o.copy()
            c.location, c.rotation_euler, c.hide_render = (x, y, float(r["z"])), (0, 0, float(r["rot"])), False
            c.scale = (float(r["scale"]),) * 3
            sc.collection.objects.link(c)

# ---- one light for all three, so only the buildings differ
sd = bpy.data.lights.new("Sun", 'SUN')
sd.energy, sd.angle, sd.color = 2.7, math.radians(5), (1, .94, .82)
sun = bpy.data.objects.new("Sun", sd)
sc.collection.objects.link(sun)
sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
sc.world = sc.world or bpy.data.worlds.new("W")
sc.world.use_nodes = True
bg = sc.world.node_tree.nodes.get("Background")
bg.inputs[0].default_value, bg.inputs[1].default_value = (.6, .7, 1, 1), .55
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform, sc.view_settings.look = 'Standard', 'None'
sc.eevee.taa_render_samples = 24
cd = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cd)
sc.collection.objects.link(cam)
sc.camera = cam
cd.clip_end = 500


def shoot(x, y, dist, pitch, file, w=1920, h=1000, fov=60, yaw=0):
    cd.sensor_fit, cd.angle = 'VERTICAL', math.radians(fov)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    p, a, look = math.radians(pitch), math.radians(yaw), V((CX + x, CY + y, Z + .4))
    cam.location = look + V((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p))) * dist
    cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, "town_%s_%s.png" % (SKIN, file))
    bpy.ops.render.render(write_still=True)


# the game's camera (50 degrees, FOV 60; its zoom is 5-25 m), a wide and a near view
shoot(0, .6, 14.5, 50, "wide")
shoot(-1.2, 1.2, 7.6, 50, "near")
# a line-up of the eight new kinds, off the town
CY += 0
for o in list(sc.objects):
    if o.type == 'MESH':
        o.hide_render = True
CX, CY, Z = 300, 300, 0
x = -9.6
for n, w in (("Castle", 5), ("Church", 2.6), ("Barracks", 3.1), ("Cottage", 2.2), ("Warehouse", 2.2), ("Tavern", 2.1), ("Well", 1.2), ("Farm", 1.2)):
    put(n, x + w / 2, 0)
    x += w + .12
bpy.ops.mesh.primitive_plane_add(size=120, location=(300, 300, -.003))
gm = bpy.data.materials.new("Lawn")
gm.use_nodes = True
b = gm.node_tree.nodes["Principled BSDF"]
b.inputs["Base Color"].default_value, b.inputs["Roughness"].default_value, b.inputs["Specular IOR Level"].default_value = (.3, .55, .13, 1), 1, 0
bpy.context.active_object.data.materials.append(gm)
shoot(.62, .3, 23, 42, "kinds", 1920, 560, 17)
