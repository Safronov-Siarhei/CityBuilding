"""The restyled level-1 buildings (styles 5 and 11), every one a function returning a Lean mesh. Used by soft_town.py and
soft_all.py; the first three live in soft_mobile.py. Front is -Y, 1 unit = 1 map cell."""
import math
import os
import random
import sys
from contextlib import contextmanager

from mathutils import Matrix, Vector as V

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import soft_mobile as k  # noqa: E402
from soft_mobile import Lean, arch, at, barrel, door, g, gables, house, log, roof, tiles3d, window  # noqa: E402

CHUNKY = k.CHUNKY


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
        if CHUNKY and cell == 'castle':       # raised corner stones, clear of the doors and windows
            t = V((bx - ax, by - ay, 0)) / L
            nr = V((t.y, -t.x, 0)) * .008
            h = abs(t.x) > .5
            for i in range(max(1, int((z1 - z0) / .3))):
                w = .1 if i % 2 else .06
                for e in (w, L - w):
                    c = V((ax, ay, 0)) + t * e + nr
                    m.box((c.x, c.y, z0 + .17 + i * .3), (w if h else .025, .025 if h else w, .07), 'rock', ch=.015)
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


# ================================================================ shared pieces
T45 = [(.45, .45)] * 40


@contextmanager
def moved(m, x=0, y=0, z=0, rot=0):
    old = m.M
    m.M = old @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rot), 4, 'Z')
    yield
    m.M = old


def plate(m, x0, x1, y0, y1, cell, z=.012):
    m.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], cell, [(.05, .05), (.95, .05), (.95, .95), (.05, .95)])


def disc(m, x, y, r, z, cell, n=10, ry=None):
    m.face([(x + r * math.cos(6.2832 * i / n), y + (ry or r) * math.sin(6.2832 * i / n), z) for i in range(n)], cell, T45[:n])


def drum(m, x, y, r0, r1, z0, z1, cell, n=10, cap=None, smooth=True, ry=1.0, band=(0, 0, 1, 1)):
    """An upright frustum, open below."""
    def P(u, v):
        r, a = r1 + (r0 - r1) * v, 6.2832 * u
        return V((x + r * math.cos(a), y + r * ry * math.sin(a), z1 + (z0 - z1) * v))
    m.grid(P, n, 1, cell, smooth, True, band)
    if cap:
        disc(m, x, y, r1, z1, cap, n, r1 * ry)


def pyramid(m, x, y, z, hw, rise, cell, dark):
    """A square hat with soft corners, like the Tower's."""
    def P(u, v):
        a = 6.2832 * u
        c, s = math.cos(a), math.sin(a)
        q = (abs(c) ** 6 + abs(s) ** 6) ** (-1 / 6)
        r = hw * (1 + (q - 1) * v) * v
        return V((x + r * c, y + r * s, z + rise * g(v)))
    for h in (0, 1):
        m.grid(lambda u, v: P((u + h) / 2, .04 + .96 * v), 8, 3, dark if CHUNKY else cell)
    if CHUNKY:
        tiles3d(m, lambda u, v: P(u, .05 + .95 * min(v, 1)), 3, max(8, round(hw * 18)), cell, dark, True)
    m.grid(lambda u, v: P(u, 1) - V((0, 0, .08 * v)), 16, 1, dark, loop=True, uv=(.3, .4, .7, .6))
    m.ball((x, y, z + rise), .06, 'gold', 1)


def gabled(m, x0, x1, y0, y1, z, rise, cell, dark, turn=False, over=.17, eave=.16, wall=True, face='gable'):
    """The roof with its two gable walls over a box of walls; turn = the gable looks at us."""
    lx, ly = (x1 - x0) / 2, (y1 - y0) / 2
    L, H = (ly, lx) if turn else (lx, ly)
    with moved(m, (x0 + x1) / 2, (y0 + y1) / 2, 0, 90 if turn else 0):
        roof(m, 0, L + over, H + eave, z - .03, z + rise, cell, dark, reps=max(1, round(L / .85)))
        if wall:
            gables(m, 0, H, L - .02, z - .05, z + rise, H + eave, z - .03, face)


def logs(m, x0, x1, y0, y1, z0, z1, n=3, out=.08):
    """Log walls (flat boards where the texture draws them)."""
    if not CHUNKY:
        walls(m, x0, x1, y0, y1, z0, z1, 'wall', .7)
        return
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), ((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2), 'dark')
    r = (z1 - z0) / 2 / n
    for i in range(n):
        z = z0 + r + i * 2 * r
        for y in (y0, y1):
            m.tube([(x0 - out, y, z), (x1 + out, y, z)], r * 1.04, 'wood', 6)
        for x in (x0, x1):
            m.tube([(x, y0 - .02, z), (x, y1 + .02, z)], r * 1.02, 'wood', 6, caps=(0, 0))


def rail(m, a, b, h=.2, step=.33, cell='wood'):
    """A low fence along x or y."""
    a, b = V((*a, 0)), V((*b, 0))
    L = (b - a).length
    n = max(1, round(L / step))
    c, along = (a + b) / 2, abs(b.x - a.x) > abs(b.y - a.y)
    for z in (h * .5, h * .88):
        m.box((c.x, c.y, z), (L / 2, .016, .02) if along else (.016, L / 2, .02), cell)
    for i in range(n + 1):
        p = a + (b - a) * (i / n)
        m.box((p.x, p.y, h / 2 + .02), (.028, .028, h / 2 + .02), 'dark')


def hedge(m, x0, x1, y0, y1, h=.14):
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, h / 2), ((x1 - x0) / 2, (y1 - y0) / 2, h / 2), 'leaf', ch=.03)


def smalltree(m, x, y, s=1.0, fruit=None, cell='leaf'):
    m.box((x, y, .13 * s), (.035 * s, .035 * s, .14 * s), 'dark')
    m.ball((x, y, .42 * s), .23 * s, cell, .95)
    if fruit:
        for a in (3.6, 4.5, 5.5):
            m.ball((x + .2 * s * math.cos(a), y + .2 * s * math.sin(a), (.42 + .07 * math.sin(a * 5)) * s), .04, fruit, 1)


def rock(m, x, y, r, h, top='lawn', n=7, seed=1, cell='rock', tilt=.72):
    rnd = random.Random(seed)
    j = [rnd.uniform(.85, 1.12) for _ in range(n)]
    e = [rnd.uniform(-.06, .06) for _ in range(n)]

    def P(u, v):
        i = round(u * n) % n
        a = 6.2832 * i / n
        q = r * j[i] * (tilt if v < .01 else .97 if v < .6 else 1.06)
        return V((x + q * math.cos(a), y + q * math.sin(a), 0 if v > .99 else (h * .55 if v > .01 else h + e[i])))
    m.grid(P, n, 2, cell, False, True)
    m.face([P(i / n, 0) + V((0, 0, .001)) for i in range(n)], top, T45[:n])


def nuggets(m, x, y, cell, s=1.0):
    for dx, dy, r in ((0, 0, .085), (.11, .03, .065), (-.08, .07, .06)):
        m.ball((x + dx * s, y + dy * s, .035 * s), r * s, cell, .9)


def cart(m, x, y, cell=None, rails=True):
    if rails:
        for dx in (-.07, .07):
            m.box((x + dx, y - .07, .02), (.013, .3, .02), 'iron')
        for i in range(4):
            m.box((x, y - .32 + i * .16, .01), (.13, .025, .012), 'dark')
    m.box((x, y, .13), (.12, .15, .07), 'dark', top=1.12)
    for dx in (-.11, .11):
        for dy in (-.08, .08):
            m.tube([(x + dx - .015, y + dy, .055), (x + dx + .015, y + dy, .055)], .05, 'iron', 6, 'iron')
    if cell:
        m.ball((x, y - .03, .2), .1, cell, .8), m.ball((x + .03, y + .07, .2), .08, cell, .8)


def lamp(m, x, y, h=.62):
    m.box((x, y, h / 2), (.02, .02, h / 2), 'iron')
    m.box((x, y, h + .05), (.045, .045, .055), 'gold')
    m.box((x, y, h + .125), (.065, .065, .025), 'iron', top=.4)


def banner(m, x, z, y, w=.09, h=.4, cell='ridge_b'):
    m.slab([(x - w, z + .06), (x, z), (x + w, z + .06), (x + w, z + h), (x - w, z + h)], y, .03, cell, side='gold')


def coin(m, x, y, z, r=.13):
    m.tube([(x, y - .05, z), (x, y, z)], r, 'gold', 10, 'gold')
    m.tube([(x, y - .065, z), (x, y, z)], r * .6, 'ember', 8, 'ember')


def bed(m, x, y, w, d, dots):
    m.box((x, y, .04), (w, d, .04), 'dark', ch=.015)
    n = max(1, round(w / .11))
    for i in range(n):
        for j in (-.5, .5):
            m.ball((x - w + (2 * i + 1) * w / n, y + j * d, .09), .055, dots[(i + (j > 0)) % len(dots)], .9)


def wheel(m, x, y, z, r, cell='dark'):
    m.tube([(x - .03, y, z), (x + .03, y, z)], r, cell, 9, 'wood')
    m.tube([(x - .045, y, z), (x + .045, y, z)], r * .3, 'iron', 6, 'iron')


def win(m, xs, z, y, w=.26, h=.3, n='-y'):
    for x in xs:
        m.slab(at(arch(w, h), x, z), y, .045, 'window', n)


def step(m, x, y, w=.22):
    m.box((x, y, .05), (w, .1, .05), 'stone', ch=.025, band=.33)


# ================================================================ homes and services
def manor():
    m = Lean("Manor")
    halftimber(m, -1.3, 1.3, .35, 1.3, .72, 1.3)
    gabled(m, -1.35, 1.35, .3, 1.35, 1.3, .68, 'roof', 'ridge_r')
    halftimber(m, .5, 1.3, -.95, .4, .72, 1.3)
    gabled(m, .45, 1.35, -1.0, .7, 1.3, .6, 'roof', 'ridge_r', True)
    door(m, -.2, .1, .35, .42, .6)
    m.box((-.2, .1, .78), (.34, .22, .04), 'ridge_r', top=.8)
    for x in (-.48, .08):
        m.box((x, -.06, .38), (.03, .03, .38), 'dark')
    win(m, (-.95, -.62), .28, .35), win(m, (-1.0, -.55, -.1), .84, .3)
    win(m, (.9,), .26, -.95, .34, .36), win(m, (.72, 1.08), .84, -1.0)
    chimney(m, -.8, 1.0, 1.85), chimney(m, .1, 1.0, 1.85)
    plate(m, -1.4, .38, -1.35, .2, 'lawn')
    plate(m, -.36, -.04, -1.35, .3, 'sand', .02)
    for a in ((-1.42, -.4, -1.42, -1.28), (.0, .42, -1.42, -1.28), (-1.42, -1.28, -1.28, .2)):
        hedge(m, *a)
    for x, y in ((-.9, -.5), (.2, -.75)):
        smalltree(m, x, y, .8, 'red')
    bed(m, -.95, -1.0, .24, .09, ('red', 'gold', 'pink'))
    step(m, -.2, .02, .3)
    return m


def buildershouse():
    m = Lean("BuilderHouse")
    footing(m, -.36, .3, -.22, .38)
    walls(m, -.36, .3, -.22, .38, .1, .6, 'castle', .5)
    gabled(m, -.36, .3, -.22, .38, .6, .42, 'roof', 'ridge_r', True, .1, .1)
    door(m, -.03, .1, -.22, .3, .44)
    m.box((-.24, .2, .86), (.09, .09, .22), 'stone', ch=.02), m.box((-.24, .2, 1.08), (.12, .12, .03), 'iron')
    m.box((.42, -.2, .6), (.13, .02, .02), 'dark')
    m.box((.44, -.2, .47), (.1, .025, .08), 'gold')
    crate(m, .4, -.32, .07), m.box((.4, -.08, .07), (.09, .08, .07), 'white', ch=.015), m.box((.38, -.1, .19), (.07, .06, .05), 'white', ch=.015)
    m.box((-.15, -.4, .05), (.13, .07, .05), 'plank', cap='white')
    m.box((-.05, -.4, .17), (.012, .012, .1), 'wood')
    return m


def taxhouse():
    m = Lean("TaxHouse")
    m.box((0, 0, .04), (.93, .93, .04), 'stone', ch=.02, band=.2)
    walls(m, -.68, .68, -.36, .68, .06, .78, 'castle')
    beam(m, -.68, .68, -.36, .68, .8)
    logs(m, -.7, .7, -.38, .7, .82, 1.4, 2)
    gabled(m, -.72, .72, -.4, .72, 1.4, .72, 'straw', 'ridge_y')
    door(m, 0, .08, -.36, .36, .56)
    win(m, (-.44, .44), .26, -.36), win(m, (-.42, .42), .92, -.5, .3, .34)
    coin(m, 0, -.52, 1.08, .17)
    m.box((-.6, -.68, .15), (.17, .11, .08), 'dark', cap='gold'), m.box((-.6, -.57, .28), (.17, .02, .1), 'dark')
    m.box((.1, -.72, .2), (.26, .08, .03), 'plank')
    for x in (-.1, .3):
        m.box((x, -.72, .12), (.03, .06, .07), 'dark')
    for i, x in enumerate((0, .12, .22)):
        m.tube([(x, -.72, .22), (x, -.72, .26 + .03 * i)], .045, 'gold', 7, 'gold', (0, 1))
    nuggets(m, .62, -.7, 'gold')
    return m


def diplomacyhall():
    m = Lean("DiplomacyHall")
    footing(m, -1.25, 1.25, .2, 1.5)
    walls(m, -1.25, 1.25, .2, 1.5, .1, 1.2, 'castle', .7)
    gabled(m, -1.25, 1.25, .2, 1.5, 1.2, .8, 'blue', 'ridge_b')
    # the portico: four white columns under their own gable
    for i in range(3):
        m.box((0, -.35 - .1 * i, .19 - .05 * i), (.72, .42, .05), 'white', ch=.02)
    for x in (-.58, -.2, .2, .58):
        drum(m, x, -.6, .075, .065, .2, 1.0, 'white', 8)
        m.box((x, -.6, .23), (.1, .1, .03), 'white'), m.box((x, -.6, 1.0), (.1, .1, .03), 'white')
    m.box((0, -.25, 1.07), (.72, .45, .05), 'white')
    gabled(m, -.68, .68, -.66, .5, 1.12, .52, 'blue', 'ridge_b', True, .08, .1, face='trim')
    coin(m, 0, -.72, 1.32, .1)
    m.slab(at(arch(.46, .7), 0, .2), .2, .05, 'door')
    win(m, (-.95, .95), .5, .2, .34, .5)
    plate(m, -.28, .28, -1.75, -.75, 'sand')
    flag(m, -1.35, -1.0, 0, 1.4, 'red'), flag(m, 1.35, -1.0, 0, 1.4, 'ridge_b')
    for x, y in ((-1.5, -.2), (1.55, .1)):
        smalltree(m, x, y, 1.1)
    for x in (-.55, .55):
        m.ball((x, -1.1, .08), .13, 'leaf'), m.ball((x, -1.5, .08), .13, 'leaf')
    return m


def healerhouse():
    m = Lean("HealerHouse")
    footing(m, -.68, .68, -.1, 1.75)
    walls(m, -.68, .68, -.1, 1.75, .1, .8, 'plaster', .56)
    gabled(m, -.68, .68, -.1, 1.75, .8, .82, 'roof', 'ridge_r', True, face='trim')
    door(m, 0, .1, -.1, .36, .56)
    win(m, (-.42, .42), .3, -.1), win(m, (.35, .95, 1.45), .3, .68, .3, .34, '+x'), win(m, (-.35, -.95, -1.45), .3, -.68, .3, .34, '-x')
    m.box((0, -.2, 1.12), (.17, .02, .055), 'red'), m.box((0, -.2, 1.12), (.055, .021, .17), 'red')
    chimney(m, .3, 1.2, 1.4)
    plate(m, -.14, .14, -1.9, -.2, 'sand')
    for y, a in ((-.7, ('leaf', 'white')), (-1.35, ('violet', 'leaf'))):
        for x in (-.52, .52):
            bed(m, x, y, .3, .2, a if x < 0 else ('gold', 'leaf') if y > -1 else ('pink', 'leaf'))
    rail(m, (-.9, -1.85), (-.2, -1.85)), rail(m, (.2, -1.85), (.9, -1.85))
    m.box((.45, -.32, .13), (.2, .06, .02), 'plank')
    return m


def firebrigade():
    m = Lean("FireBrigade")
    footing(m, -.8, .35, -.35, .8)
    walls(m, -.8, .35, -.35, .8, .1, .74, 'castle')
    gabled(m, -.8, .35, -.35, .8, .74, .66, 'roof', 'ridge_r', True, face='trim')
    m.box((-.22, -.38, .36), (.36, .03, .28), 'white'), m.box((-.22, -.4, .34), (.31, .03, .25), 'red')
    for s in (-1, 1):
        m.box((-.22 + s * .155, -.435, .34), (.13, .01, .02), 'white')
    m.box((-.22, -.435, .34), (.015, .012, .25), 'white')
    m.ball((-.22, -.47, .95), .1, 'gold', 1)
    # the watch tower
    m.box((.66, .5, .07), (.27, .27, .07), 'stone', ch=.03, band=.33)
    walls(m, .45, .87, .29, .71, .1, 1.1, 'castle', .5)
    m.box((.66, .5, 1.13), (.27, .27, .04), 'plank')
    for x in (.47, .85):
        for y in (.31, .69):
            m.box((x, y, 1.3), (.025, .025, .15), 'dark')
    pyramid(m, .66, .5, 1.42, .3, .34, 'roof', 'ridge_r')
    m.ball((.66, .5, 1.3), .08, 'gold', 1)
    for x in (.58, .74):
        m.box((x, .25, .55), (.015, .015, .55), 'wood')
    for i in range(5):
        m.box((.66, .25, .18 + i * .18), (.08, .012, .012), 'wood')
    # the pump cart
    m.box((.2, -.7, .16), (.26, .12, .03), 'dark')
    m.tube([(0, -.7, .3), (.38, -.7, .3)], .13, 'red', 8, 'gold')
    for y in (-.86, -.54):
        with moved(m, .2, y, 0, 90):
            wheel(m, 0, 0, .12, .12)
    for i in range(3):
        drum(m, .58 + i * .13, -.35, .04, .055, 0, .1, 'red', 7, 'water')
    return m


def laboratory():
    m = Lean("Laboratory")
    footing(m, -1.75, .75, .35, 1.6)
    walls(m, -1.75, .75, .35, 1.6, .1, 1.2, 'castle', .7)
    gabled(m, -1.75, .75, .35, 1.6, 1.2, .78, 'roof', 'ridge_r')
    m.slab(at(arch(.46, .7), -.5, .1), .35, .06, 'door')
    win(m, (-1.4, -1.0, 0, .4), .4, .35, .28, .46)
    banner(m, -.86, .55, .35, .07, .36, 'violet'), banner(m, -.14, .55, .35, .07, .36, 'violet')
    chimney(m, -1.3, 1.2, 1.8)
    # the observatory
    drum(m, 1.2, 1.1, .56, .5, .0, 1.62, 'castle', 10)
    drum(m, 1.2, 1.1, .6, .6, 1.56, 1.68, 'stone', 10, 'stone', band=(0, 0, 1, .33))
    m.grid(lambda u, v: V((1.2 + .52 * math.sin(1.571 * (.02 + .98 * v)) * math.cos(6.2832 * u), 1.1 + .52 * math.sin(1.571 * (.02 + .98 * v)) * math.sin(6.2832 * u), 1.68 + .56 * math.cos(1.571 * v))), 12, 4, 'ridge_v', loop=True, uv=(.3, .3, .7, .7))
    for a in range(0, 360, 60):
        with moved(m, 1.2, 1.1, 0, a):
            m.tube([(0, -.54 * math.sin(t), 1.68 + .575 * math.cos(t)) for t in (1.5, 1.0, .5, .1)], .03, 'gold', 4, 'gold', (0, 0))
    m.tube([(1.2, .75, 2.0), (1.2, .42, 2.2)], [.1, .13], 'gold', 8, 'water')
    for z in (.45, 1.05):
        for a in (-35, 25):
            with moved(m, 1.2, 1.1, 0, a):
                win(m, (0,), z, -.535, .2, .34)
    # the garden
    plate(m, -1.9, 1.9, -1.9, .2, 'lawn'), plate(m, -.68, -.32, -1.9, .3, 'sand', .02)
    m.box((-1.3, -.7, .22), (.32, .13, .03), 'plank')
    for x in (-1.55, -1.05):
        m.box((x, -.7, .1), (.03, .1, .1), 'dark')
    for i, c in enumerate(('crystal', 'water', 'red', 'gold')):
        drum(m, -1.52 + .15 * i, -.7, .05, .02, .25, .36, c, 6, c)
    disc(m, .75, -.8, .42, .02, 'stone', 12)
    drum(m, .75, -.8, .1, .08, 0, .32, 'stone', 8), drum(m, .75, -.8, .19, .19, .3, .36, 'white', 10, 'white')
    m.box((.75, -.8, .42), (.015, .09, .06), 'gold', top=.3)
    for x, y in ((1.55, -1.3), (.1, -1.5), (1.5, -.1)):
        smalltree(m, x, y, .95)
    bed(m, -1.3, -1.5, .35, .12, ('violet', 'pink', 'gold')), bed(m, .55, .02, .45, .09, ('violet', 'white'))
    return m


# ================================================================ stores
def barrels(m, pts):
    for x, y in pts:
        barrel(m, x, y)


def granary():
    m = Lean("Granary")
    footing(m, -.78, .78, -.22, .36)
    walls(m, -.78, .78, -.22, .36, .1, .62, 'castle')
    gabled(m, -.78, .78, -.22, .36, .62, .44, 'crimson', 'ridge_c', over=.1, eave=.12)
    door(m, -.42, .1, -.22, .3, .44), win(m, (.02, .42), .22, -.22, .26, .3)
    drum(m, .62, -.38, .07, .085, 0, .14, 'wood', 8, 'gold'), drum(m, .82, -.34, .07, .085, 0, .14, 'wood', 8, 'red')
    m.ball((.2, -.38, .06), .09, 'sand'), drum(m, -.75, -.38, .07, .085, 0, .14, 'wood', 8, 'leaf')
    return m


def biggranary():
    m = Lean("BigGranary")
    footing(m, -1.2, 1.2, -.05, .8)
    walls(m, -1.2, 1.2, -.05, .8, .1, .85, 'castle')
    gabled(m, -1.2, 1.2, -.05, .8, .85, .62, 'crimson', 'ridge_c')
    # the porch
    m.box((0, -.42, .07), (1.2, .32, .07), 'plank', ch=.02, band=.3)
    for x in (-1.12, -.4, .4, 1.12):
        m.box((x, -.68, .4), (.035, .035, .28), 'dark')
    m.face([(-1.3, -.8, .66), (1.3, -.8, .66), (1.3, -.1, .92), (-1.3, -.1, .92)], 'crimson', [(0, 0), (1, 0), (1, 1), (0, 1)])
    m.box((0, -.8, .64), (1.3, .03, .035), 'ridge_c')
    door(m, 0, .1, -.05, .42, .6), win(m, (-.75, .75), .3, -.05)
    for x, c in ((-.85, 'leaf'), (-.55, 'copper'), (.6, 'red')):
        m.box((x, -.55, .2), (.13, .1, .06), 'plank')
        for d in (-.06, .06):
            m.ball((x + d, -.55, .27), .065, c, .9)
    barrels(m, ((-1.25, -.88), (-1.0, -.9)))
    cart(m, .95, -.84, 'gold', False)
    return m


def treasury():
    m = Lean("Treasury")
    footing(m, -1.05, 1.05, -.45, .75)
    walls(m, -1.05, 1.05, -.45, .75, .1, 1.25, 'castle')
    beam(m, -1.05, 1.05, -.45, .75, .72, 'stone', .04)
    for x in (-1.05, 1.05):
        m.box((x, -.45, .66), (.09, .09, .6), 'stone', ch=.03)
    gabled(m, -1.05, 1.05, -.45, .75, 1.25, .68, 'crimson', 'ridge_c')
    door(m, 0, .1, -.45, .44, .6), win(m, (-.62, .62), .3, -.45), win(m, (-.62, .62), .84, -.45)
    coin(m, 0, -.48, .98, .16)
    for x in (-1.25, 1.25):
        m.ball((x, .15, 1.98), .07, 'gold', 1)
    lamp(m, -.42, -.75, .4), lamp(m, .42, -.75, .4)
    step(m, 0, -.62, .3), plate(m, -.25, .25, -.95, -.6, 'stone')
    m.box((.85, -.75, .09), (.15, .1, .09), 'dark', cap='gold')
    return m


def bigtreasury():
    m = Lean("BigTreasury")
    footing(m, -1.2, 1.2, -.2, 1.15)
    walls(m, -1.2, 1.2, -.2, 1.15, .1, 1.4, 'castle')
    gabled(m, -1.2, 1.2, -.2, 1.15, 1.4, .72, 'crimson', 'ridge_c', over=.05)
    for x in (-1.5, 1.5):
        m.box((x, .1, .07), (.5, .56, .07), 'stone', ch=.03, band=.33)
        walls(m, x - .42, x + .42, -.38, .58, .1, 1.62, 'castle')
        beam(m, x - .42, x + .42, -.38, .58, .82, 'stone', .04)
        pyramid(m, x, .1, 1.62, .5, .78, 'crimson', 'ridge_c')
        win(m, (x,), .3, -.38, .28, .36), win(m, (x,), 1.02, -.38, .28, .36)
    m.box((0, -.28, .7), (.42, .1, .68), 'stone', ch=.04)
    m.slab(at(arch(.54, .74), 0, .1), -.38, .05, 'door')
    coin(m, 0, -.38, 1.13, .17)
    for x in (-.72, .72):
        win(m, (x,), .3, -.2, .28, .36), win(m, (x,), .92, -.2, .28, .36)
        banner(m, x * .58 + (.03 if x > 0 else -.03), .75, -.38, .055, .4, 'red')
    lamp(m, -.5, -.85, .5), lamp(m, .5, -.85, .5)
    step(m, 0, -.5, .4), plate(m, -.32, .32, -1.35, -.55, 'stone')
    m.box((.95, -.75, .1), (.17, .11, .1), 'dark', cap='gold'), nuggets(m, 1.25, -.8, 'gold')
    return m


def bigwarehouse():
    m = Lean("BigWarehouse")
    plate(m, -1.0, 1.4, -1.42, .1, 'sand')
    footing(m, -1.2, 1.2, 0, 1.2)
    walls(m, -1.2, 1.2, 0, 1.2, .1, .78, 'castle')
    beam(m, -1.2, 1.2, 0, 1.2, .8)
    logs(m, -1.22, 1.22, 0, 1.22, .84, 1.4, 2)
    gabled(m, -1.24, 1.24, 0, 1.22, 1.4, .64, 'crimson', 'ridge_c')
    for x in (-.62, .62):
        m.slab(at(arch(.56, .6), x, .1), 0, .05, 'gate')
        for s in (-1, 1):
            m.box((x + s * .4, -.05, .34), (.1, .02, .24), 'red'), m.box((x + s * .4, -.075, .34), (.1, .01, .02), 'white')
    win(m, (-.8, 0, .8), .94, -.14, .28, .32)
    m.box((0, -.3, 1.28), (.03, .3, .03), 'dark'), m.box((0, -.55, 1.08), (.01, .01, .18), 'sand')
    crate(m, 0, -.55, .1, .72)
    chimney(m, -.7, .85, 1.85)
    for x, z in ((-1.25, .08), (-1.08, .08), (-1.165, .22)):
        log(m, (x, -.7, z), 'y', .26, .08)
    cart(m, .15, -.95, None, False), crate(m, .95, -.55, .14), crate(m, 1.2, -.4, .11, rot=15), crate(m, 1.0, -.52, .1, .28, 20)
    m.box((-.4, -.95, .06), (.2, .1, .06), 'white', ch=.015), m.box((-.35, -.95, .17), (.13, .08, .05), 'white', ch=.015)
    nuggets(m, .85, -1.1, 'iron', 1.3)
    return m


# ================================================================ mines and workshops
def hill(m, seed=1, top='lawn'):
    for i, (x, y, r, h) in enumerate(((-.62, .5, .36, .72), (-.12, .58, .44, 1.12), (.38, .62, .4, .86), (-.76, -.02, .24, .42), (.72, .5, .26, .62))):
        rock(m, x, y, r, h, top, seed=seed + i)


def adit(m, x, y, w=.5, h=.62, frame='wood'):
    """The way in: a dark arch in a timber frame, a small slate roof over it."""
    m.box((x, y + .22, h / 2 + .04), (w / 2 + .1, .24, h / 2 + .04), 'rock')
    m.slab([(x - w / 2, .02), (x + w / 2, .02), (x + w / 2, h), (x - w / 2, h)], y - .02, .01, 'void')
    for s in (-1, 1):
        m.box((x + s * w / 2, y - .05, h / 2 + .02), (.05, .05, h / 2 + .02), frame)
    m.box((x, y - .05, h + .03), (w / 2 + .12, .06, .05), frame)


def lean_to(m, x, y, w, d, z, cell='slate', dark='ridge_s', drop=.18):
    m.face([(x - w, y - d, z - drop), (x + w, y - d, z - drop), (x + w, y + d, z), (x - w, y + d, z)], cell, [(0, 0), (1, 0), (1, 1), (0, 1)])
    m.box((x, y - d, z - drop - .02), (w + .01, .025, .035), dark)
    for s in (-1, 1):
        m.tube([(x + s * w, y - d - .02, z - drop + .01), (x + s * w, y + d, z + .01)], .03, 'trim', 4, 'trim')


def shed(m, x, y, w=.27, d=.24, h=.5):
    logs(m, x - w, x + w, y - d, y + d, 0, h, 2, .04)
    gabled(m, x - w, x + w, y - d, y + d, h, .28, 'slate', 'ridge_s', over=.06, eave=.08)
    door(m, x, .02, y - d - (.1 if CHUNKY else 0), .24, .38)


def ore_mine(name, cell, extra, frame='wood'):
    m = Lean(name)
    hill(m, len(name))
    adit(m, -.08, .0, frame=frame)
    lean_to(m, -.08, -.02, .4, .2, .86)
    shed(m, .62, -.05)
    cart(m, -.08, -.42, cell)
    lamp(m, -.52, -.28)
    for x, y, z in ((-.62, .13, .42), (-.35, .2, .8), (.12, .2, .9), (.5, .3, .72), (-.82, -.2, .25)):
        m.ball((x, y, z), .075, cell, 1)
    nuggets(m, -.66, -.62, cell, 1.25)
    extra(m)
    return m


def ironmine():
    return ore_mine("IronMine", 'iron', lambda m: (crate(m, .62, -.62, .1), m.box((.24, -.2, .3), (.015, .015, .28), 'wood'), m.box((.24, -.2, .56), (.1, .02, .02), 'steel')))


def coppermine():
    def extra(m):
        m.tube([(-.86, -.35, .4), (-.56, -.85, .12)], .07, 'wood', 6, 'wood')
        m.face([(-.92, -.36, .46), (-.62, -.88, .18), (-.52, -.84, .18), (-.8, -.32, .46)], 'water', T45[:4])
        m.box((-.86, -.36, .18), (.025, .025, .18), 'dark'), barrel(m, -.86, -.12)
        crate(m, .58, -.62, .1), crate(m, .6, -.62, .07, .2, 20)
    return ore_mine("CopperMine", 'copper', extra)


def goldmine():
    def extra(m):
        lamp(m, .32, -.3)
        m.box((.6, -.66, .1), (.15, .1, .1), 'dark', cap='gold'), nuggets(m, .6, -.66, 'gold', .8)
        m.ball((.6, -.66, .22), .09, 'gold')
    return ore_mine("GoldMine", 'gold', extra, 'white')


def coalmine():
    m = Lean("CoalMine")
    hill(m, 5)
    shed(m, .6, -.02)
    cx, cy = -.2, -.12
    m.box((cx, cy, .06), (.26, .26, .06), 'stone', ch=.02, cap='void')
    for x in (-1, 1):
        for y in (-1, 1):
            m.tube([(cx + x * .24, cy + y * .24, .1), (cx + x * .09, cy + y * .09, 1.15)], .035, 'dark', 5, 'dark', (0, 0))
    m.box((cx, cy, 1.18), (.17, .15, .04), 'plank')
    with moved(m, cx, cy, 0, 90):
        wheel(m, 0, 0, 1.36, .17)
    m.box((cx, cy, .65), (.012, .012, .5), 'sand')
    for x, y, z in ((-.62, .13, .42), (-.35, .2, .8), (.12, .2, .9), (.5, .3, .72)):
        m.ball((x, y, z), .08, 'void', 1)
    cart(m, .1, -.6, 'void'), nuggets(m, .55, -.6, 'void', 1.5), lamp(m, .28, -.3)
    for x, z in ((-.78, .07), (-.63, .07)):
        log(m, (x, -.62, z), 'y', .2, .07)
    return m


def quarry():
    m = Lean("Quarry")
    for i, (x, y, r, h) in enumerate(((-.7, .5, .32, .6), (-.2, .72, .36, 1.12), (.3, .72, .32, .95), (-.84, -.05, .2, .36))):
        rock(m, x, y, r, h, seed=11 + i)
    for i in range(4):       # the cut steps
        m.box((-.12, .46 - i * .24, (.86 - i * .22) / 2), (.42 - .02 * i, .14, (.86 - i * .22) / 2), 'white', ch=.02)
    m.box((.1, -.02, .52), (.13, .1, .09), 'white', ch=.02), m.box((-.32, -.28, .3), (.12, .1, .08), 'white', ch=.02)
    m.box((.62, .12, .5), (.05, .05, .5), 'dark')
    m.tube([(.62, .12, .98), (.36, -.42, 1.12)], .035, 'wood', 5, 'wood'), m.tube([(.62, .12, .6), (.48, -.18, 1.02)], .025, 'wood', 5, 'wood')
    m.box((.36, -.42, .82), (.01, .01, .28), 'sand'), m.box((.36, -.42, .46), (.11, .11, .1), 'white', ch=.02)
    m.box((.66, .35, .3), (.2, .2, .3), 'wood'), lean_to(m, .66, .33, .26, .28, .74)
    m.box((.1, -.78, .05), (.24, .13, .025), 'dark')
    for x, z in ((0, .14), (.2, .14), (.1, .27)):
        m.box((x, -.78, z), (.085, .09, .06), 'white', ch=.012)
    for x, y, s in ((.65, -.5, .11), (.8, -.32, .09), (-.55, -.72, .1)):
        m.box((x, y, s), (s, s, s), 'white', ch=.02, rot=20)
    return m


def crystalmine():
    m = Lean("CrystalMine")
    hill(m, 21)
    def shard(x, y, z, r, h, lx=0, ly=0, cell='crystal'):
        ring = [V((x + r * math.cos(6.2832 * i / 5), y + r * math.sin(6.2832 * i / 5), z)) for i in range(5)]
        up = [p + V((lx * .7, ly * .7, h * .7)) for p in ring]
        tip = V((x + lx, y + ly, z + h))
        for i in range(5):
            q = (i + 1) % 5
            m.face([ring[i], ring[q], up[q], up[i]], cell if i % 2 else 'ridge_v', T45[:4])
            m.face([up[i], up[q], tip], 'violet' if CHUNKY and i % 2 else cell, T45[:3])
    for a in ((-.12, .55, 1.0, .13, .85, 0, 0), (-.36, .5, .9, .08, .5, -.12, 0), (.14, .5, .9, .09, .55, .12, 0), (-.72, .4, .6, .1, .55, -.16, -.03), (-.88, .25, .3, .07, .4, -.1, -.05),
              (.66, .48, .5, .1, .62, .16, 0), (.8, .28, .1, .08, .45, .12, -.05), (-.86, -.28, 0, .05, .24, -.05, 0), (.88, -.45, 0, .05, .22, .04, 0)):
        shard(*a)
    plate(m, -.5, .45, -.9, .1, 'stone')
    m.box((-.08, .05, .4), (.42, .2, .4), 'white', ch=.03)
    m.slab(at(arch(.44, .6), -.08, .02), -.15, .02, 'void')
    m.slab(at(arch(.3, .44), -.08, .04), -.17, .01, 'crystal')
    for x in (-.42, .26):
        m.box((x, -.17, .38), (.06, .05, .38), 'white', ch=.02)
        banner(m, x, .3, -.22, .045, .32)
    m.slab([(-.56, .82), (.4, .82), (-.08, 1.08)], -.12, .08, 'white', side='gold')
    m.ball((-.08, -.22, .92), .06, 'gold', 1)
    cart(m, -.08, -.55, 'crystal')
    lamp(m, -.55, -.35, .5), lamp(m, .5, -.35, .5)
    m.box((.68, -.5, .1), (.15, .1, .1), 'dark', cap='gold'), m.ball((.68, -.5, .21), .09, 'crystal'), m.box((.68, -.38, .26), (.15, .02, .09), 'gold')
    m.box((-.7, -.62, .2), (.18, .1, .02), 'plank'), m.box((-.7, -.62, .1), (.03, .06, .09), 'dark'), m.ball((-.7, -.62, .25), .06, 'crystal')
    return m


def smelter():
    m = Lean("Smelter")
    plate(m, -.95, .95, -1.42, .2, 'stone')
    footing(m, -.72, .72, .1, 1.25)
    walls(m, -.72, .72, .1, 1.25, .1, .86, 'castle')
    gabled(m, -.72, .72, .1, 1.25, .86, .84, 'slate', 'ridge_s', True)
    door(m, .42, .1, .1, .32, .52)
    # the furnace
    m.box((-.25, -.18, .22), (.32, .3, .22), 'rock', ch=.05)
    drum(m, -.25, -.15, .27, .19, .4, 1.62, 'castle' if not CHUNKY else 'rock', 9)
    for z in (.62, 1.0, 1.4):
        r = .27 - .08 * (z - .4) / 1.22 + .02
        drum(m, -.25, -.15, r, r, z, z + .07, 'iron', 9)
    drum(m, -.25, -.15, .23, .23, 1.58, 1.7, 'stone', 9, 'ember', band=(0, 0, 1, .33))
    m.slab(at(arch(.3, .32), -.25, .04), -.48, .03, 'ember', side='iron')
    m.box((.28, -.5, .12), (.05, .05, .12), 'dark'), m.box((.28, -.5, .28), (.13, .06, .05), 'iron')
    barrel(m, .66, -.3)
    m.box((.55, -.95, .07), (.24, .16, .07), 'dark', ch=.02)
    for x in (.43, .56, .69):
        m.box((x, -.95, .16), (.045, .1, .03), 'gold' if x < .5 else 'copper' if x < .6 else 'steel', top=.8)
    nuggets(m, -.62, -.85, 'void', 1.5), nuggets(m, -.2, -1.1, 'copper', 1.2), nuggets(m, .15, -1.05, 'iron', 1.1)
    crate(m, -.75, -.4, .11)
    return m


# ================================================================ food
def fisherhut():
    m = Lean("FisherHut")
    m.box((-.12, .05, .05), (.36, .36, .05), 'stone', ch=.02, band=.33)
    logs(m, -.38, .14, -.2, .3, .08, .56, 2, .05)
    gabled(m, -.4, .16, -.22, .32, .56, .4, 'straw', 'ridge_y', over=.08, eave=.1)
    door(m, -.12, .08, -.3, .26, .42)
    for y in (-.32, .36):
        m.box((.36, y, .34), (.022, .022, .34), 'dark')
    m.box((.36, .02, .66), (.02, .36, .018), 'wood')
    for i in range(4):      # fish on the line
        m.box((.36, -.2 + i * .15, .53), (.012, .035, .09), 'water' if i % 2 else 'steel', top=.5)
    barrel(m, .12, -.38), drum(m, -.32, -.42, .06, .075, 0, .1, 'wood', 7, 'steel')
    m.box((-.12, -.42, .03), (.12, .07, .03), 'plank')
    return m


def hunterhut():
    m = Lean("HunterHut")
    m.box((-.12, .08, .05), (.34, .36, .05), 'stone', ch=.02, band=.33)
    logs(m, -.36, .12, -.18, .34, .08, .62, 2, .05)
    gabled(m, -.38, .14, -.2, .36, .62, .42, 'straw', 'ridge_y', True, .1, .1)
    door(m, -.12, .08, -.3, .26, .44)
    for s in (-1, 1):       # antlers
        m.tube([(-.12 + s * .02, -.36, .84), (-.12 + s * .13, -.4, .95), (-.12 + s * .12, -.42, 1.1)], .022, 'trim', 4, 'trim')
        m.tube([(-.12 + s * .12, -.4, .94), (-.12 + s * .21, -.42, 1.02)], .018, 'trim', 4, 'trim')
    for x in (.24, .46):
        m.box((x, -.18, .26), (.02, .02, .26), 'dark')
    for z in (.08, .48):
        m.box((.35, -.18, z), (.13, .018, .018), 'wood')
    m.slab([(.27, .14), (.43, .14), (.4, .3), (.44, .43), (.26, .43), (.3, .3)], -.18, .01, 'copper')
    for x, z in ((-.36, .055), (-.24, .055), (-.3, .15)):
        log(m, (x, -.42, z), 'y', .07, .055)
    m.tube([(.1, -.4, 0), (.1, -.4, .1)], .07, 'dark', 7, 'logend', (0, 1))
    return m


def orchard():
    m = Lean("Orchard")
    plate(m, -1.42, 1.42, -1.42, 1.42, 'lawn')
    for a, b in (((-1.42, 1.42), (1.42, 1.42)), ((-1.42, -1.42), (-1.42, 1.42)), ((1.42, -1.42), (1.42, 1.42)), ((-1.42, -1.42), (-.3, -1.42)), ((.3, -1.42), (1.42, -1.42))):
        rail(m, a, b, .2, .47)
    for i, (x, y) in enumerate(((-.95, .95), (0, .95), (.95, .95), (-.95, .15), (0, .15), (.95, .15), (.35, -.75), (1.05, -.75))):
        smalltree(m, x, y, 1.45, ('red', 'gold')[i % 2])
    logs(m, -1.15, -.55, -1.05, -.55, .02, .5, 2, .05)
    gabled(m, -1.17, -.53, -1.07, -.53, .5, .34, 'straw', 'ridge_y', over=.08, eave=.1)
    door(m, -.85, .03, -1.15, .26, .4)
    crate(m, -.2, -1.05, .1), m.ball((-.2, -1.05, .22), .07, 'red'), m.ball((-.13, -1.08, .21), .055, 'red'), crate(m, .02, -1.12, .08, rot=20)
    return m


def pigfarm():
    m = Lean("PigFarm")
    plate(m, -1.42, 1.42, -1.92, 1.0, 'sand')
    m.box((0, 1.35, .05), (1.32, .5, .05), 'stone', ch=.02, band=.2)
    logs(m, -1.22, 1.22, .95, 1.72, .08, .68, 2)
    gabled(m, -1.26, 1.26, .92, 1.74, .68, .58, 'straw', 'ridge_y')
    for x in (-.8, 0, .8):
        m.slab([(x - .2, .04), (x + .2, .04), (x + .2, .5), (x - .2, .5)], .8, .03, 'void', side='wood')
    for a, b in (((-1.42, -1.92), (-1.42, .75)), ((1.42, -1.92), (1.42, .75)), ((-1.42, -1.92), (-.35, -1.92)), ((.35, -1.92), (1.42, -1.92))):
        rail(m, a, b, .24, .45)
    disc(m, -.1, -.75, .5, .02, 'dark', 11, .32)
    m.box((-.3, .45, .09), (.45, .1, .09), 'wood', cap='water')

    def pig(x, y, rot, s=1.0):
        with moved(m, x, y, 0, rot):
            m.tube([(-.2 * s, 0, .19 * s), (-.12 * s, 0, .2 * s), (.1 * s, 0, .2 * s), (.18 * s, 0, .21 * s)], [.07 * s, .125 * s, .125 * s, .09 * s], 'pink', 8, 'pink')
            m.ball((.23 * s, 0, .23 * s), .095 * s, 'pink', 1)
            m.tube([(.29 * s, 0, .22 * s), (.345 * s, 0, .22 * s)], .042 * s, 'copper', 6, 'copper')
            for dx in (-.11, .11):
                for dy in (-.06, .06):
                    m.box((dx * s, dy * s, .05 * s), (.028 * s, .028 * s, .06 * s), 'pink')
            for dy in (-.055, .055):
                m.box((.2 * s, dy * s, .33 * s), (.03 * s, .025 * s, .03 * s), 'pink', top=.2)
    for a in ((.35, -.3, 200), (-.15, -.72, 20), (.85, -.7, 120), (-.8, -.2, -30), (.7, .25, 170), (-.75, -1.3, 60, .7), (-.45, -1.45, 10, .65), (.2, -1.35, 150, .7)):
        pig(*a)
    for x, y, z in ((-1.12, .5, .11), (-1.12, .2, .11), (-1.12, .36, .32)):
        m.tube([(x - .15, y, z), (x + .15, y, z)], .12, 'gold', 8, 'straw')
    logs(m, .85, 1.25, -1.6, -1.2, 0, .3, 1, .03)
    gabled(m, .83, 1.27, -1.62, -1.18, .3, .24, 'straw', 'ridge_y', over=.07, eave=.08)
    barrel(m, 1.2, .5)
    return m


def baker():
    m = Lean("Baker")
    footing(m, -.36, .36, -.45, .78)
    walls(m, -.36, .36, -.45, .78, .1, .62, 'plaster', .5)
    gabled(m, -.36, .36, -.45, .78, .62, .5, 'straw', 'ridge_y', True, .1, .12, face='trim')
    door(m, -.17, .1, -.45, .26, .44), win(m, (.18,), .24, -.45, .24, .28)
    m.box((.18, -.53, .2), (.15, .06, .018), 'plank')
    for x in (.1, .2, .28):
        m.ball((x, -.54, .23), .035, 'copper')
    m.box((-.24, .5, .95), (.09, .09, .3), 'crimson'), m.box((-.24, .5, 1.27), (.12, .12, .04), 'stone', ch=.02, cap='iron', band=.33)
    m.ball((0, -.55, .86), .1, 'copper', .7)
    drum(m, -.2, -.75, .07, .09, 0, .13, 'wood', 8, 'copper'), m.ball((.3, -.75, .06), .09, 'sand'), m.ball((.18, -.82, .05), .075, 'sand')
    return m


def smokehouse():
    m = Lean("Smokehouse")
    footing(m, -.34, .34, -.05, .78)
    walls(m, -.34, .34, -.05, .78, .1, .64, 'castle', .5)
    gabled(m, -.34, .34, -.05, .78, .64, .48, 'straw', 'ridge_y', True, .1, .12)
    door(m, 0, .1, -.05, .28, .46)
    m.box((0, .42, 1.18), (.12, .12, .14), 'stone', ch=.02), m.box((0, .42, 1.34), (.15, .15, .035), 'iron')
    for dx, z, r in ((0, 1.47, .08), (.05, 1.6, .095), (.13, 1.75, .11)):
        m.ball((dx, .42, z), r, 'white', .85)
    for x in (-.32, .32):
        m.box((x, -.42, .28), (.025, .025, .28), 'dark')
    m.box((0, -.42, .55), (.37, .022, .022), 'wood')
    for i in range(4):
        m.box((-.21 + i * .14, -.42, .42), (.035, .02, .09), 'red' if i % 2 else 'copper', top=.5)
    for x, z in ((-.14, .055), (0, .055), (-.07, .15)):
        log(m, (x, -.75, z), 'y', .13, .06)
    barrel(m, .3, -.75)
    return m


# ================================================================ defence and army
def merlons(m, x0, x1, y0, y1, z, n, cell='castle', s=.075):
    for i in range(n):
        t = i / (n - 1)
        for x, y in ((x0 + (x1 - x0) * t, y0), (x0 + (x1 - x0) * t, y1)) + (((x0, y0 + (y1 - y0) * t), (x1, y0 + (y1 - y0) * t)) if 0 < i < n - 1 else ()):
            m.box((x, y, z), (s, s, .09), cell, ch=.02, cap='stone')


def fence():
    m = Lean("Fence")
    for i in range(5):
        y = -.4 + i * .2
        m.box((0, y, .29), (.045, .075, .29), 'wood')
        m.box((0, y, .63), (.045, .075, .05), 'wood', top=.12)
    for z in (.2, .46):
        m.box((-.055, 0, z), (.02, .5, .035), 'dark')
    return m


def gate():
    m = Lean("Gate")
    for y in (-.4, .4):
        m.box((0, y, .47), (.09, .08, .47), 'dark', ch=.02)
        for s in (-1, 1):
            m.box((s * .1, y, .55), (.01, .05, .1), 'ridge_b', top=.8)
    m.box((0, 0, .37), (.035, .33, .36), 'wood')
    for s in (-1, 1):
        for z in (.18, .56):
            m.box((s * .045, 0, z), (.012, .32, .035), 'iron')
        m.box((s * .045, 0, .37), (.012, .015, .35), 'dark')
    m.box((0, 0, .9), (.07, .46, .05), 'dark')
    with moved(m, 0, 0, 0, 90):
        roof(m, 0, .46, .24, .92, 1.24, 'blue', 'ridge_b', .03)
    return m


def fortifiedtower():
    m = Lean("FortifiedTower")
    m.box((0, 0, .09), (.94, .94, .09), 'stone', ch=.04, band=.25)
    walls(m, -.8, .8, -.8, .8, .12, 2.05, 'castle', .8)
    beam(m, -.8, .8, -.8, .8, 1.1, 'stone', .05)
    m.box((0, 0, 2.08), (.9, .9, .08), 'stone', ch=.03, band=.2)
    merlons(m, -.82, .82, -.82, .82, 2.24, 6)
    pyramid(m, 0, 0, 2.18, .72, .72, 'blue', 'ridge_b')
    flag(m, 0, 0, 2.9, .4, 'ridge_b')
    door(m, 0, .12, -.8, .42, .64)
    banner(m, 0, 1.2, -.8, .13, .55)
    for x in (-.5, .5):
        for z in (.6, 1.4):
            m.slab(at(arch(.16, .34), x, z), -.8, .04, 'slit')
    for z in (.6, 1.4):
        for y in (-.4, .4):
            m.slab(at(arch(.16, .34), y, z), .8, .04, 'slit', '+x'), m.slab(at(arch(.16, .34), y, z), -.8, .04, 'slit', '-x')
    step(m, 0, -.9, .26)
    return m


def fortifiedgate():
    m = Lean("FortifiedGate")
    for s in (-1, 1):
        y = s * .55
        m.box((0, y, .06), (.47, .25, .06), 'stone', ch=.03, band=.33)
        walls(m, -.4, .4, y - .2, y + .2, .1, 1.05, 'castle', .5)
        m.box((0, y, 1.07), (.45, .25, .05), 'stone', ch=.02, band=.33)
        for x in (-.21, .21):
            pyramid(m, x, y, 1.12, .2, .32, 'blue', 'ridge_b')
        # the wall on each side
        walls(m, -.16, .16, *sorted((s * .75, s * 1.5)), 0, .58, 'castle', .5, top='stone')
        for i in range(3):
            for x in (-.12, .12):
                m.box((x, s * (.87 + i * .25), .64), (.045, .07, .07), 'castle', ch=.015, cap='stone')
    m.box((0, 0, .9), (.4, .36, .14), 'castle', cap='stone')
    for s in (-1, 1):
        m.slab([(-.34, .02), (.34, .02), (.34, .56), (.2, .74), (-.2, .74), (-.34, .56)], s * .34, .03, 'gate' if not CHUNKY else 'dark', '+x' if s > 0 else '-x', 'iron')
        for z in (.2, .5):
            m.box((s * .385, 0, z), (.012, .33, .025), 'iron')
        for y in (-.55, .55):
            m.box((s * .415, y, .62), (.012, .08, .2), 'ridge_b', top=1)
    return m


def moat():
    m = Lean("Moat")
    m.box((0, 0, .02), (.5, .5, .02), 'rock', cap='water')
    for x, y, w in ((-.2, .15, .13), (.2, -.1, .16), (-.1, -.3, .1)):
        m.box((x, y, .043), (w, .012, .003), 'white')
    return m


def drawbridge():
    m = Lean("Drawbridge")
    m.box((0, 0, .1), (.4, 1.0, .04), 'plank', cap='wood')
    for i in range(8):
        m.box((0, -.88 + i * .25, .145), (.4, .012, .006), 'dark')
    for y in (-.8, .8):
        for x in (-.44, .44):
            m.box((x, y, -.3), (.06, .06, 1.2), 'dark', ch=.02)
            m.tube([(x * .95, y, .82), (x * .8, y - (.5 if y > 0 else -.5), .15)], .014, 'iron', 4, 'iron', (0, 0))
        m.box((0, y, .86), (.5, .05, .05), 'wood')
        banner(m, 0, .56, y - .03, .09, .26) if y < 0 else None
    return m


def bridge():
    m = Lean("Bridge")
    m.box((0, 0, .15), (.44, .5, .05), 'plank', cap='wood')
    for i in range(4):
        m.box((0, -.375 + i * .25, .205), (.44, .012, .006), 'dark')
    for x in (-.4, .4):
        for y in (-.38, .38):
            m.box((x, y, -.7), (.055, .055, .85), 'dark')
        m.tube([(x * 1.08, -.5, .22), (x * 1.08, .5, .22)], .04, 'wood', 6)
    return m


def stable():
    m = Lean("Stable")
    plate(m, -1.42, 1.42, -1.42, .3, 'sand')
    halftimber(m, -1.2, 1.2, .3, 1.2, .7, 1.12)
    gabled(m, -1.25, 1.25, .25, 1.25, 1.12, .66, 'blue', 'ridge_b')
    for x in (-.8, .8):      # the stalls under their own roofs
        m.slab([(x - .4, .06), (x + .4, .06), (x + .4, .62), (x - .4, .62)], .28, .01, 'void')
        lean_to(m, x, -.0, .5, .32, .96, 'blue', 'ridge_b', .2)
        for d in (-.46, 0, .46):
            m.box((x + d, -.28, .36), (.03, .03, .36), 'dark')
        m.box((x, -.28, .28), (.46, .02, .025), 'white')
        for d in (-.23, .23):
            hx, hy = x + d, -.16
            c = 'dark' if d < 0 else 'white' if x > 0 else 'copper'
            m.tube([(hx, hy + .12, .24), (hx, hy, .46)], [.08, .06], c, 6, c), m.tube([(hx, hy + .03, .48), (hx, hy - .17, .42)], [.065, .045], c, 6, c)
            m.box((hx, hy + .07, .5), (.015, .05, .07), 'void')
    m.slab(at(arch(.44, .6), 0, .1), .3, .05, 'gate')
    m.box((0, .2, .92), (.03, .02, .1), 'gold'), m.ball((0, .18, .92), .08, 'gold', 1)
    rail(m, (-1.42, -1.42), (-.4, -1.42), .26), rail(m, (.4, -1.42), (1.42, -1.42), .26), rail(m, (-1.42, -1.42), (-1.42, .2), .26), rail(m, (1.42, -1.42), (1.42, .2), .26)
    m.box((.75, -.7, .09), (.36, .1, .09), 'wood', cap='water')
    for x, y, z in ((-1.1, -1.05, .12), (-.82, -1.05, .12), (-.96, -1.05, .33)):
        m.tube([(x, y - .16, z), (x, y + .16, z)], .125, 'gold', 8, 'straw')
    barrel(m, -.3, -.75), bucket(m, 1.1, -1.1)
    return m


def bucket(m, x, y, cell='water'):
    drum(m, x, y, .055, .075, 0, .11, 'wood', 7, cell)


def workshop():
    m = Lean("Workshop")
    plate(m, -1.42, 1.42, -1.42, .2, 'sand')
    halftimber(m, -1.0, .75, .15, 1.25, .84, 1.24)
    gabled(m, -1.05, .8, .1, 1.3, 1.24, .76, 'blue', 'ridge_b', True, face='trim')
    m.slab(at(arch(.9, .78), -.12, .1), .15, .05, 'gate')
    for s in (-1, 1):
        m.box((-.12 + s * .62, .08, .44), (.16, .03, .32), 'door' if not CHUNKY else 'wood'), m.box((-.12 + s * .62, .04, .44), (.16, .012, .03), 'iron')
    coin(m, -.12, -.04, 1.42, .15)
    for x in (.92, 1.36):
        m.box((x, .0, .42), (.035, .035, .42), 'dark')
    lean_to(m, 1.08, .5, .36, .55, 1.06, 'blue', 'ridge_b', .22)
    m.box((1.1, .55, .3), (.24, .16, .03), 'plank'), crate(m, 1.1, .9, .15), m.box((1.05, .55, .37), (.1, .05, .04), 'iron')
    chimney(m, -.75, .95, 1.6)
    # a catapult being built, and a ballista
    x, y = -.75, -.75
    for d in (-.19, .19):
        m.box((x + d, y, .17), (.035, .42, .04), 'wood')
        m.box((x + d, y + .05, .38), (.03, .04, .2), 'dark')
        for e in (-.28, .28):
            wheel(m, x + d * 1.35, y + e, .13, .13)
    m.box((x, y + .05, .56), (.24, .035, .035), 'dark')
    m.tube([(x, y - .3, .25), (x, y + .35, .85)], .035, 'wood', 5, 'wood'), m.ball((x, y + .38, .9), .1, 'iron', .8)
    x, y = .6, -.75
    m.box((x, y, .2), (.05, .4, .05), 'wood'), m.box((x, y + .1, .1), (.2, .04, .05), 'dark')
    m.tube([(x - .36, y - .12, .3), (x - .2, y - .3, .3), (x, y - .34, .3), (x + .2, y - .3, .3), (x + .36, y - .12, .3)], .028, 'dark', 5, 'dark')
    m.box((x, y - .1, .29), (.018, .42, .018), 'sand'), m.box((x, y - .56, .29), (.03, .05, .02), 'steel')
    wheel(m, x - .22, y + .1, .12, .12), wheel(m, x + .22, y + .1, .12, .12)
    log(m, (0, -1.25, .07), 'x', .3, .07), log(m, (.05, -1.1, .07), 'x', .28, .07)
    nuggets(m, 1.2, -1.15, 'rock', 1.4)
    return m


def shipyard():
    m = Lean("Shipyard")
    m.box((-.1, 1.15, -.1), (1.45, .88, .2), 'stone', ch=.04, band=.2)
    walls(m, -1.4, .35, 1.05, 1.8, .1, .82, 'plaster', .56)
    gabled(m, -1.4, .35, 1.05, 1.8, .82, .58, 'blue', 'ridge_b')
    door(m, -.15, .1, 1.05, .34, .54), win(m, (-1.05, -.62), .3, 1.05)
    chimney(m, -1.0, 1.55, 1.25)
    # the slip and the hull on it
    m.box((0, -.9, .06), (.95, 1.05, .05), 'plank', cap='wood')
    for i in range(7):
        m.box((0, -1.8 + i * .3, .112), (.95, .012, .006), 'dark')
    for x in (-.88, .88):
        for y in (-1.8, -.9, 0):
            m.box((x, y, -.2), (.07, .07, .42), 'dark', ch=.02)

    def hull(u, v):       # u along the ship, v = 0 the rim ... 1 the keel
        t = 2 * u - 1
        w = .46 * (1 - abs(t) ** 2.6) + .03
        z = .74 + .2 * t * t
        return V((w * math.cos(1.5708 * v), -.65 + t * 1.12, z - (z - .2) * math.sin(1.5708 * v)))
    m.grid(lambda u, v: hull(u, v), 8, 3, 'wood', False)
    vs = lambda u, v: (lambda p: V((-p.x, p.y, p.z)))(hull(1 - u, v))
    m.grid(vs, 8, 3, 'wood', False)
    for f in (1, -1):       # the rim and the inside
        m.tube([V((f * hull(i / 8, 0).x, hull(i / 8, 0).y, hull(i / 8, 0).z + .02)) for i in range(9)], .035, 'dark', 4, 'dark')
    m.face([V((hull(i / 8, .25).x * .93, hull(i / 8, 0).y, .6)) for i in range(9)] + [V((-hull(i / 8, .25).x * .93, hull(i / 8, 0).y, .6)) for i in range(8, -1, -1)], 'dark', T45[:18])
    for i in (2, 3, 5, 6):
        p = hull(i / 8, 0)
        m.box((0, p.y, p.z - .02), (p.x, .03, .025), 'wood')
    m.box((0, -.55, 1.15), (.04, .04, .55), 'dark')
    m.tube([(-.02, .5, .95), (0, .72, 1.15)], .03, 'dark', 4, 'dark')
    for x in (-.55, .55):
        for y in (-1.2, -.1):
            m.tube([(x, y, .1), (x * .6, y, .42)], .035, 'dark', 5, 'dark')
    # the crane and the flag
    m.box((1.1, .85, .65), (.055, .055, .6), 'dark'), m.tube([(1.1, .85, 1.2), (.75, .15, 1.45)], .035, 'wood', 5, 'wood'), m.box((.75, .15, 1.2), (.01, .01, .24), 'sand')
    crate(m, .75, .15, .1, .78), crate(m, 1.05, 1.35, .15, .1), crate(m, .75, 1.55, .13, .1, 20)
    flag(m, 1.2, 1.85, .1, 1.2, 'ridge_b')
    return m


def lighthouse():
    m = Lean("Lighthouse")
    drum(m, 0, 0, .92, .84, 0, .3, 'rock', 10, 'stone', False)
    drum(m, 0, 0, .7, .66, .3, .45, 'stone', 10, 'stone', band=(0, 0, 1, .33))
    for i in range(6):
        a, b = .45 + i * .52, .45 + (i + 1) * .52
        r = lambda z: .56 - .2 * (z - .45) / 3.12
        drum(m, 0, 0, r(a), r(b), a, b, 'white' if i % 2 == 0 else 'red', 12)
    drum(m, 0, 0, .36, .5, 3.5, 3.62, 'stone', 12, 'stone', band=(0, 0, 1, .33))
    for i in range(10):
        t = 6.2832 * i / 10
        m.box((.45 * math.cos(t), .45 * math.sin(t), 3.72), (.015, .015, .1), 'iron')
    drum(m, 0, 0, .47, .47, 3.8, 3.84, 'iron', 12)
    drum(m, 0, 0, .27, .27, 3.62, 4.1, 'gold', 8)
    for i in range(8):
        t = 6.2832 * i / 8
        m.box((.27 * math.cos(t), .27 * math.sin(t), 3.86), (.022, .022, .24), 'iron')
    hat(m, 0, 0, 4.1, .4, .5, 'crimson', 'ridge_c')
    flag(m, 0, 0, 4.6, .45, 'ridge_b')
    door(m, 0, .45, -.53, .32, .52)
    for z, a in ((1.7, 0), (2.75, 20)):
        with moved(m, 0, 0, 0, a):
            m.slab(at(arch(.18, .28), 0, z), -(.56 - .2 * (z - .45) / 3.12) + .02, .05, 'slit')
    m.box((0, -.78, .15), (.2, .12, .15), 'stone', ch=.03), m.box((0, -.9, .07), (.2, .1, .07), 'stone', ch=.03)
    return m


# ================================================================ pleasure and decoration
def theater():
    m = Lean("Theater")
    n, R, q = 8, 1.7, 1.02
    pt = lambda r, i, z: V((r * math.cos(6.2832 * (i + .5) / n), r * math.sin(6.2832 * (i + .5) / n), z))
    disc(m, 0, 0, 1.05, .03, 'sand', 12)
    for i in range(n):
        for r0, z0, r1, z1, cell in ((R + .06, 0, R + .04, .14, 'stone'), (R, .14, R, 1.55, 'plaster')):
            a, b, c, d = pt(r0, i, z0), pt(r0, i + 1, z0), pt(r1, i + 1, z1), pt(r1, i, z1)
            m.face([a, b, c, d], cell, [(0, 0), (1, 0), (1, 1), (0, 1)])
        a, b = pt(q, i, 0), pt(q, i + 1, 0)
        m.face([b, a, a + V((0, 0, 1.45)), b + V((0, 0, 1.45))], 'wood', [(0, 0), (1, 0), (1, 1), (0, 1)])
        rm = (R + q) / 2
        def outer(u, v, i=i):
            return pt(rm + (R + .18 - rm) * v, i, 0) * (1 - u) + pt(rm + (R + .18 - rm) * v, i + 1, 0) * u + V((0, 0, 1.55 + .62 * g(v)))
        def inner(u, v, i=i):
            return pt(rm - (rm - q + .06) * v, i + 1, 0) * (1 - u) + pt(rm - (rm - q + .06) * v, i, 0) * u + V((0, 0, 1.55 + .62 * g(v)))
        for f, cols in ((outer, 6), (inner, 4)):
            m.grid(f, 2, 3, 'ridge_v' if CHUNKY else 'violet', False)
            if CHUNKY:
                tiles3d(m, lambda u, v, f=f: f(u, min(v, 1.0)), 2, cols, 'violet', 'ridge_v')
        m.tube([pt(rm, i, 2.18), pt(rm, i + 1, 2.18)], .05, 'ridge_v', 5, 'ridge_v', (0, 0))
        m.tube([pt(R + .2, i, 1.56), pt(rm + .02, i, 2.2)], .04, 'trim', 4, 'trim')
        with moved(m, 0, 0, 0, 45 * i):
            w = R * math.cos(math.pi / n)
            for x in (-.63, .63):
                m.box((x, -w, .85), (.05, .035, .7), 'dark')
            m.box((0, -w, .82), (.64, .035, .045), 'dark'), m.box((0, -w, 1.5), (.64, .035, .045), 'dark')
            if i:
                win(m, (-.3, .3), .3, -w, .28, .36)
            win(m, (-.3, .3), .96, -w, .28, .36)
    w = R * math.cos(math.pi / n)
    door(m, 0, .1, -w, .52, .66), banner(m, -.42, .28, -w, .08, .42, 'violet'), banner(m, .42, .28, -w, .08, .42, 'violet')
    m.box((0, .45, .2), (.55, .3, .16), 'plank', cap='wood'), m.box((0, .7, .8), (.5, .03, .5), 'red')
    for i in (0, 2, 4, 6):
        p = pt((R + q) / 2, i, 2.18)
        flag(m, p.x, p.y, p.z, .5, 'violet')
    return m


def colosseum():
    m = Lean("Colosseum")
    A, B, n = 1.85, 2.78, 24
    P = lambda k, i, z: V((A * k * math.cos(6.2832 * i / n), (B - A + A * k) * math.sin(6.2832 * i / n), z))
    ring = lambda k0, z0, k1, z1, cell, smooth=True: m.grid(lambda u, v: P(k1 + (k0 - k1) * v, u * n, z1 + (z0 - z1) * v), n, 1, cell, smooth, True, (0, 0, 1, .33))
    ring(1.02, 0, 1.0, .12, 'stone'), ring(.99, .12, .97, 2.2, 'castle'), ring(1.02, 2.2, 1.02, 2.32, 'stone')
    for z in (.82, 1.5):
        ring(1.01, z, 1.01, z + .07, 'stone')
    flat = lambda k0, k1, z, cell: m.grid(lambda u, v: P(k0 + (k1 - k0) * v, u * n, z), n, 1, cell, True, True)
    flat(.86, 1.02, 2.32, 'stone')
    for j in range(4):       # the tiers going down
        k0, z = .86 - j * .1, 2.32 - j * .42
        m.grid(lambda u, v: P(k0, -u * n, z - .42 * v), n, 1, 'rock' if CHUNKY else 'castle', True, True)
        flat(k0 - .1, k0, z - .42, 'white')
    m.face([P(.47, i, .3) for i in range(n)], 'sand', T45[:n])
    m.grid(lambda u, v: P(.46, -u * n, .64 - .34 * v), n, 1, 'dark', True, True)
    for i in range(n):
        p, q = P(.985, i + .5, 0), P(.985, i + 1.5, 0)
        nr = V((math.cos(6.2832 * (i + .5) / n) / A, math.sin(6.2832 * (i + .5) / n) / B, 0)).normalized()
        with moved(m, p.x, p.y, 0, math.degrees(math.atan2(nr.y, nr.x)) + 90):
            front = i in (17, 18)
            for z in (.2, .92, 1.6):
                if not (front and z < .5):
                    m.slab([(-.12, z), (.12, z), (.12, z + .28), (0, z + .4), (-.12, z + .28)], -.0, .02, 'void', side='white')
    door(m, 0, .02, -B * .985, .62, .74)
    for x in (-.45, .45):
        banner(m, x, .3, -B * .96, .08, .45, 'violet')
    for i in range(0, n, 4):
        p = P(.95, i, 2.32)
        flag(m, p.x, p.y, p.z, .55, 'violet')
    return m


def townsquare():
    m = Lean("TownSquare")
    m.box((0, 0, .03), (.96, .96, .03), 'stone', ch=.015, band=.2)
    for i in range(-2, 3):
        for v in (0, 1):
            m.box((i * .38, 0, .061) if v else (0, i * .38, .061), (.008, .93, .002) if v else (.93, .008, .002), 'rock')
    drum(m, 0, 0, .5, .46, .06, .28, 'white', 8, None, False)
    drum(m, 0, 0, .5, .5, .24, .3, 'white', 8, 'white', False), disc(m, 0, 0, .42, .305, 'water', 8)
    drum(m, 0, 0, .09, .07, .3, .62, 'white', 8), drum(m, 0, 0, .1, .24, .56, .68, 'white', 8, 'water', False)
    drum(m, 0, 0, .05, .04, .68, .86, 'white', 6), m.ball((0, 0, .9), .07, 'water', 1)
    for a in range(0, 360, 90):
        with moved(m, 0, 0, 0, a + 45):
            m.tube([(0, -.2, .66), (0, -.3, .62), (0, -.36, .32)], .025, 'water', 5, 'water', (0, 0))
            lamp(m, 0, -1.2, .7)
        with moved(m, 0, 0, 0, a):
            m.box((0, -.76, .17), (.2, .06, .02), 'plank')
            for x in (-.14, .14):
                m.box((x, -.76, .1), (.02, .045, .05), 'dark')
            m.box((.5, -.76, .11), (.08, .08, .05), 'white', ch=.015, cap='flower')
    return m


def flagpole():
    m = Lean("Flag")
    m.box((0, 0, .05), (.42, .42, .05), 'stone', ch=.025, band=.25), m.box((0, 0, .14), (.28, .28, .05), 'white', ch=.025), m.box((0, 0, .24), (.12, .12, .07), 'stone', ch=.02)
    for x in (-.34, .34):
        for y in (-.34, .34):
            m.ball((x, y, .13), .07, 'leaf'), m.ball((x, y - .04, .18), .035, 'pink' if x * y > 0 else 'gold', 1)
    m.tube([(0, 0, .3), (0, 0, 1.92)], [.035, .025], 'dark', 6, 'dark', (0, 0)), m.ball((0, 0, 1.96), .06, 'gold', 1)
    wave = lambda x: .035 * math.sin(x * 9)
    for s in (1, -1):
        def P(u, v):
            u = u if s > 0 else 1 - u
            return V((.03 + .46 * u, wave(.46 * u) - .003 * s, 1.86 - .4 * v))
        m.grid(P, 5, 1, 'violet' if CHUNKY else 'ridge_v')
        m.face([(.16, wave(.13) - .012 * s, 1.56), (.34, wave(.31) - .012 * s, 1.56), (.34, wave(.31) - .012 * s, 1.76), (.16, wave(.13) - .012 * s, 1.76)][::s], 'gold', T45[:4])
    return m


def dectree():
    m = Lean("DecTree")
    drum(m, 0, 0, .4, .38, 0, .18, 'white', 8, 'white', False), disc(m, 0, 0, .31, .185, 'lawn', 8)
    m.tube([(0, 0, .15), (0, 0, .75)], [.08, .06], 'dark', 6, 'dark', (0, 0))
    m.ball((0, 0, 1.12), .42, 'leaf', .95), m.ball((-.2, -.1, .86), .22, 'leaf'), m.ball((.23, -.04, .92), .24, 'leaf'), m.ball((.03, 0, 1.5), .26, 'lawn', .95)
    for a, z in ((3.9, 1.2), (4.7, 1.0), (5.4, 1.25), (4.3, 1.45), (5.0, 1.38), (.3, 1.1), (2.9, 1.1)):
        m.ball((.4 * math.cos(a), .4 * math.sin(a), z), .055, 'pink', 1)
    for i, a in enumerate((3.6, 4.4, 5.2, 6.0)):
        m.ball((.24 * math.cos(a), .24 * math.sin(a), .21), .045, ('red', 'gold', 'white', 'violet')[i], 1)
    return m


def decbush():
    m = Lean("DecBush")
    m.box((0, 0, .04), (.44, .44, .04), 'stone', ch=.02, cap='lawn', band=.25)
    for a in ((-.42, .42, .28, .42), (-.42, -.28, -.42, .3), (.28, .42, -.42, .3)):
        hedge(m, *a, .28)
    m.tube([(0, .02, .05), (0, .02, .32)], .04, 'dark', 6, 'dark', (0, 0)), m.ball((0, .02, .52), .27, 'leaf', 1), m.ball((0, .02, .8), .15, 'lawn', 1)
    for i, x in enumerate((-.18, -.06, .06, .18)):
        m.ball((x, -.3 + .04 * (i % 2), .12), .05, ('red', 'gold', 'pink', 'violet')[i], 1)
    return m


def decgarden():
    m = Lean("DecGarden")
    plate(m, -1.44, 1.44, -.44, .44, 'lawn'), plate(m, -1.44, 1.44, -.1, .1, 'sand', .02)
    hedge(m, -1.45, 1.45, .32, .45, .2), hedge(m, -1.45, 1.45, -.45, -.34, .15)
    for x in (-1.45, 1.33):
        hedge(m, x, x + .12, .1, .34, .2), hedge(m, x, x + .12, -.36, -.1, .15)
    drum(m, 0, 0, .17, .15, .02, .16, 'white', 8), drum(m, 0, 0, .2, .2, .14, .19, 'white', 8, 'water')
    c = ('red', 'gold', 'violet', 'white', 'pink')
    for i in range(12):
        x = -1.2 + i * .218
        if abs(x) > .2:
            for y in (-.22, .22):
                m.ball((x, y, .06), .05, c[(i + (y > 0) * 2) % 5], 1)
    for x in (-.75, .75):
        m.ball((x, .2, .2), .14, 'leaf', 1.1)
    return m


def cemetery():
    m = Lean("Cemetery")
    plate(m, -.94, .94, -.94, .94, 'lawn'), plate(m, -.14, .14, -.94, .5, 'sand', .02)
    for a, b in (((-.94, .94), (.94, .94)), ((-.94, -.94), (-.94, .94)), ((.94, -.94), (.94, .94)), ((-.94, -.94), (-.2, -.94)), ((.2, -.94), (.94, -.94))):
        rail(m, a, b, .22, .31)
    for x in (-.2, .2):
        m.box((x, -.94, .19), (.05, .05, .19), 'dark', ch=.015), m.ball((x, -.94, .42), .05, 'gold', 1)
    m.box((0, .62, .06), (.18, .14, .06), 'stone', ch=.02), m.box((0, .62, .42), (.04, .035, .34), 'dark'), m.box((0, .62, .56), (.17, .035, .04), 'dark')
    for x in (-.65, -.38, .38, .65):
        for y in (.35, -.25):
            if (x, y) not in ((-.38, -.25), (.65, .35)):
                m.slab([(x - .07, .0), (x + .07, .0), (x + .07, .16), (x, .22), (x - .07, .16)], y, .05, 'stone', side='rock')
                m.box((x, y - .17, .025), (.075, .1, .02), 'dark', ch=.01)
    for x in (-.75, .75):
        m.ball((x, .74, .2), .14, 'leaf', 1.7), m.ball((x, .74, .42), .09, 'leaf', 1.8)
    m.ball((.12, .46, .05), .04, 'red', 1), m.ball((-.1, .45, .05), .04, 'white', 1)
    return m


def pave(name, h):
    m = Lean(name)
    m.box((0, 0, .015), (h, h, .015), 'sand')
    rnd = random.Random(name)
    n = round(h * 6)        # one flat stone here and there, never two in a heap
    for i in range(n):
        for j in range(n):
            if (i * 2 + j) % 3 == 0:
                x, y = ((t + .5 + rnd.uniform(-.2, .2)) / n * 2 * h - h for t in (i, j))
                m.box((x, y, .034), (rnd.uniform(.06, .1), rnd.uniform(.05, .075), .012), 'stone', top=.85, rot=rnd.uniform(-25, 25))
    return m


ALL = (
    ("Жильё и службы", (("Castle", castle, "Ратуша"), ("Hovel", k.hovel, "Лачуга"), ("Cottage", cottage, "Коттедж"), ("Manor", manor, "Особняк"), ("Laboratory", laboratory, "Лаборатория"),
        ("DiplomacyHall", diplomacyhall, "Зал дипломатии"), ("TaxHouse", taxhouse, "Налоговый дом"), ("HealerHouse", healerhouse, "Лечебница"), ("FireBrigade", firebrigade, "Пожарная бригада"),
        ("BuilderHouse", buildershouse, "Дом строителя"), ("Well", well, "Колодец"), ("Cemetery", cemetery, "Кладбище"))),
    ("Добыча и производство", (("Sawmill", k.sawmill, "Лесопилка"), ("Quarry", quarry, "Каменоломня"), ("IronMine", ironmine, "Железный рудник"), ("CoalMine", coalmine, "Угольный рудник"),
        ("CopperMine", coppermine, "Медный рудник"), ("GoldMine", goldmine, "Золотой рудник"), ("CrystalMine", crystalmine, "Рудник кристаллов"), ("Smelter", smelter, "Плавильня"))),
    ("Еда и хранение", (("Farm", farm, "Поле"), ("FisherHut", fisherhut, "Рыбацкая хижина"), ("HunterHut", hunterhut, "Хижина охотника"), ("Orchard", orchard, "Фруктовый сад"), ("PigFarm", pigfarm, "Свиноферма"),
        ("Baker", baker, "Пекарня"), ("Smokehouse", smokehouse, "Коптильня"), ("Granary", granary, "Кладовая"), ("BigGranary", biggranary, "Большая кладовая"), ("Warehouse", warehouse, "Склад"),
        ("BigWarehouse", bigwarehouse, "Большой склад"), ("Treasury", treasury, "Сокровищница"), ("BigTreasury", bigtreasury, "Большая сокровищница"))),
    ("Оборона, армия и море", (("Tower", k.tower, "Башня"), ("FortifiedTower", fortifiedtower, "Бастион"), ("Fence", fence, "Забор"), ("Gate", gate, "Ворота"), ("FortifiedGate", fortifiedgate, "Барбакан"),
        ("Moat", moat, "Ров"), ("Drawbridge", drawbridge, "Разводной мост"), ("Bridge", bridge, "Мост"), ("Barracks", barracks, "Казарма"), ("Stable", stable, "Конюшня"), ("Workshop", workshop, "Мастерская"),
        ("Shipyard", shipyard, "Верфь"), ("Lighthouse", lighthouse, "Маяк"))),
    ("Досуг и украшения", (("Church", church, "Церковь"), ("Tavern", tavern, "Таверна"), ("Theater", theater, "Театр"), ("Colosseum", colosseum, "Колизей"), ("TownSquare", townsquare, "Городская площадь"),
        ("Flag", flagpole, "Флаг"), ("DecTree", dectree, "Декоративное дерево"), ("DecBush", decbush, "Декоративный куст"), ("DecGarden", decgarden, "Декоративный сад"),
        ("Road", lambda: pave("Road", .5), "Дорога"), ("Square", lambda: pave("Square", 1), "Площадь"))),
)
