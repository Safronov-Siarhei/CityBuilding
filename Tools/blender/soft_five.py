"""Five buildings designed anew (the user, 2026-12-26: «предложи в целом новые модели для каких-нибудь 5 зданий, я хочу сравнить твоё
моделирование на опус 5.5 и 5.6»): the Town Hall, Laboratory, Tavern, Smelter and Fisher's Hut, next to the ones in the game.
Same flat palette as style 11, but round shingles, hand-made jitter and a shade baked into the vertex colours. Renders only.

    blender --background Blender/Buildings-Size1-Models.blend --python Tools/blender/soft_five.py -- <out> <atlas dir> flat [Name,Name]
"""
import math
import os
import random
import sys

import bpy
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import soft_mobile as k  # noqa: E402
from soft_mobile import Lean, arch, at, g  # noqa: E402
from soft_buildings import T45, disc, drum, moved, smalltree  # noqa: E402

TAU = 2 * math.pi


class Rich(Lean):
    """Lean + a tint per face, later darkened where the light cannot get in."""
    def __init__(self, name):
        super().__init__(name)
        self.col = self.bm.loops.layers.float_color.new("Shade")
        self.tint, self.rnd = 1.0, random.Random(name)

    def face(self, *a, **kw):
        f = super().face(*a, **kw)
        t = self.tint if isinstance(self.tint, tuple) else (self.tint,) * 3
        for l in f.loops:
            l[self.col] = (*t, 1)
        return f

    def poly(self, pts, cell, out, uv=None, smooth=False):
        """A flat piece turned to look along `out`."""
        pts = [V(p) for p in pts]
        n = V((0, 0, 0))
        for a, b in zip(pts, pts[1:] + pts[:1]):
            n += a.cross(b)
        if n.dot(V(out)) < 0:
            pts.reverse()
        return self.face(pts, cell, uv or T45[:len(pts)], smooth)

    def jit(self, lo=.9, hi=1.08):
        self.tint = self.rnd.uniform(lo, hi)

    def bake(self, reach=.5, rays=18):
        """Ambient shade per corner: free on a phone, the game's shader reads vertex colours already."""
        self.bm.normal_update()
        tree = BVHTree.FromBMesh(self.bm)
        rnd = random.Random(1)
        dirs = []
        while len(dirs) < rays:
            d = V([rnd.uniform(-1, 1) for _ in range(3)])
            if .1 < d.length < 1:
                dirs.append(d.normalized())
        for f in self.bm.faces:
            n, c = f.normal, f.calc_center_median()
            for l in f.loops:
                o = l.vert.co.lerp(c, .06) + n * .006
                hit = 0
                for d in dirs:
                    d = d if d.dot(n) > 0 else -d
                    r = tree.ray_cast(o, d, reach)
                    if r[0]:
                        hit += 1 - r[3] / reach
                    elif d.z < 0 and o.z / -d.z < reach:
                        hit += 1 - o.z / -d.z / reach
                s = max(0, 1 - 1.25 * hit / rays)
                t = l[self.col]
                l[self.col] = (t[0] * (.50 + .50 * s), t[1] * (.42 + .58 * s), t[2] * (.58 + .42 * s), 1)


# ---------------------------------------------------------------- pieces
def shingles(m, P, rows, cols, cell, under, closed=False, lift=.04, out=None):
    """Round-ended shingles laid on a surface P(u, v), v from the ridge down; no two alike."""
    m.tint = .8
    m.grid(P, cols if closed else 4, rows, under, True, False)
    e = .004

    def frame(u, v):
        p = P(u, v)
        du, dv = P(u + e, v) - p, p - P(u, v - e)
        n = du.cross(dv)
        n = n.normalized() if n.length > 1e-12 else V((0, 0, 1))
        c = out(p) if out else V((0, 0, 1))
        return p, (n if n.dot(c) > 0 else -n), dv
    for r in range(rows):
        odd = r % 2
        for i in range(cols + (0 if closed or not odd else 1)):
            u0, u1 = (i - .5 * odd) / cols, (i + 1 - .5 * odd) / cols
            if not closed:
                u0, u1 = max(u0, 0), min(u1, 1)
            w, v0, v1 = u1 - u0, max(r / rows, .012), (r + 1.12 + m.rnd.uniform(-.05, .05)) / rows
            if r == rows - 1:
                v1 = 1 + .06 / rows
            vb = v1 - .36 / rows
            h = lift * m.rnd.uniform(.8, 1.25)
            t, low, c = [], [], None
            for u, v, k2 in ((u0, v0, .2), (u0 + .03 * w, vb, .9), (u0 + .24 * w, v1 - .07 / rows, 1), (u0 + .5 * w, v1, 1), (u0 + .76 * w, v1 - .07 / rows, 1), (u1 - .03 * w, vb, .9), (u1, v0, .2)):
                p, n, dv = frame(u, v)
                t.append(p + n * h * k2)
                low.append(p - n * .004)
                c = n
            m.jit(.88, 1.1)
            m.poly(t, cell, c)
            m.tint *= .8
            for a in range(1, 5):
                m.poly([t[a], low[a], low[a + 1], t[a + 1]], cell, dv.normalized() + c * .3)
    m.tint = 1


def big_roof(m, x0, x1, y0, y1, z, rise, cell, under, turn=False, over=.16, eave=.18, sag=.08, rows=5, cols=8, face='plaster', lift=.04, board=.05, curl=0):
    """A steep roof that sags at the ridge and flares at the eaves, gables, boards and ridge caps included."""
    lx, ly = (x1 - x0) / 2, (y1 - y0) / 2
    L, H = (ly, lx) if turn else (lx, ly)
    hl, hs = L + over, H + eave
    f = lambda v: rise * (.42 * (1 - v) + .58 * (1 - v) ** 2.0)
    with moved(m, (x0 + x1) / 2, (y0 + y1) / 2, z, 90 if turn else 0):
        S = lambda s: (lambda u, v: V(((2 * u - 1) * hl * (1 + .05 * (1 - v)), s * hs * v, f(v) + sag * (2 * u - 1) ** 2 + curl * v ** 6)))
        for s in (-1, 1):
            Q = S(s) if s < 0 else (lambda u, v, q=S(1): q(1 - u, v))
            shingles(m, Q, rows, cols, cell, under, lift=lift)
            m.tint = .72
            m.grid(lambda u, v, Q=Q: Q(u, 1) - V((0, 0, .07 * v)), 4, 1, under)
            # the underside, so an eave seen from below is not a hole
            m.tint = .6
            m.grid(lambda u, v, Q=Q: Q(1 - u, v) - V((0, 0, .05)), 4, 3, 'wood')
            m.tint = 1
            for u in (0, 1):
                m.tube([Q(u, v) + V((0, 0, .02)) for v in (0, .3, .6, .85, 1.05)], [board * 1.1, board, board, board, board * 1.25], 'trim', 5, 'trim', (0, 1))
        for s in (-1, 1):       # the gable walls, a little inside the boards
            n = 6
            pts = [V((s * (L - .01), -H, -.05)), V((s * (L - .01), H, -.05))] + [V((s * (L - .01), H * (1 - 2 * i / n), f(abs(1 - 2 * i / n) * H / hs) + sag * .75 - .03)) for i in range(n + 1)]
            m.poly(pts, face, (s, 0, 0))
        n = max(4, round(hl / .15))
        for i in range(n):      # the ridge caps, one by one
            a, b = -1.06 + 2.12 * i / n, -1.06 + 2.12 * (i + 1) / n
            z0 = lambda q: rise + sag * q * q + .035
            m.jit(.92, 1.08)
            m.tube([(a * hl, 0, z0(a)), ((b + .02) * hl, 0, z0(b))], [.062, .074], under, 6, under)
    m.tint = 1


def cone_roof(m, x, y, z, r, rise, cell, under, rows=5, cols=12, lean=(0, 0), square=False, flare=.5, lift=.035):
    def P(u, v):
        a = TAU * u
        c, s = math.cos(a), math.sin(a)
        q = (abs(c) ** 7 + abs(s) ** 7) ** (-1 / 7) if square else 1
        w = r * (v * (1 - flare) + flare * v ** 2.2) * (1 + (q - 1) * min(1, v * 1.5))
        t = 1 - v
        return V((x + w * c + lean[0] * max(0, t) ** 2.2, y + w * s + lean[1] * max(0, t) ** 2.2, z + rise * t))
    shingles(m, P, rows, cols, cell, under, True, lift, lambda p: V((p.x - x, p.y - y, r * .5)))
    m.tint = .72
    m.grid(lambda u, v: P(u, 1) - V((0, 0, .06 * v)), cols, 1, under, loop=True)
    m.tint = .6
    m.face([P(-i / cols, 1) - V((0, 0, .05)) for i in range(cols)], under, [(.45, .45)] * cols)
    m.tint = 1
    return V((x + lean[0], y + lean[1], z + rise))


def lathe(m, x, y, prof, cell, n=14, smooth=True, cap=None):
    """A turned body, prof = [(z, r), ...] from the foot up."""
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        m.jit(.96, 1.04)
        drum(m, x, y, r0, r1, z0, z1, cell, n, smooth=smooth)
    m.tint = 1
    if cap:
        disc(m, x, y, prof[-1][1], prof[-1][0], cap, n)


def radius(prof, z):
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        if z0 <= z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return prof[-1][1]


def studs(m, x, y, prof, cell, count, size=(.11, .055), lo=None, hi=None, skip=()):
    """Stones standing out of a round wall, scattered in little groups; skip = angles kept clear (deg, half width)."""
    lo, hi = lo or prof[0][0] + .08, hi or prof[-1][0] - .08
    done = 0
    while done < count:
        a, z = m.rnd.uniform(0, 360), m.rnd.uniform(lo, hi)
        for da, dz in ((0, 0), (1, 0), (.5, 1))[:m.rnd.choice((1, 2, 3))]:
            r, zz = radius(prof, min(hi, z + dz * size[1] * 2.15)), min(hi, z + dz * size[1] * 2.15)
            b = a + math.degrees(da * size[0] * 2.12 / r)
            done += 1
            if any(abs((b - s + 180) % 360 - 180) < w for s, w in skip):
                continue
            t = math.radians(b)
            m.jit(.84, 1.06)
            m.box((x + (r - .005) * math.cos(t), y + (r - .005) * math.sin(t), zz), (size[0] * m.rnd.uniform(.8, 1), .035, size[1]), cell, ch=.014, rot=b + 90)
    m.tint = 1


def stonework(m, x0, x1, y, z0, z1, count, cell='rock', keep=(), size=(.12, .06), n='-y'):
    """The same for a straight wall; keep = (s, z, half w, half h) boxes left clear."""
    tries = done = 0
    while done < count and tries < 300:
        tries += 1
        s, z = m.rnd.uniform(x0 + size[0], x1 - size[0]), m.rnd.uniform(z0 + size[1], z1 - size[1])
        w = size[0] * m.rnd.uniform(.7, 1.05)
        if any(abs(s - a) < c + w and abs(z - b) < d + size[1] for a, b, c, d in keep):
            continue
        keep = tuple(keep) + ((s, z, w * .9, size[1] * .9),)
        m.jit(.86, 1.06)
        c, h = ((s, y, z), (w, .03, size[1])) if n in ('-y', '+y') else ((y, s, z), (.03, w, size[1]))
        m.box(c, h, cell, ch=.014)
        done += 1
    m.tint = 1


def wall(m, x0, x1, y0, y1, z0, z1, cell, nv=3):
    """Four walls, cut finely enough for the shade under the eaves to show."""
    r = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    for (ax, ay), (bx, by) in zip(r, r[1:] + r[:1]):
        n = max(2, round(math.hypot(bx - ax, by - ay) / .4))
        m.grid(lambda u, v: V((ax + (bx - ax) * u, ay + (by - ay) * u, z1 + (z0 - z1) * v)), n, nv, cell, False)


def frame_wall(m, x0, x1, y0, y1, z0, z1, bay=.45, brace=True):
    """Half-timbering with real beams, slightly crooked."""
    wall(m, x0, x1, y0, y1, z0, z1, 'plaster', 2)
    r = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    h = (z1 - z0) / 2
    for z, w in ((z0 + .03, .05), (z1 - .03, .04)):
        m.jit(.92, 1.05)
        m.box(((x0 + x1) / 2, (y0 + y1) / 2, z), ((x1 - x0) / 2 + .035, (y1 - y0) / 2 + .035, w), 'dark')
    for i, ((ax, ay), (bx, by)) in enumerate(zip(r, r[1:] + r[:1])):
        d = V((bx - ax, by - ay, 0))
        L = d.length
        n = max(1, round(L / bay))
        ang = math.degrees(math.atan2(d.y, d.x))
        for j in range(n):
            p = V((ax, ay, 0)) + d * (j / n)
            m.jit(.88, 1.08)
            m.box((p.x, p.y, z0 + h), (.042, .036, h), 'dark', rot=ang)
        if brace and i != 2:
            nr = V((d.y, -d.x, 0)).normalized() * .012
            for j, s in ((0, 1), (n - 1, -1)):
                a, b = V((ax, ay, 0)) + d * ((j + (.12 if s > 0 else .88)) / n) + nr, V((ax, ay, 0)) + d * ((j + (.8 if s > 0 else .2)) / n) + nr
                m.tube([V((a.x, a.y, z0 + .08)), V((b.x, b.y, z1 - .08))], .03, 'dark', 4, 'dark', (0, 0))
    m.tint = 1


def pane(m, s, z, y, w=.26, h=.34, shut=None, box=False, n='-y'):
    """A window with a sill, shutters and a flower box."""
    m.tint = 1
    m.slab(at(arch(w, h), s, z), y, .05, 'window', n)
    if n != '-y':
        return
    m.box((s, y - .06, z - .02), (w / 2 + .05, .05, .022), 'trim', ch=.01)
    if shut:
        for e in (-1, 1):
            m.jit(.92, 1.06)
            m.box((s + e * (w / 2 + .055), y - .025, z + h * .42), (.05, .018, h * .42), shut, rot=e * 6)
            m.tint *= .75
            for q in (.22, .62):
                m.box((s + e * (w / 2 + .055), y - .046, z + h * q), (.05, .006, .012), shut, rot=e * 6)
    if box:
        m.tint = 1
        m.box((s, y - .1, z - .06), (w / 2 + .03, .05, .04), 'wood', ch=.01)
        blooms(m, [(s + (i - 1.5) * w / 3.6, y - .1 - .015 * (i % 2), z + .0) for i in range(4)], .042)
    m.tint = 1


def blooms(m, pts, r=.045, cells=('red', 'gold', 'pink', 'white')):
    for i, p in enumerate(pts):
        m.tint = .95
        m.ball((p[0], p[1], p[2] - r * .5), r * 1.15, 'leaf', .8)
        m.tint = 1
        m.ball((p[0], p[1] - r * .4, p[2] + r * .55), r * .8, cells[i % len(cells)], .9)


def gate_arch(m, s, z, y, w, h, stones=9, cell='stone', door='door', out=.05):
    """A door under an arch of separate stones."""
    m.slab(at(arch(w, h), s, z), y, out, door)
    R = w / 2 + .055
    zc = z + h - w / 2 * .92
    for i in range(stones):
        a = math.pi * (i + .5) / stones
        m.jit(.88, 1.08)
        c = V((s + R * math.cos(a), y - out - .01, zc + R * .98 * math.sin(a)))
        t = math.pi / stones * R * .47
        d, q = V((-math.sin(a), 0, math.cos(a))), V((math.cos(a), 0, math.sin(a)))
        f = [c + d * i1 * t + q * j1 * .055 + V((0, -.03, 0)) for i1, j1 in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        m.poly(f, cell, (0, -1, 0))
        for p0, p1 in zip(f, f[1:] + f[:1]):
            m.poly([p0, p1, p1 + V((0, .08, 0)), p0 + V((0, .08, 0))], cell, (p0 + p1) / 2 - c)
    for e in (-1, 1):
        n = max(1, round((zc - z) / .13))
        for i in range(n):
            m.jit(.88, 1.08)
            m.box((s + e * (w / 2 + .055), y - .03, z + (i + .5) * (zc - z) / n), (.055, .05, (zc - z) / n / 2 - .006), cell, ch=.01)
    m.tint = 1


def steps(m, x, y, w, n, h=.05, d=.12, cell='stone'):
    for i in range(n):
        m.jit(.95, 1.06)
        m.box((x, y - d * (n - 1 - i) / 2 - .02, h * (i + .5)), (w + .05 * (n - i), d * (n - i) / 2 + .02 + d / 2, h / 2), cell, ch=.014)
    m.tint = 1


def lantern(m, x, y, z, post=None):
    if post is not None:
        m.box((x, y, (z + post) / 2), (.018, .018, (z - post) / 2), 'iron')
    m.box((x, y, z + .045), (.04, .04, .045), 'gold', top=1.15), m.box((x, y, z + .11), (.06, .06, .022), 'iron', top=.3)


def planks(m, x0, x1, y0, y1, z, n, cell='wood', along='x', t=.02):
    for i in range(n):
        m.jit(.84, 1.08)
        a, b = i / n, (i + 1) / n
        e = m.rnd.uniform(0, .02)
        if along == 'x':
            c, h = ((x0 + x1) / 2 + e, y0 + (y1 - y0) * (a + b) / 2, z), ((x1 - x0) / 2, (y1 - y0) / n / 2 - .006, t)
        else:
            c, h = (x0 + (x1 - x0) * (a + b) / 2, (y0 + y1) / 2 + e, z), ((x1 - x0) / n / 2 - .006, (y1 - y0) / 2, t)
        m.box(c, h, cell)
    m.tint = 1


def keg(m, x, y, z, r, L, axis='y', stand=False, front='plank'):
    a = V((0, L, 0)) if axis == 'y' else V((L, 0, 0)) if axis == 'x' else V((0, 0, L))
    c = V((x, y, z))
    m.jit(.94, 1.05)
    m.tube([c - a, c - a * .4, c + a * .4, c + a], [r * .84, r, r, r * .84], 'wood', 9, 'logend')
    m.tint = 1
    for t in (-.68, .68):
        m.tube([c + a * (t - .07), c + a * (t + .07)], r * .955, 'iron', 9, 'iron', (0, 0))
    if stand:
        for e in (-.5, .5):
            m.box((x, y + e * L * 1.2, z - r * .9), (r * .8, .03, .04), 'dark')


def fish(m, x, y, z, s=.1, cell='steel', hang=False):
    with moved(m, x, y, z):
        if hang:
            m.tube([(0, 0, s), (0, 0, s * .5), (0, 0, -s * .3), (0, 0, -s)], [s * .1, s * .34, s * .4, s * .12], cell, 6, cell)
            m.poly([(0, 0, s * .9), (0, -s * .4, s * 1.45), (0, s * .4, s * 1.45)], cell, (1, 0, 0)), m.poly([(0, 0, s * .9), (0, -s * .4, s * 1.45), (0, s * .4, s * 1.45)], cell, (-1, 0, 0))
        else:
            m.tube([(-s, 0, 0), (-s * .3, 0, .01), (s * .5, 0, .01), (s, 0, 0)], [s * .1, s * .38, s * .36, s * .1], cell, 6, cell)


def puff(m, x, y, z, s=1.0):
    for dx, dz, r in ((0, 0, .1), (.07, .15, .13), (.02, .31, .1), (.17, .4, .14)):
        m.ball((x + dx * s, y, z + dz * s), r * s, 'white', .9)


# ================================================================ the five
def townhall():
    """A burgher town hall in place of the four-towered keep: an arcade, a jettied hall under a great roof, a clock tower."""
    m = Rich("Castle")
    m.box((0, 0, .05), (2.45, 2.45, .05), 'stone', ch=.025)
    for i in range(7):      # the paved court
        for j in range(3):
            m.jit(.93, 1.05)
            m.box((-2.02 + i * .67 + (.0 if j % 2 else .1), -2.12 + j * .34, .105), (.3, .15, .012), 'stone', ch=.008)
    m.tint = 1
    x0, x1, y0, y1 = -1.75, 1.45, -.55, 1.75
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, .17), ((x1 - x0) / 2 + .1, (y1 - y0) / 2 + .1, .08), 'rock', ch=.03)
    wall(m, x0, x1, y0, y1, .2, 1.08, 'castle')
    # the arcade on the left, the wing's windows on the right
    keep = []
    for x in (-1.32, -.68):
        gate_arch(m, x, .24, y0, .4, .62, 7, 'white', 'gate', .02)
        keep.append((x, .5, .36, .5))
    for x in (1.12,):
        pane(m, x, .45, y0, .3, .42)
        keep.append((x, .6, .24, .34))
    keep.append((.35, .6, .62, 1))
    stonework(m, x0, x1, y0 - .01, .25, 1.05, 12, 'rock', keep)
    for s, xx in ((-1, x0), (1, x1)):
        stonework(m, y0, y1, xx + s * .01, .25, 1.05, 9, 'rock', ((-.0, .62, .22, .3), (1.1, .62, .22, .3)), n='+x')
        for y in (0, 1.1):
            pane(m, y if s > 0 else -y, .45, xx, .28, .4, n='+x' if s > 0 else '-x')
    for i in range(9):      # corbels under the jetty
        x = x0 + .1 + i * (x1 - x0 - .2) / 8
        if abs(x - .35) > .55:
            m.jit()
            m.box((x, y0 - .06, 1.06), (.05, .1, .05), 'dark', top=1)
    j = .1
    frame_wall(m, x0 - j, x1 + j, y0 - j, y1 + j, 1.12, 1.86, .55)
    for x in (-1.55, -1.0, -.45, 1.2):
        pane(m, x, 1.34, y0 - j - .02, .27, .36, 'ridge_b', x != 1.2)
    big_roof(m, x0 - j, x1 + j, y0 - j, y1 + j, 1.86, 1.38, 'slate', 'ridge_s', False, .16, .2, .12, 7, 12, lift=.045, board=.065, curl=.06)
    for x in (-1.3, -.55):       # dormers
        zz, yy = 2.13, -.42
        m.box((x, yy + .2, zz + .13), (.19, .3, .17), 'plaster')
        pane(m, x, zz + .03, yy - .1, .22, .24)
        big_roof(m, x - .19, x + .19, yy - .1, yy + .72, zz + .29, .27, 'slate', 'ridge_s', True, .06, .08, .02, 2, 3, lift=.025, board=.028)
    # the clock tower
    tx, ty, t = .35, -.72, .46
    m.box((tx, ty, .18), (t + .08, t + .08, .1), 'rock', ch=.03)
    wall(m, tx - t, tx + t, ty - t, ty + t, .2, 2.95, 'castle', 5)
    for z, o in ((1.12, .05), (2.08, .05), (2.95, .1)):
        m.box((tx, ty, z), (t + o, t + o, .05), 'stone', ch=.02)
    for z in [.3 + .2 * i for i in range(13)]:       # corner stones
        for sx in (-1, 1):
            m.jit(.85, 1.05)
            w = .1 if round(z * 5) % 2 else .065
            m.box((tx + sx * (t - w + .015), ty - t - .0, z), (w, .03, .085), 'rock', ch=.012)
            m.box((tx + sx * (t + .0), ty - t + w - .015, z), (.03, w, .085), 'rock', ch=.012)
    m.tint = 1
    gate_arch(m, tx, .24, ty - t, .52, .78, 9, 'white')
    m.box((tx, ty - t - .14, 1.24), (.4, .16, .035), 'stone', ch=.015)      # the balcony
    for i in range(6):
        m.box((tx - .35 + i * .14, ty - t - .27, 1.36), (.022, .022, .09), 'white')
    m.box((tx, ty - t - .27, 1.46), (.4, .032, .022), 'white', ch=.01)
    for s in (-1, 1):
        m.box((tx + s * .38, ty - t - .14, 1.46), (.022, .15, .022), 'white')
        m.jit()
        m.box((tx + s * .28, ty - t - .1, 1.15), (.045, .1, .07), 'stone', top=1)
    m.tint = 1
    m.slab(at(arch(.34, .52), tx, 1.27), ty - t, .03, 'window')
    cz = 2.5       # the clock
    m.tube([(tx, ty - t - .06, cz), (tx, ty - t, cz)], .32, 'gold', 16, 'gold'), m.tube([(tx, ty - t - .085, cz), (tx, ty - t, cz)], .265, 'white', 16, 'white')
    for i in range(12):
        a = TAU * i / 12
        q = .022 if i % 3 else .034
        m.box((tx + .215 * math.sin(a), ty - t - .09, cz + .215 * math.cos(a)), (q * .6, .006, q), 'dark')
    m.tube([(tx, ty - t - .1, cz), (tx - .09, ty - t - .1, cz + .1)], .018, 'ridge_b', 4, 'ridge_b'), m.tube([(tx, ty - t - .1, cz), (tx + .06, ty - t - .1, cz + .18)], .014, 'ridge_b', 4, 'ridge_b')
    m.ball((tx, ty - t - .1, cz), .032, 'gold', 1)
    for sx in (-1, 1):      # the belfry
        for sy in (-1, 1):
            m.box((tx + sx * .36, ty + sy * .36, 3.27), (.07, .07, .28), 'white', ch=.015)
    m.box((tx, ty, 3.02), (.42, .42, .03), 'stone')
    m.box((tx, ty, 3.55), (.47, .47, .04), 'stone', ch=.015)
    m.tube([(tx, ty, 3.1), (tx, ty, 3.17), (tx, ty, 3.32), (tx, ty, 3.42)], [.21, .16, .13, .05], 'gold', 10, 'gold')
    top = cone_roof(m, tx, ty, 3.58, .6, 1.12, 'slate', 'ridge_s', 6, 12, square=True, flare=.75)
    m.ball(tuple(top), .07, 'gold', 1), m.tube([top, top + V((0, 0, .42))], .016, 'iron', 4, 'iron')
    for s in (1, -1):
        m.grid(lambda u, v: top + V((.02 + .4 * (u if s > 0 else 1 - u), .04 * math.sin(7 * (u if s > 0 else 1 - u)) - .002 * s, .4 - .2 * v)), 4, 1, 'ridge_b')
    # the stair turret at the corner
    prof = [(.1, .46), (.3, .42), (1.7, .4), (2.05, .48), (2.4, .48)]
    lathe(m, -1.85, -.5, prof, 'castle', 14)
    studs(m, -1.85, -.5, prof, 'rock', 26, hi=1.7, skip=((20, 60),))
    m.tube([(-1.85, -.5, 2.03), (-1.85, -.5, 2.09)], .52, 'stone', 14, 'stone')
    for a in (-90, -150, -30):
        with moved(m, -1.85, -.5, 0, a + 90):
            m.slab(at(arch(.18, .27), 0, 2.12), -.47, .03, 'slit')
            if a == -90:
                m.slab(at(arch(.18, .3), 0, 1.2), -.4, .04, 'slit')
    q = cone_roof(m, -1.85, -.5, 2.4, .62, 1.05, 'slate', 'ridge_s', 5, 12, flare=.6)
    m.ball(tuple(q), .06, 'gold', 1)
    # banners, court, garden
    for x in (1.45,):
        z = .98
        m.slab([(x - .1, z - .5), (x, z - .58), (x + .1, z - .5), (x + .1, z), (x - .1, z)], y0 - .03, .02, 'ridge_b', side='gold')
        m.ball((x, y0 - .06, z - .2), .045, 'gold', 1)
    steps(m, tx, ty - t - .32, .42, 3)
    for x in (-.35, 1.05):
        lantern(m, x, -1.55, .72, .1)
    # a round fountain
    fx, fy = -1.45, -1.62
    lathe(m, fx, fy, [(.1, .5), (.3, .46)], 'white', 12), drum(m, fx, fy, .46, .38, .3, .3, 'white', 12), disc(m, fx, fy, .4, .27, 'water', 12)
    lathe(m, fx, fy, [(.25, .09), (.5, .06), (.58, .2), (.62, .22)], 'white', 10, cap='water')
    lathe(m, fx, fy, [(.6, .05), (.78, .035)], 'white', 6), m.ball((fx, fy, .82), .06, 'gold', 1)
    for i in range(5):
        a = TAU * i / 5 + .3
        m.tube([(fx + .2 * math.cos(a), fy + .2 * math.sin(a), .6), (fx + .28 * math.cos(a), fy + .28 * math.sin(a), .5), (fx + .32 * math.cos(a), fy + .32 * math.sin(a), .28)], .018, 'water', 4, 'water', (0, 0))
    for x, y, w, d in ((1.95, -1.55, .3, .62), (2.02, .75, .25, .95)):
        m.box((x, y, .15), (w, d, .05), 'stone', ch=.02, cap='lawn')
        for i in range(max(2, round(d / .16))):
            blooms(m, [(x - w * .55, y - d * .8 + i * .28, .24)], .05, (('red', 'gold', 'pink', 'white')[i % 4],))
    smalltree(m, 2.02, -1.25, 1.25), smalltree(m, 2.05, .5, 1.35), smalltree(m, 2.05, 1.3, 1.1)
    for x in (-1.15,):
        m.jit()
        m.box((x, 1.2, 3.0), (.15, .15, .42), 'rock', ch=.02), m.box((x, 1.2, 3.45), (.2, .2, .05), 'stone', ch=.02, cap='iron')
    m.tint = 1
    return m


def laboratory():
    """A crooked alchemist's tower with a timber room on top, an orangery of ribs and a copper still."""
    m = Rich("Laboratory")
    m.face([(1.93 * math.copysign(abs(math.cos(a)) ** .5, math.cos(a)), 1.93 * math.copysign(abs(math.sin(a)) ** .5, math.sin(a)), .02) for a in (TAU * i / 24 for i in range(24))], 'lawn', T45[:24])
    tx, ty = .62, .5
    # the hall
    x0, x1, y0, y1 = -1.7, .3, .15, 1.45
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, .1), ((x1 - x0) / 2 + .08, (y1 - y0) / 2 + .08, .1), 'rock', ch=.03)
    frame_wall(m, x0, x1, y0, y1, .16, .95, .5)
    for x in (-1.42, -.98, -.35):
        pane(m, x, .4, y0 - .02, .27, .38, 'violet', True)
    big_roof(m, x0, x1, y0, y1, .95, 1.02, 'roof', 'ridge_r', False, .14, .18, .1, 6, 9, board=.055, curl=.05)
    m.box((-1.1, 1.05, 1.75), (.15, .15, .45), 'rock', ch=.02), m.box((-1.1, 1.05, 2.22), (.2, .2, .05), 'stone', ch=.02, cap='iron')
    for i in range(3):
        m.box((-1.15 + .1 * i, 1.0, 2.32), (.04, .04, .06), 'copper')
    # the tower
    prof = [(0, .92), (.25, .78), (.9, .68), (1.55, .66), (1.8, .82)]
    lathe(m, tx, ty, prof, 'castle', 16)
    studs(m, tx, ty, prof, 'rock', 46, hi=1.5, skip=((-90, 26),))
    with moved(m, tx, ty):
        gate_arch(m, 0, .12, -.74, .44, .7, 9, 'white')
        steps(m, 0, -.98, .3, 2, .06)
        pane(m, 0, 1.12, -.68, .24, .34)
    for i in range(14):     # braces under the room
        a = TAU * i / 14
        c, s = math.cos(a), math.sin(a)
        m.jit()
        m.tube([(tx + .66 * c, ty + .66 * s, 1.42), (tx + .98 * c, ty + .98 * s, 1.84)], .038, 'dark', 4, 'dark', (0, 0))
    m.tint = 1
    m.tube([(tx, ty, 1.82), (tx, ty, 1.92)], 1.04, 'dark', 16, 'plank')
    lathe(m, tx, ty, [(1.92, .92), (2.28, .95), (2.64, .98)], 'plaster', 16)
    for i in range(16):
        a = TAU * (i + .5) / 16
        c, s = math.cos(a), math.sin(a)
        m.jit(.88, 1.08)
        m.tube([(tx + .93 * c, ty + .93 * s, 1.92), (tx + .985 * c, ty + .985 * s, 2.62)], .036, 'dark', 4, 'dark', (0, 0))
    m.tint = 1
    m.tube([(tx, ty, 2.0), (tx, ty, 2.05)], .955, 'dark', 16, 'dark', (0, 0)), m.tube([(tx, ty, 2.57), (tx, ty, 2.65)], 1.0, 'dark', 16, 'dark', (0, 0))
    for i in (-2, -1, 0, 1, 2):
        with moved(m, tx, ty, 0, i * 45):
            m.slab(at(arch(.27, .4), 0, 2.1), -.945, .05, 'window')
    top = cone_roof(m, tx, ty, 2.62, 1.2, 1.75, 'violet', 'ridge_v', 8, 16, (.42, .1), flare=.62, lift=.045)
    m.ball(tuple(top), .07, 'gold', 1)      # a star on the bent tip
    c = top + V((.03, 0, .24))
    for s in (1, -1):
        pts = [c + V(((.2 if i % 2 == 0 else .085) * math.sin(TAU * i / 10), -.03 * s, (.2 if i % 2 == 0 else .085) * math.cos(TAU * i / 10))) for i in range(10)]
        for i in range(10):
            m.poly([c + V((0, -.07 * s, 0)), pts[i], pts[(i + 1) % 10]], 'gold', (0, -s, 0))
            if s > 0:
                m.poly([pts[i], pts[(i + 1) % 10], pts[(i + 1) % 10] + V((0, .06, 0)), pts[i] + V((0, .06, 0))], 'gold', (pts[i] + pts[(i + 1) % 10]) / 2 - c)
    # the telescope out of the roof
    m.box((tx - .42, ty - .78, 2.98), (.19, .2, .2), 'plaster', rot=-28)
    with moved(m, tx - .42, ty - .8, 0, -28):
        big_roof(m, -.19, .19, -.2, .4, 3.17, .24, 'violet', 'ridge_v', True, .05, .07, .02, 2, 3, lift=.025, board=.025)
        m.slab(at(arch(.26, .3), 0, 2.82), -.19, .02, 'gate')
        m.tube([(0, -.15, 2.95), (0, -.5, 3.15)], [.075, .085], 'gold', 9, 'gold', (0, 0)), m.tube([(0, -.46, 3.127), (0, -.78, 3.31)], [.1, .115], 'copper', 9, 'water')
        m.tube([(0, -.74, 3.287), (0, -.8, 3.321)], .13, 'gold', 9, 'water')
    # the orangery: white ribs over beds and a little palm
    ox, oy, R = -1.12, -.95, .66
    m.tint = 1
    lathe(m, ox, oy, [(0, R + .05), (.2, R + .02)], 'stone', 12, cap='dark')
    for i in range(12):
        a = TAU * i / 12
        m.tube([(ox + R * math.cos(t) * math.cos(a), oy + R * math.cos(t) * math.sin(a), .2 + R * .95 * math.sin(t)) for t in (0, .4, .8, 1.2, 1.5)], .022, 'white', 4, 'white', (0, 0))
    for t in (.4, .85):
        n = 12
        m.tube([(ox + R * math.cos(t) * math.cos(TAU * i / n), oy + R * math.cos(t) * math.sin(TAU * i / n), .2 + R * .95 * math.sin(t)) for i in range(n + 1)], .018, 'white', 4, 'white', (0, 0))
    m.ball((ox, oy, .2 + R * .95), .07, 'gold', 1)
    m.tube([(ox, oy, .2), (ox + .03, oy, .42), (ox, oy, .55)], .035, 'wood', 5, 'wood')
    for i in range(6):
        a = TAU * i / 6
        c, s = math.cos(a), math.sin(a)
        for e in (1, -1):
            m.poly([(ox, oy, .56), (ox + .16 * c - .05 * s, oy + .16 * s + .05 * c, .62), (ox + .33 * c, oy + .33 * s, .47), (ox + .16 * c + .05 * s, oy + .16 * s - .05 * c, .62)], 'leaf', (0, 0, e))
    blooms(m, [(ox + .42 * math.cos(TAU * i / 9), oy + .42 * math.sin(TAU * i / 9), .27) for i in range(9)], .06, ('red', 'gold', 'violet', 'white'))
    # the still
    sx, sy = 1.25, -1.15
    m.tint = 1
    m.box((sx, sy, .04), (.62, .45, .04), 'stone', ch=.02)
    for i in range(5):
        a = TAU * i / 5
        m.jit(.8, 1)
        m.box((sx - .2 + .17 * math.cos(a), sy + .17 * math.sin(a), .13), (.06, .05, .06), 'rock', ch=.015, rot=i * 72)
    m.tint = 1
    m.ball((sx - .2, sy, .16), .12, 'ember', 1.1), m.ball((sx - .2, sy - .06, .2), .07, 'gold', 1.4)
    lathe(m, sx - .2, sy, [(.26, .12), (.34, .25), (.5, .3), (.66, .22), (.78, .09), (.95, .075)], 'copper', 12)
    m.tube([(sx - .2, sy, .4), (sx - .2, sy, .45)], .3, 'gold', 12, 'gold', (0, 0))
    m.tube([(sx - .2, sy, .92), (sx - .12, sy, 1.08), (sx + .08, sy, 1.06), (sx + .27, sy, .8), (sx + .32, sy, .52)], [.075, .07, .05, .035, .03], 'copper', 7, 'copper', (0, 0))
    lathe(m, sx + .33, sy, [(.08, .15), (.2, .19), (.32, .15), (.42, .055), (.52, .05)], 'crystal', 10)
    m.tube([(sx + .33, sy, .5), (sx + .33, sy, .54)], .07, 'white', 8, 'white')
    for dx, dz, r in ((.1, .62, .035), (.16, .74, .045), (.08, .86, .03)):
        m.ball((sx + .33 + dx, sy - .05, dz), r, 'crystal', 1)
    # stepping stones, lamps, bookish table
    for i, (x, y) in enumerate(((.6, -.78), (.52, -1.05), (.62, -1.32), (.5, -1.6), (.4, -1.85))):
        m.jit(.9, 1.05)
        m.tube([(x, y, 0), (x, y, .045)], .14 - .012 * (i % 2), 'stone', 7, 'stone', (0, 1))
    m.tint = 1
    lantern(m, .2, -.75, .62, 0), lantern(m, -.25, -1.75, .62, 0)
    m.box((-1.0, -.02, .28), (.3, .11, .02), 'plank')
    for x in (-1.24, -.76):
        m.box((x, -.02, .13), (.025, .08, .13), 'dark')
    for i, c in enumerate(('red', 'ridge_b', 'gold')):
        m.box((-1.17, -.02, .315 + i * .035), (.075, .055, .016), c, rot=12 * i)
    m.ball((-.85, -.02, .36), .06, 'water', 1), lathe(m, -.98, -.02, [(.3, .04), (.36, .045), (.42, .015)], 'leaf', 7)
    smalltree(m, 1.6, 1.55, 1.3), smalltree(m, -1.72, -.05, .9), smalltree(m, 1.75, -.25, .9)
    return m


def tavern():
    """A cooper's joke: half the house is a giant barrel, with a terrace on its back and a door in its lid."""
    m = Rich("Tavern")
    m.box((0, 0, .03), (.96, .47, .03), 'stone', ch=.012)
    cx, cz, L = -.47, .5, .4
    # staves, each its own shade
    n, rs, ys = 18, (.40, .455, .47, .455, .40), (-1, -.5, 0, .5, 1)
    for i in range(n):
        m.jit(.84, 1.08)
        a0, a1 = TAU * i / n + .015, TAU * (i + 1) / n - .015
        for j in range(4):
            q = [V((cx + rs[t] * math.cos(a), .02 + ys[t] * L, cz + rs[t] * math.sin(a))) for t, a in ((j, a0), (j, a1), (j + 1, a1), (j + 1, a0))]
            c = sum(q, V()) / 4
            m.poly(q, 'wood', c - V((cx, c.y, cz)))
    m.tint = .55
    m.tube([(cx, .02 - L * .97, cz), (cx, .02, cz), (cx, .02 + L * .97, cz)], [.39, .44, .39], 'dark', 14, 'dark')
    m.tint = 1
    for y, r in ((-.86, .425), (-.42, .468), (.42, .468), (.86, .425)):
        m.tube([(cx, .02 + (y - .075) * L, cz), (cx, .02 + (y + .075) * L, cz)], r + .008, 'iron', 18, 'iron', (0, 0))
    y = .02 - L * .95      # the lid
    for i in range(6):
        a, b = -.375 + .125 * i, -.375 + .125 * (i + 1)
        m.jit(.92, 1.1)
        h = lambda x: math.sqrt(max(0, .388 ** 2 - x * x))
        m.poly([(cx + a + .005, y, cz - h(a)), (cx + b - .005, y, cz - h(b)), (cx + b - .005, y, cz + h(b)), (cx + a + .005, y, cz + h(a))], 'plank', (0, -1, 0))
    m.tint = 1
    gate_arch(m, cx - .06, .07, y, .27, .48, 7, 'trim')
    m.slab([(cx + .22 + .08 * math.cos(TAU * i / 8), .5 + .08 * math.sin(TAU * i / 8)) for i in range(8)], y, .035, 'window')
    m.tube([(cx + .02, y - .02, .76), (cx + .02, y - .12, .76)], .03, 'gold', 6, 'gold'), m.tube([(cx + .02, y - .1, .77), (cx + .02, y - .1, .68)], .02, 'gold', 6, 'gold'), m.box((cx + .02, y - .07, .81), (.055, .014, .014), 'gold')
    for yy in (-.22, .28):
        for s in (-1, 1):
            m.box((cx + s * .33, yy, .13), (.11, .05, .1), 'dark', top=.75)
    # the terrace on top
    planks(m, cx - .4, cx + .42, -.3, .36, .985, 6, 'plank')
    for x in (cx - .39, cx, cx + .38):
        m.box((x, -.29, 1.09), (.018, .018, .1), 'dark')
    for x in (cx - .39,):
        m.box((x, .34, 1.09), (.018, .018, .1), 'dark'), m.box((x, .02, 1.18), (.018, .34, .018), 'wood', ch=.006)
    m.box((cx, -.29, 1.18), (.41, .02, .018), 'wood', ch=.006)
    keg(m, cx - .06, .1, 1.09, .075, .09, 'z')
    m.tube([(cx - .06, .1, 1.1), (cx - .06, .1, 1.62)], .014, 'dark', 4, 'dark')      # the parasol
    for i in range(10):
        a0, a1 = TAU * i / 10, TAU * (i + 1) / 10
        p = [V((cx - .06 + .36 * math.cos(a), .1 + .36 * math.sin(a), 1.45)) for a in (a0, a1)]
        t = V((cx - .06, .1, 1.64))
        c = 'violet' if i % 2 else 'white'
        m.poly([t, *p], c, (0, 0, 1)), m.poly([p[0], p[1], p[1] - V((0, 0, .05)), (p[0] + p[1]) / 2 - V((0, 0, .075)), p[0] - V((0, 0, .05))], c, p[0] + p[1] - V((cx - .06, .1, 0)) * 2)
    m.ball((cx - .06, .1, 1.65), .025, 'gold', 1)
    for x in (cx + .17,):
        m.tube([(x, .1, 1.0), (x, .1, 1.09)], .055, 'dark', 7, 'wood', (0, 1))
    # the house beside it, tall and top-heavy
    x0, x1, y0, y1 = .06, .78, -.3, .4
    wall(m, x0, x1, y0, y1, .05, .62, 'castle', 2)
    stonework(m, x0, x1, y0 - .005, .08, .6, 8, 'rock', ((.3, .3, .17, .3), (.61, .4, .16, .2)), (.075, .042))
    stonework(m, y0, y1, x1 + .005, .08, .6, 7, 'rock', (), (.075, .042), '+x')
    m.slab(at(arch(.22, .42), .3, .06), y0, .04, 'door'), m.slab(at(arch(.2, .26), .61, .27), y0, .04, 'window')
    m.box((.3, y0 - .07, .05), (.16, .06, .02), 'stone', ch=.01)
    frame_wall(m, x0 - .07, x1 + .07, y0 - .09, y1 + .05, .64, 1.2, .3)
    for i in range(4):
        m.box((x0 + .02 + i * .227, y0 - .05, .6), (.026, .07, .03), 'dark')
    pane(m, .42, .8, y0 - .11, .25, .29, 'violet', True)
    big_roof(m, x0 - .07, x1 + .07, y0 - .09, y1 + .05, 1.2, .86, 'violet', 'ridge_v', True, .08, .11, .05, 6, 5, lift=.03, board=.036, curl=.03)
    m.slab([(.42 + .085 * math.cos(TAU * i / 8), 1.5 + .085 * math.sin(TAU * i / 8)) for i in range(8)], y0 - .08, .03, 'window')
    m.box((.72, .22, 1.72), (.075, .075, .32), 'rock', ch=.012), m.box((.72, .22, 2.05), (.105, .105, .03), 'stone', ch=.012, cap='iron')
    for r, dz, dx in ((.045, 2.14, 0), (.06, 2.23, .03), (.075, 2.34, .08)):
        m.ball((.72 + dx, .22, dz), r, 'white', .9)
    # the mug
    m.box((.06, -.38, .98), (.016, .1, .016), 'iron'), m.box((.06, -.44, .93), (.008, .008, .05), 'iron')
    lathe(m, .06, -.42, [(.68, .068), (.84, .078)], 'gold', 10, cap='white')
    for dx, dy, r in ((0, 0, .06), (.05, -.02, .04), (-.05, -.01, .042), (.01, -.05, .04)):
        m.ball((.06 + dx, -.42 + dy, .86), r, 'white', .8)
    m.tube([(.13, -.42, .81), (.185, -.42, .79), (.185, -.42, .73), (.13, -.42, .71)], .014, 'gold', 5, 'gold')
    lantern(m, .5, -.36, .5), keg(m, .78, -.4, .12, .068, .062, 'z'), keg(m, .9, -.36, .1, .06, .055, 'z')
    m.tint = 1
    return m


def smelter():
    """A bottle kiln with a burning mouth; iron runs down a channel into the moulds, ore comes up a ramp."""
    m = Rich("Smelter")
    m.box((0, 0, .03), (.96, 1.45, .03), 'stone', ch=.015)
    for i in range(5):
        for j in range(3):
            m.jit(.88, 1.02)
            m.box((-.68 + .34 * i + .1 * (j % 2), -1.24 + .3 * j, .064), (.145, .125, .01), 'rock', ch=.006)
    kx, ky = -.24, .42
    m.tint = 1
    lathe(m, kx, ky, [(.04, .72), (.2, .68)], 'rock', 14, False, 'stone')
    prof = [(.18, .6), (.5, .64), (.85, .58), (1.25, .4), (1.65, .28), (2.05, .235), (2.2, .29)]
    m.rnd.seed(4)
    BR = (.56, .44, .62)
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        m.tint = tuple(c * m.rnd.uniform(.95, 1.04) for c in BR)
        drum(m, kx, ky, r0, r1, z0, z1, 'copper', 16)
    for _ in range(105):     # bricks
        a, z = m.rnd.uniform(0, 360), m.rnd.uniform(.28, 1.95)
        if abs((a + 90 + 180) % 360 - 180) < 32 and z < .95:
            continue
        r, t, q = radius(prof, z), math.radians(a), m.rnd.uniform(.75, 1.3)
        m.tint = tuple(c * q for c in BR)
        m.box((kx + (r - .012) * math.cos(t), ky + (r - .012) * math.sin(t), z), (.072, .024, .034), 'copper', ch=.008, rot=a + 90)
    m.tint = 1
    for z in (.98, 1.62):
        r = radius(prof, z)
        m.tube([(kx, ky, z - .035), (kx, ky, z + .035)], [r + .035, r + .01], 'iron', 16, 'iron', (0, 0))
        for i in range(8):
            a = TAU * i / 8
            m.ball((kx + (r + .02) * math.cos(a), ky + (r + .02) * math.sin(a), z), .022, 'steel', 1)
    lathe(m, kx, ky, [(2.16, .31), (2.28, .31)], 'rock', 14), drum(m, kx, ky, .31, .2, 2.28, 2.28, 'rock', 14), disc(m, kx, ky, .215, 2.24, 'ember', 12)
    puff(m, kx, ky, 2.42, .95)
    # the mouth
    y = ky - .69
    m.slab(at(arch(.52, .56), kx, .16), y + .03, .02, 'ember'), m.slab(at(arch(.34, .38), kx, .16), y + .01, .012, 'gold')
    for i in range(9):
        a = math.pi * (i + .5) / 9
        m.jit(.85, 1.08)
        with moved(m, kx, y - .03, .44):
            c, s = math.cos(a), math.sin(a)
            q = [V((c * r + s * w, -.05, s * r - c * w)) for r, w in ((.27, -.045), (.27, .045), (.4, .062), (.4, -.062))]
            m.poly(q, 'stone', (0, -1, 0))
            for p0, p1 in zip(q, q[1:] + q[:1]):
                m.poly([p0, p1, p1 + V((0, .16, 0)), p0 + V((0, .16, 0))], 'stone', (p0 + p1) / 2 - V((c * .335, 0, s * .335)))
    for s in (-1, 1):
        for i in range(2):
            m.jit(.85, 1.08)
            m.box((kx + s * .335, y - .0, .23 + .15 * i), (.07, .09, .07), 'stone', ch=.014)
    m.tint = 1
    # the running iron
    m.box((kx, -.58, .1), (.1, .3, .06), 'rock', ch=.02, cap='ember')
    m.box((kx, -.98, .1), (.5, .14, .06), 'rock', ch=.02, cap='ember')
    for i, c in enumerate(('ember', 'gold', 'copper', 'steel')):
        x = kx - .36 + .24 * i
        m.box((x, -1.21, .1), (.1, .12, .06), 'rock', ch=.014), m.box((x, -1.21, .165), (.062, .085, .012), c, top=.85)
    # the smith's lean-to
    for x, yy, h in ((.42, -.52, .86), (.88, -.52, .86), (.88, .28, 1.12)):
        m.jit()
        m.box((x, yy, h / 2), (.036, .036, h / 2), 'dark')
    m.tint = 1
    P = lambda u, v: V((.34 + .6 * u, .38 - 1.0 * v, 1.2 - .36 * v ** .8 + .04 * (2 * u - 1) ** 2))
    shingles(m, P, 5, 4, 'slate', 'ridge_s', lift=.03)
    m.tint = .6
    m.grid(lambda u, v: P(1 - u, v) - V((0, 0, .04)), 3, 3, 'wood')
    m.tint = 1
    for u in (0, 1):
        m.tube([P(u, v) + V((0, 0, .012)) for v in (0, .5, 1.02)], .034, 'trim', 5, 'trim')
    m.box((.64, -.62, .72), (.36, .03, .035), 'dark')
    m.tube([(.62, -.18, .05), (.62, -.18, .22)], [.12, .1], 'dark', 7, 'logend', (0, 1))      # the anvil
    m.box((.62, -.18, .26), (.06, .045, .05), 'iron'), m.box((.62, -.18, .335), (.13, .058, .03), 'iron', ch=.01), m.tube([(.49, -.18, .34), (.38, -.18, .355)], [.04, .008], 'iron', 5, 'iron')
    m.box((.68, -.18, .378), (.05, .03, .014), 'ember'), m.tube([(.72, -.26, .39), (.56, -.36, .42)], .012, 'wood', 4, 'wood'), m.box((.735, -.25, .39), (.03, .045, .028), 'steel')
    for i, (x, h) in enumerate(((.5, .3), (.62, .24), (.74, .28))):
        m.box((x, -.6, .7 - h / 2), (.012, .012, h / 2 - .03), 'wood'), m.box((x, -.6, .7 - h), (.045, .02, .03), ('steel', 'iron', 'steel')[i])
    keg(m, .82, .12, .17, .1, .13, 'z')
    # the bellows
    m.box((-.82, -.22, .2), (.1, .22, .03), 'dark'), m.box((-.82, -.22, .3), (.095, .2, .07), 'red', top=.92), m.box((-.82, -.22, .385), (.1, .22, .018), 'wood')
    m.tube([(-.82, .0, .3), (-.72, .14, .32)], [.05, .025], 'gold', 6, 'gold')
    # the ramp with an ore cart
    a, b = V((.8, 1.36, .1)), V((-.02, .98, 1.18))
    d = (b - a)
    side = V((-d.y, d.x, 0)).normalized() * .13
    for s in (-1, 1):
        m.tube([a + side * s, b + side * s], .026, 'wood', 5, 'wood')
    for i in range(9):
        p = a + d * ((i + .5) / 9)
        m.jit(.85, 1.05)
        m.tube([p - side * 1.25 + V((0, 0, .03)), p + side * 1.25 + V((0, 0, .03))], .024, 'plank', 4, 'dark')
    m.tint = 1
    for t in (.45, .85):
        p = a + d * t
        for s in (-1, 1):
            m.box((p.x + side.x * s, p.y + side.y * s, p.z / 2), (.028, .028, p.z / 2), 'dark')
    c = a + d * .66 + V((0, 0, .14))
    m.box(tuple(c), (.13, .11, .08), 'iron', top=1.15, rot=25)
    for dx, dy, r, q in ((0, 0, .09, 'copper'), (.07, .04, .06, 'gold'), (-.06, -.03, .065, 'copper')):
        m.ball((c.x + dx, c.y + dy, c.z + .09), r, q, .8)
    for x, yy, q, s in ((.6, 1.0, 'void', 1.3), (-.8, 1.2, 'copper', 1.0), (.78, -1.1, 'void', .9)):
        for i in range(6):
            t = TAU * i / 5
            rr = 0 if i == 5 else .1
            m.jit(.85, 1.25)
            m.ball((x + rr * s * math.cos(t), yy + rr * s * math.sin(t), .07 + (.09 * s if i == 5 else 0)), .078 * s, q, .85)
    m.tint = 1
    for i, (x, z) in enumerate(((.42, .09), (.56, .09), (.49, .15))):
        m.box((x, -.98, z), (.06, .11, .03), ('steel', 'steel', 'gold')[i], top=.8)
    return m


def fisherhut():
    """An old boat turned over for a roof, on a little pier."""
    m = Rich("FisherHut")
    for x in (-.4, .4):
        for y in (-.4, .4):
            m.jit(.85, 1)
            m.tube([(x, y, 0), (x, y, .2)], .045, 'dark', 6, 'logend', (0, 1))
    planks(m, -.47, .47, -.46, .46, .13, 8, 'plank', 'x', .025)
    x0, x1, y0, y1 = -.33, .15, -.12, .36
    n = 6
    for i in range(n):      # painted boards
        for a, b, along in (((x0, y0), (x1, y0), 0), ((x1, y0), (x1, y1), 1), ((x1, y1), (x0, y1), 0), ((x0, y1), (x0, y0), 1)):
            t = m.rnd.uniform(.72, .9)
            m.tint = (t * .82, t * .95, t)
            px, py = a[0] + (b[0] - a[0]) * (i + .5) / n, a[1] + (b[1] - a[1]) * (i + .5) / n
            w = .5 / n - .004
            m.box((px, py, .38), (.018, w, .23) if along else (w, .018, .23), 'water')
    m.tint = 1
    m.slab(at(arch(.2, .36), -.17, .155), y0 - .015, .03, 'door')
    m.tube([(.05, y0 - .05, .42), (.05, y0, .42)], .072, 'white', 10, 'white'), m.tube([(.05, y0 - .06, .42), (.05, y0, .42)], .048, 'gold', 10, 'gold')
    m.box((.05, y0 - .063, .42), (.048, .004, .007), 'white'), m.box((.05, y0 - .063, .42), (.007, .004, .048), 'white')
    # the boat
    cx, cy, L = -.09, .12, .46

    def hull(u, v):         # v: 0 the keel ... 1 the gunwale
        t = 2 * u - 1
        q = 1 - abs(t) ** 2.8
        w, h = .34 * q ** .8, .36 * (1 - .28 * abs(t) ** 3) + (.1 * max(0, -t) ** 3)
        a = v * math.pi / 2
        z = .6 + h * math.cos(a) ** .85 + .07 * t * t * v
        return V((cx + L * t * (1 + .06 * (1 - v) * abs(t)), cy - w * math.sin(a), z))
    rows = 6
    for s in (1, -1):
        for r in range(rows):
            t = m.rnd.uniform(.9, 1.06)
            m.tint = t
            cell = 'straw' if r in (4,) else 'white' if r == 5 else 'wood'
            for i in range(8):
                q = [hull(u, v) for u, v in ((i / 8, r / rows), ((i + 1) / 8, r / rows), ((i + 1) / 8, (r + 1) / rows), (i / 8, (r + 1) / rows))]
                o = .012 * (1 + r % 2)      # clinker laps
                q = [V((p.x, cy + (p.y - cy) * s, p.z)) for p in q]
                c = sum(q, V()) / 4
                out = V((0, c.y - cy, c.z - .55)).normalized()
                q = [p + out * o * e for p, e in zip(q, (.2, .2, 1, 1))]
                if (q[0] - q[1]).length < 1e-4 and (q[2] - q[3]).length < 1e-4:
                    continue
                m.poly(q, cell, out)
        m.tint = .9
        m.tube([V((p.x, cy + (p.y - cy) * s * 1.05, p.z - .005)) for p in (hull(i / 10, 1) for i in range(11))], .024, 'dark', 5, 'dark')
    m.tint = .5     # a solid hull behind the laps
    for s in (1, -1):
        f = lambda u, v: (lambda p: V((cx + (p.x - cx) * .97, cy + (p.y - cy) * s * .97, p.z - .012)))(hull(u if s > 0 else 1 - u, v))
        m.grid(f, 8, 6, 'wood')
    m.tint = .55
    m.face([V((p.x, p.y, p.z + .02)) for p in (hull(i / 10, 1) for i in range(11))][::-1] + [V((p.x, 2 * cy - p.y, p.z + .02)) for p in (hull(i / 10, 1) for i in range(1, 10))], 'dark', T45[:20])
    m.tint = 1
    m.tube([hull(i / 8, 0) + V((0, 0, .012)) for i in range(9)], [.03, .028, .026, .026, .026, .026, .026, .028, .03], 'dark', 5, 'dark')
    m.tube([(.0, .26, .8), (.0, .26, 1.1), (.0, .26, 1.14)], [.04, .04, .06], 'iron', 7, 'iron'), m.tube([(0, .26, 1.17), (0, .26, 1.21)], [.075, .02], 'iron', 7, 'iron')
    for r, z, dx in ((.035, 1.27, .01), (.05, 1.35, .04), (.06, 1.45, .09)):
        m.ball((dx, .26, z), r, 'white', .9)
    # a gull on the keel
    gx, gz = -.3, .985
    m.ball((gx, cy, gz + .05), .05, 'white', .85), m.ball((gx - .045, cy, gz + .105), .03, 'white', 1), m.tube([(gx - .07, cy, gz + .105), (gx - .115, cy, gz + .095)], [.012, .003], 'ember', 4, 'ember')
    m.tube([(gx + .03, cy, gz + .055), (gx + .105, cy, gz + .06)], [.03, .008], 'rock', 5, 'rock')
    # fish drying, net with floats
    for y in (-.3, .36):
        m.box((.38, y, .42), (.018, .018, .28), 'dark')
    m.tube([(.38, -.34, .69), (.38, .4, .69)], .014, 'wood', 5, 'wood')
    for i in range(4):
        fish(m, .38, -.2 + i * .15, .55, .075, ('steel', 'copper', 'water', 'steel')[i], True)
    pts = [V((-.44 + .1 * i, -.36 + .02 * math.sin(i * 2), .17 + .06 * math.sin(i * 1.3) ** 2)) for i in range(4)]
    m.tube(pts, [.05, .065, .06, .04], 'rock', 6, 'rock')
    for i, p in enumerate(pts):
        m.ball((p.x, p.y - .06, p.z + .03), .032, 'red' if i % 2 else 'white', 1)
    m.box((.1, -.33, .19), (.1, .07, .04), 'wood', ch=.01, cap='dark')
    for i in range(3):
        fish(m, .1, -.37 + .04 * i, .24 + .01 * i, .075, ('steel', 'copper', 'steel')[i])
    keg(m, .3, -.36, .24, .065, .085, 'z')
    m.tube([(-.38, -.1, .16), (-.45, -.3, .95)], .011, 'dark', 4, 'dark'), m.tube([(-.45, -.3, .95), (-.45, -.36, .5)], .004, 'white', 3, 'white')
    lantern(m, -.02 - .0, y0 - .06, .52)
    m.tint = 1
    return m


FIVE = (("Castle", townhall), ("Laboratory", laboratory), ("Tavern", tavern), ("Smelter", smelter), ("FisherHut", fisherhut))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    only = args[3].split(",") if len(args) > 3 else None
    sc = bpy.context.scene
    for o in sc.objects:
        o.hide_render = True
    mt = k.material()
    nt = mt.node_tree
    for nd in [n for n in nt.nodes if n.type == "MIX"]:
        nd.inputs["B"].default_value = (.93, .9, .95, 1)
    tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE")
    links = [l.to_socket for l in tex.outputs[0].links]
    mul, att = nt.nodes.new("ShaderNodeMix"), nt.nodes.new("ShaderNodeVertexColor")
    mul.data_type, mul.blend_type, att.layer_name = 'RGBA', 'MULTIPLY', "Shade"
    mul.inputs["Factor"].default_value = 1
    nt.links.new(tex.outputs[0], mul.inputs["A"]), nt.links.new(att.outputs[0], mul.inputs["B"])
    for s in links:
        nt.links.new(mul.outputs["Result"], s)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.004))
    lawn = bpy.data.materials.new("Lawn")
    lawn.use_nodes = True
    p = lawn.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value, p.inputs["Roughness"].default_value, p.inputs["Specular IOR Level"].default_value = (.3, .58, .13, 1), 1, 0
    bpy.context.active_object.data.materials.append(lawn)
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
    sc.camera, cd.type = cam, 'ORTHO'
    sc.render.resolution_x = sc.render.resolution_y = 900
    for name, fn in FIVE:
        if only and name not in only:
            continue
        old = bpy.data.objects[name + "1-lvl1"]
        m = fn()
        m.bake()
        me = bpy.data.meshes.new(name)
        m.bm.to_mesh(me)
        me.materials.append(mt)
        new = bpy.data.objects.new(name, me)
        t = lambda d: sum(len(p.vertices) - 2 for p in d.polygons)
        d = new.bound_box
        print("MODEL", name, t(me), t(old.data), [round(c, 2) for c in (*d[0], *d[6])])
        both = []
        for src in (old, new):
            o = src.copy()
            o.location, o.hide_render = (0, 0, 0), True
            sc.collection.objects.link(o)
            both.append(o)
        bpy.context.view_layer.update()
        for view, yaw in (("a", -24), ("b", 38)):
            y, q = math.radians(yaw), math.radians(34)
            right = V((math.cos(y), math.sin(y), 0))
            fwd = V((math.sin(y) * math.cos(q), -math.cos(y) * math.cos(q), math.sin(q)))
            up = fwd.cross(right)
            co = [v.co for o in both for v in o.data.vertices]      # one frame for both, so the sizes compare
            a, c = [v.dot(right) for v in co], [v.dot(up) for v in co]
            cd.ortho_scale = max(max(a) - min(a), max(c) - min(c)) * 1.1
            cam.location = right * ((min(a) + max(a)) / 2) + up * ((min(c) + max(c)) / 2) + fwd * 40
            cam.rotation_euler = (-fwd).to_track_quat('-Z', 'Y').to_euler()
            for o, tag in zip(both, ("old", "new")):
                if view == "b" and tag == "old":
                    continue
                o.hide_render = False
                sc.render.filepath = os.path.join(k.OUT, "five_%s_%s_%s.png" % (name, tag, view))
                bpy.ops.render.render(write_still=True)
                o.hide_render = True


if __name__ == "__main__":
    main()
