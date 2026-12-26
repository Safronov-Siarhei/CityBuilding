"""Mobile-first style concepts (the user, 2026-12-26: «стили под мобильную игру, учитывая оптимизацию»): Hovel, Sawmill and
Tower as ONE mesh + ONE shared texture each (soft_mobile_atlas.py paints the tiles, logs and lines). Renders only.

    blender --background Blender/Buildings-Size1-Models.blend --python Tools/blender/soft_mobile.py -- <out> <atlas dir> ink|soft|flat|cel|old
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT, ATLAS, SKIN = sys.argv[sys.argv.index("--") + 1:][:3]
os.makedirs(OUT, exist_ok=True)
CELLS = ("roof slate blue wall palis door gate window stone plank logend ridge_r ridge_s ridge_b trim gable "
         "leaf sand steel gold dark iron water flower wood corner red slit blade lid violet crimson ridge_v ridge_c plaster castle straw ridge_y rock void lawn ember white pink crystal copper").split()
N = 7
CHUNKY = SKIN == "flat"      # no drawing in the texture: the big tiles and logs are geometry
sc = bpy.context.scene
OLD = {n: bpy.data.objects.get(n + "1-lvl1") for n in ("Hovel", "Sawmill", "Tower", "Tree")}
MAIN = __name__ == "__main__"      # soft_town.py imports the models from here
if MAIN:
    for o in sc.objects:
        o.hide_render = True
V = Vector


class Lean:
    def __init__(self, name):
        self.name, self.bm, self.M = name, bmesh.new(), Matrix()
        self.uv = self.bm.loops.layers.uv.new("UV")

    def vert(self, p):
        return self.bm.verts.new(self.M @ V(p))

    def face(self, pts, cell, uvs, smooth=False, verts=None):
        f = self.bm.faces.new(verts or [self.vert(p) for p in pts])
        i = CELLS.index(cell)
        for l, (u, v) in zip(f.loops, uvs):
            u, v = .012 + .976 * u, .012 + .976 * v
            l[self.uv].uv = ((i % N + u) / N, 1 - (i // N + 1 - v) / N)
        f.smooth = smooth
        return f

    def grid(self, P, nu, nv, cell, smooth=True, loop=False, uv=(0, 0, 1, 1)):
        """P(u, v): v = 0 the cell's top."""
        vs = [[self.vert(P(i / nu, j / nv)) for i in range(nu if loop else nu + 1)] for j in range(nv + 1)]
        for j in range(nv):
            for i in range(nu):
                k = (i + 1) % len(vs[0])
                q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
                self.face(None, cell, [(uv[0] + (uv[2] - uv[0]) * a / nu, 1 - (uv[1] + (uv[3] - uv[1]) * b / nv)) for a, b in q], smooth,
                          [vs[j][i], vs[j + 1][i], vs[j + 1][k], vs[j][k]])

    def box(self, c, h, cell, top=1.0, ch=0.0, cap=None, sides="xXyY", rot=0, band=1.0):
        """Sides + top, never the bottom. ch cuts the top edge (one light line of faces)."""
        c, mx = V(c), Matrix.Rotation(math.radians(rot), 3, 'Z')
        def p(sx, sy, z, inset=0):
            k = top if z > 0 else 1
            return c + mx @ V((sx * (h[0] * k - inset), sy * (h[1] * k - inset), z))
        zt = h[2] - ch
        ring = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        for i, s in enumerate("yXYx"):
            a, b = ring[i], ring[(i + 1) % 4]
            if s in sides:
                self.face([p(*a, -h[2]), p(*b, -h[2]), p(*b, zt), p(*a, zt)], cell, [(0, 0), (1, 0), (1, band), (0, band)])
            if ch:
                self.face([p(*a, zt), p(*b, zt), p(*b, h[2], ch), p(*a, h[2], ch)], cell, [(.3, .6), (.7, .6), (.7, .7), (.3, .7)])
        self.face([p(*r, h[2], ch) for r in ring], cap or cell, [(0, 0), (1, 0), (1, 1), (0, 1)])

    def tube(self, pts, r, cell, sides=6, cap="logend", caps=(1, 1)):
        pts = [V(p) for p in pts]
        rs = r if isinstance(r, (list, tuple)) else [r] * len(pts)
        rings = []
        for i, q in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            x = V((0, 0, 1)).cross(t)
            x = x.normalized() if x.length > .01 else V((1, 0, 0))
            y = t.cross(x)
            rings.append([q + (x * math.cos(a) + y * math.sin(a)) * rs[i] for a in (2 * math.pi * (k + .5) / sides for k in range(sides))])
        vs = [[self.vert(p) for p in ring] for ring in rings]
        for j in range(len(pts) - 1):
            for i in range(sides):
                k = (i + 1) % sides
                L = len(pts) - 1
                self.face(None, cell, [(j / L, i / sides), (j / L, (i + 1) / sides), ((j + 1) / L, (i + 1) / sides), ((j + 1) / L, i / sides)],
                          True, [vs[j][i], vs[j][k], vs[j + 1][k], vs[j + 1][i]])
        for on, ring in zip(caps, (rings[0], rings[-1])):
            if on:
                self.face(ring, cap, [(.5 + .47 * math.cos(2 * math.pi * k / sides), .5 + .47 * math.sin(2 * math.pi * k / sides)) for k in range(sides)])

    def slab(self, pts, plane, depth, cell, n='-y', side='trim'):
        """An outline (s, z) standing out of a wall; its bounding box takes the whole cell."""
        s0, s1 = min(p[0] for p in pts), max(p[0] for p in pts)
        z0, z1 = min(p[1] for p in pts), max(p[1] for p in pts)
        def w(s, z, d):
            return {'-y': V((s, plane - d, z)), '+x': V((plane + d, s, z)), '-x': V((plane - d, -s, z)), '+y': V((-s, plane + d, z))}[n]
        self.face([w(s, z, depth) for s, z in pts], cell, [((s - s0) / (s1 - s0), (z - z0) / (z1 - z0)) for s, z in pts])
        for a, b in zip(pts, pts[1:] + pts[:1]):
            if a[1] == b[1] == z0:
                continue
            self.face([w(*a, depth), w(*a, 0), w(*b, 0), w(*b, depth)], side, [(.45, .45), (.55, .45), (.55, .55), (.45, .55)])

    def ball(self, c, r, cell, sq=.85):
        b = bmesh.new()
        bmesh.ops.create_icosphere(b, subdivisions=2 if r > .14 else 1, radius=r)
        vs = {}
        for f in b.faces:
            if f.calc_center_median().z < -r * .55:
                continue
            q = [vs.get(v.index) or vs.setdefault(v.index, self.vert(V((v.co.x, v.co.y, v.co.z * sq)) + V(c))) for v in f.verts]
            self.face(None, cell, [(.5 + .45 * v.co.x / r, .5 + .45 * v.co.y / r) for v in f.verts], True, q)
        b.free()


def arch(w, h):
    r = w / 2
    return [(-r, 0), (r, 0), (r, h * .66), (r * .72, h * .9), (r * .28, h), (-r * .28, h), (-r * .72, h * .9), (-r, h * .66)]


def at(p, s, z):
    return [(a + s, b + z) for a, b in p]


def g(v):
    return .55 * (1 - v) + .45 * (1 - v) ** 2


def tiles3d(m, P, rows, cols, cell, dark, closed=False):
    """Big flat-coloured tiles, five corners each: the chunky style's roof."""
    for r in range(rows):
        for k in range(cols if closed or r % 2 == 0 else cols + 1):
            off = -.5 if r % 2 else 0
            u0, u1 = (k + off) / cols, (k + off + 1) / cols
            if not closed:
                u0, u1 = max(u0, 0), min(u1, 1)
            v0, v1 = r / rows, (r + 1) / rows + .03
            um, d = (u0 + u1) / 2, .09
            up, lift = V((0, 0, .045)), V((0, 0, .012))
            a, b = P(u0, v0) + lift, P(u1, v0) + lift
            c, e, q = P(u1, v1 - d) + up, P(um, v1) + up, P(u0, v1 - d) + up
            t = [(.45, .45)] * 5
            m.face([a, q, e, c, b], cell, t)
            for s, w in ((q, e), (e, c)):
                m.face([s, s - up * 1.1, w - up * 1.1, w], dark, t[:4])


def roof(m, yc, hl, hs, ze, zr, cell, dark, sag=.06, reps=1, rows=1):
    for side in (-1, 1):
        def P(u, v, side=side):
            x = (2 * u - 1) * (side if side < 0 else -1) * -1
            return V((x * hl * (1 + .05 * (1 - v)), yc + side * hs * v, ze + (zr - ze) * g(v) + sag * x * x))
        # an even u for both slopes, so the normals look out
        Q = P if side < 0 else (lambda u, v, P=P: P(1 - u, v))
        if reps == rows == 1:
            m.grid(Q, 4, 3, dark if CHUNKY else cell)
        else:       # a long roof repeats the tiles instead of stretching them
            for a in range(reps):
                for b in range(rows):
                    m.grid(lambda u, v, Q=Q: Q((a + u) / reps, (b + v) / rows), 2, 2, dark if CHUNKY else cell)
        if CHUNKY:
            tiles3d(m, lambda u, v, Q=Q: Q(.03 + .94 * u, v), 3 + (rows > 1), round(5 * hl / .84), cell, dark)
        m.grid(lambda u, v, Q=Q: Q(u, 1) - V((0, 0, .08 * v)), 4, 1, dark, uv=(.3, .4, .7, .6))
        for u in (0, 1):
            pts = [Q(u, v) + V((0, 0, .012)) for v in (0, .35, .7, 1.04)]
            m.tube(pts, [.062, .06, .06, .055], 'trim', 4, 'trim', (0, 1))
    top = [V((x * hl * 1.09, yc, zr + sag * x * x + .03)) for x in (-1, -.5, 0, .5, 1)]
    m.tube(top, [.085, .078, .075, .078, .085], dark, 6, dark)


def house(m, x0, x1, y0, y1, top):
    yc = (y0 + y1) / 2
    m.box(((x0 + x1) / 2, yc, .07), ((x1 - x0) / 2 + .1, (y1 - y0) / 2 + .1, .07), 'stone', ch=.03, band=.33)
    c, h = ((x0 + x1) / 2, yc, (top + .1) / 2), ((x1 - x0) / 2, (y1 - y0) / 2, (top - .1) / 2)
    m.box(c, h, 'dark' if CHUNKY else 'wall')
    if CHUNKY:      # three fat logs a side, five-sided
        r = (top - .12) / 6
        for i in range(3):
            z = .14 + r + i * 2 * r
            for y in (y0, y1):
                m.tube([(x0 - .13, y, z), (x1 + .13, y, z)], r * 1.04, 'wood', 6)
            for x in (x0, x1):
                m.tube([(x, y0 - .02, z), (x, y1 + .02, z)], r * 1.02, 'wood', 6, caps=(0, 0))
    else:
        for x in (x0, x1):
            for y in (y0, y1):
                m.box((x, y, (top - .06) / 2), (.1, .1, (top - .26) / 2), 'corner')      # stops under the eave


def gables(m, yc, hw, x, z0, zr, hs, ze, cell='gable'):
    for s, n in ((1, '+x'), (-1, '-x')):
        pts = [(-hw, z0), (hw, z0)] + [(hw * k, ze + (zr - ze) * g(abs(k) * hw / hs) - .05) for k in (1, .5, 0, -.5, -1)]
        m.slab([(p + yc * s, z) for p, z in pts], s * x, .03, cell, n)


def door(m, s, z, y, w, h, cell='door'):
    m.slab(at(arch(w, h), s, z), y, .06, cell)
    if CHUNKY and cell == 'door':
        m.ball((s + w * .24, y - .07, z + h * .42), .03, 'gold', 1)


def window(m, s, z, y, flowers=True):
    m.slab(at(arch(.36, .42), s, z), y, .06, 'window')
    if flowers:
        m.box((s, y - .1, z - .05), (.2, .06, .045), 'dark')
        m.box((s, y - .1, z + .04), (.19, .055, .05), 'flower')


def log(m, c, axis, half, r):
    d = V((half, 0, 0) if axis == 'x' else (0, half, 0))
    m.tube([V(c) - d, V(c) + d], r, 'wood', 7)


def barrel(m, x, y):
    m.tube([(x, y, 0), (x, y, .13), (x, y, .27)], [.1, .13, .105], 'palis', 8, 'lid', (0, 1))


def hovel():
    m = Lean("Hovel")
    x0, x1, y0, y1, top = -.66, .66, -.36, .64, .98
    yc = (y0 + y1) / 2
    house(m, x0, x1, y0, y1, top)
    roof(m, yc, .84, .62, top - .1, top + .68, 'roof', 'ridge_r')
    gables(m, yc, .48, x1 - .02, top - .06, top + .68, .62, top - .1)
    f = y0 - (.13 if CHUNKY else 0)
    door(m, -.26, .1, f, .48, .7)
    window(m, .3, .38, f)
    m.box((-.27, f - .2, .05), (.26, .13, .05), 'stone', ch=.025, band=.33)
    m.box((.42, .42, top + .5), (.14, .14, .3), 'stone')
    m.box((.42, .42, top + .84), (.18, .18, .06), 'stone', ch=.03, cap='iron', band=.33)
    barrel(m, .82, -.62)
    m.ball((.82, -.28, .1), .16, 'leaf')
    for x, z in ((-.84, .08), (-.68, .08), (-.76, .21)):
        log(m, (x, -.7, z), 'y', .19, .078)
    return m


def sawmill():
    m = Lean("Sawmill")
    m.face([V((.92 * math.cos(a), -.36 + .6 * math.sin(a), .012)) for a in (2 * math.pi * i / 14 for i in range(14))], 'sand', [(.45, .45)] * 14)
    x0, x1, y0, y1, top = -.68, .68, .2, .76, .96
    yc = (y0 + y1) / 2
    house(m, x0, x1, y0, y1, top)
    roof(m, yc, .86, .4, top - .08, top + .5, 'slate', 'ridge_s')
    gables(m, yc, .25, x1 - .02, top - .04, top + .5, .4, top - .08)
    f = y0 - (.13 if CHUNKY else 0)
    door(m, -.24, .1, f, .62, .72, 'gate')
    window(m, .34, .42, f, False)
    by = -.26
    m.box((-.02, by, .25), (.58, .16, .05), 'plank', ch=.02)
    for x in (-.44, .4):
        m.box((x, by, .1), (.06, .13, .1), 'dark')
    log(m, (-.28, by, .41), 'x', .36, .12)
    n, R = 22, .28
    ring = [(math.cos(2 * math.pi * i / n) * R * (1 if i % 2 else .84), math.sin(2 * math.pi * i / n) * R * (1 if i % 2 else .84)) for i in range(n)]
    for y, d in ((by - .02, 1), (by + .02, -1)):
        q = ring[::d]
        m.face([V((.24 + x, y, .42 + z)) for x, z in q], 'blade', [(.5 + x * 1.8, .5 + z * 1.8) for x, z in q])
    for x, z in ((-.84, .1), (-.63, .1), (-.735, .28)):
        log(m, (x, -.7, z), 'y', .25, .103)
    m.box((.66, -.68, .1), (.23, .27, .1), 'plank', ch=.02)
    m.tube([(.03, -.78, 0), (.03, -.78, .17)], [.14, .11], 'dark', 7, 'logend', (0, 1))
    m.tube([(.03, -.78, .16), (.18, -.8, .4)], .022, 'wood', 4, 'wood')
    m.box((.05, -.78, .21), (.08, .025, .05), 'steel')
    m.ball((.86, .02, .06), .12, 'leaf')
    return m


def tower():
    m = Lean("Tower")
    h = 1.32
    m.box((0, 0, .07), (.49, .49, .07), 'stone', ch=.03, band=.33)
    m.box((0, 0, h / 2), (.43, .43, h / 2), 'dark' if CHUNKY else 'palis', top=.94)
    if CHUNKY:
        for i in range(4):
            s = -.32 + i * .2133
            for p, q in ((s, -.36), (s, .36)) + (((-.36, s), (.36, s)) if 0 < i < 3 else ()):
                m.tube([(p * 1.02, q * 1.02, .1), (p * .95, q * .95, h)], .115, 'wood', 6, caps=(0, 0))
    for z, w in ((.8, .468), (1.24, .458)):
        m.box((0, 0, z), (w, w, .045), 'dark')
    f = -.44 if not CHUNKY else -.455
    door(m, 0, .1, f, .42, .62)
    for n in ('-y', '-x', '+x'):
        m.slab(at(arch(.2, .26), 0, .92), -f * (1 if n == '+x' else -1), .04, 'slit', n)
    p = 1.38
    m.box((0, 0, p), (.5, .5, .06), 'plank', ch=.03, band=.25)
    for x in (-.35, .35):
        for y in (-.35, .35):
            m.box((x, y, p + .3), (.05, .05, .25), 'dark')
    for s in (-1, 1):
        m.box((0, .36 * s, p + .25), (.36, .03, .05), 'wood')
        m.box((.36 * s, 0, p + .25), (.03, .36, .05), 'wood')
    z0, rise = p + .54, .72

    def P(u, v):
        a = 2 * math.pi * (u + .125 / 2 * 0)
        c, s = math.cos(a), math.sin(a)
        k = (abs(c) ** 5 + abs(s) ** 5) ** -.2
        r = .5 * (1 + (k - 1) * v) * v
        return V((r * c, r * s, z0 + rise * g(v) + .1 * (k - 1) * v))
    # the texture goes round the hat twice
    for half in (0, 1):
        m.grid(lambda u, v: P((u + half) / 2, .04 + .96 * v), 8, 3, 'ridge_b' if CHUNKY else 'blue')
    if CHUNKY:
        tiles3d(m, lambda u, v: P(u, .05 + .95 * min(v, 1)), 3, 10, 'blue', 'ridge_b', True)
    m.grid(lambda u, v: P(u, 1) - V((0, 0, .08 * v)), 16, 1, 'ridge_b', loop=True, uv=(.3, .4, .7, .6))
    tip = z0 + rise
    m.ball((0, 0, tip), .075, 'gold', 1)
    m.box((0, 0, tip + .2), (.014, .014, .17), 'dark')
    m.face([V((.01, 0, tip + .36)), V((.01, 0, tip + .16)), V((.32, 0, tip + .26))], 'red', [(.45, .45)] * 3)
    m.face([V((.32, .001, tip + .26)), V((.01, .001, tip + .16)), V((.01, .001, tip + .36))], 'red', [(.45, .45)] * 3)
    return m


def tree():
    m = Lean("Tree")
    m.tube([(0, 0, 0), (0, 0, .5)], [.11, .08], 'dark', 6, caps=(0, 0))
    m.ball((0, 0, .85), .42, 'leaf', .95)
    m.ball((.26, -.12, .62), .24, 'leaf')
    return m


def material():
    m = bpy.data.materials.new("Mobile")
    m.use_nodes = True
    nt = m.node_tree
    Nn, L = nt.nodes.new, nt.links.new
    p, out = nt.nodes["Principled BSDF"], nt.nodes["Material Output"]
    p.inputs["Roughness"].default_value, p.inputs["Specular IOR Level"].default_value = .8, .15
    tex = Nn("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(ATLAS, "atlas_%s.png" % SKIN))
    geo, sep, rmp, mul = Nn("ShaderNodeNewGeometry"), Nn("ShaderNodeSeparateXYZ"), Nn("ShaderNodeMapRange"), Nn("ShaderNodeMix")
    mul.data_type, mul.blend_type = 'RGBA', 'MULTIPLY'
    L(geo.outputs["Position"], sep.inputs[0]); L(sep.outputs["Z"], rmp.inputs["Value"])
    rmp.inputs["From Max"].default_value = .5
    rmp.inputs["To Min"].default_value, rmp.inputs["To Max"].default_value = 1, 0      # the foot, cooler and darker
    L(rmp.outputs[0], mul.inputs["Factor"])
    L(tex.outputs[0], mul.inputs["A"])
    mul.inputs["B"].default_value = (.62, .55, .74, 1)
    col = mul.outputs["Result"]
    if SKIN == "cel":
        d, s2r, step, mix, em = Nn("ShaderNodeBsdfDiffuse"), Nn("ShaderNodeShaderToRGB"), Nn("ShaderNodeValToRGB"), Nn("ShaderNodeMix"), Nn("ShaderNodeEmission")
        step.color_ramp.elements[0].position, step.color_ramp.elements[1].position = .5, .54
        mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'
        mix.inputs["Factor"].default_value = 1
        step.color_ramp.elements[0].color, step.color_ramp.elements[1].color = (.5, .42, .68, 1), (1.0, .98, .93, 1)
        L(d.outputs[0], s2r.inputs[0]); L(s2r.outputs[0], step.inputs[0])
        L(col, mix.inputs["A"]); L(step.outputs[0], mix.inputs["B"])
        L(mix.outputs["Result"], em.inputs[0]); L(em.outputs[0], out.inputs[0])
        return m
    L(col, p.inputs["Base Color"]); L(col, p.inputs["Emission Color"])
    lw, k = Nn("ShaderNodeLayerWeight"), Nn("ShaderNodeMath")
    k.operation = 'MULTIPLY_ADD'
    k.inputs[1].default_value, k.inputs[2].default_value = .14, .03
    L(lw.outputs["Facing"], k.inputs[0]); L(k.outputs[0], p.inputs["Emission Strength"])
    return m


def main():
    models = {}
    placed = []
    if SKIN == "old":
        models = {k: v for k, v in OLD.items() if v}
    else:
        mt = material()
        for fn in (hovel, sawmill, tower, tree):
            b = fn()
            me = bpy.data.meshes.new(b.name)
            b.bm.to_mesh(me)
            me.materials.append(mt)
            ob = bpy.data.objects.new(b.name, me)
            models[b.name] = ob
            old = OLD.get(b.name)
            print("MODEL", b.name, "tris=%d" % sum(len(p.vertices) - 2 for p in me.polygons),
                  "old=%s" % (sum(len(p.vertices) - 2 for p in old.data.polygons) if old else "-"))



    def put(name, x, y, rot=0, k=1):
        if name not in models:
            return
        o = models[name].copy()
        o.location, o.rotation_euler, o.scale, o.hide_render = (x, y, 0), (0, 0, math.radians(rot)), (k, k, k), False
        sc.collection.objects.link(o)
        placed.append(o)


    def clear():
        for o in placed:
            bpy.data.objects.remove(o)
        placed.clear()


    bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, -.002))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]
    gb.inputs["Roughness"].default_value, gb.inputs["Specular IOR Level"].default_value = 1, 0
    old = SKIN == "old"
    gb.inputs["Base Color"].default_value = (.42, .62, .16, 1) if old else (.28, .62, .1, 1) if SKIN != "cel" else (.32, .55, .13, 1)
    ground.data.materials.append(gm)
    sd = bpy.data.lights.new("Sun", 'SUN')
    sd.energy, sd.angle, sd.color = (2.4, .02, (1, .957, .839)) if old else (2.9, math.radians(6), (1, .93, .8))
    sun = bpy.data.objects.new("Sun", sd)
    sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
    world = sc.world or bpy.data.worlds.new("W")
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value, bg.inputs[1].default_value = ((.55, .72, .95, 1), .4) if old else ((.62, .66, 1, 1), .62)
    sc.render.engine = 'BLENDER_EEVEE'
    sc.view_settings.view_transform, sc.view_settings.look = 'Standard', 'None'
    sc.eevee.taa_render_samples = 24
    cd = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam


    def shoot(look, dist, pitch, yaw, w, h, file, fov=None):
        if fov:
            cd.sensor_fit, cd.angle = 'VERTICAL', math.radians(fov)
        else:
            cd.sensor_fit, cd.lens = 'AUTO', 50
        sc.render.resolution_x, sc.render.resolution_y = w, h
        p, y, look = math.radians(pitch), math.radians(yaw), V(look)
        cam.location = look + V((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * dist
        cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(OUT, "%s_%s.png" % (SKIN, file))
        bpy.ops.render.render(write_still=True)


    put("Hovel", -2.1, 0), put("Sawmill", .15, 0), put("Tower", 2.1, 0)
    shoot((0, .1, .95), 11.9, 40, -14, 1920, 900, "row")
    clear()
    # the game's camera: 50 degrees down, FOV 60, 10 m (its zoom runs 5-25) -- a small town in a phone's frame
    for x, y, r in ((-6.2, 1.5, 0), (-3.7, 1.7, 0), (-1.2, 1.5, 0), (-6.4, -1.8, 0), (-3.8, -1.9, 0), (3.9, -1.9, 0), (6.4, -1.7, 0), (1.3, 5, 0), (-1.4, 5.1, 0)):
        put("Hovel", x, y, r)
    for x, y in ((3.6, 1.6), (6.3, 1.9), (4.3, 5.1)):
        put("Sawmill", x, y)
    for x, y in ((1.2, 1.4), (-8.6, 3.6), (8.7, -.2), (-.9, -2.2), (1.2, -2.2)):
        put("Tower", x, y)
    for i, (x, y) in enumerate(((-8.4, .2), (-9, -1.6), (-5, 4.6), (-6.2, 5.3), (-3.6, 5.4), (8.4, 3.2), (9.2, 4), (7, 5.2), (-6.8, -4.4), (-5.4, -4.9), (6.4, -4.4), (7.6, -3.9), (2.8, -4.6), (-2.6, -4.6))):
        put("Tree", x, y, i * 47, .9 + .12 * (i % 3))
    shoot((0, .9, 0), 10.2, 50, 0, 1920, 900, "town", 60)


if MAIN:
    main()
