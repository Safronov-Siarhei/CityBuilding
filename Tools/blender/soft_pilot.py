"""PILOT of the soft cartoon style (the user, 2026-12-26: «мягкий, мультяшный, сочный»): the Hovel, the
Sawmill and the Tower rebuilt with puffy curved roofs, fat logs, rounded edges, oversized doors.
Renders only -- never saves a .blend, touches nothing in the game.

    blender --background Blender/Buildings-Size1-Models.blend --python Tools/blender/soft_pilot.py -- <out_dir> [new|old|all] [soft|1..8]

Styles (the user, 2026-12-26: «меньше скруглений и добавить чёрные линии обводки»): soft = the first pilot;
1 = the same shapes + a thin dark outline; 2 = hewn beams, chamfers, straighter roofs + a black outline;
3 = the shapes of 2, a thick black outline and two-tone cel shading. The outline is an inverted hull.
Round 3 («хочу больше выбора»): 4 = toy plastic, 5 = hand-painted tale (bright worn edges, brush tone),
6 = crooked fairy tale (leaning, top-heavy), 7 = pastel, 8 = clean minimalism (plain walls and roofs).
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
OUT, WHAT = argv[0], (argv[1] if len(argv) > 1 else "all")
STYLE = argv[2] if len(argv) > 2 else "soft"
HEWN = STYLE in "2358"
TOY, PAINT, CROOKED, PASTEL, PLAIN = (STYLE == k for k in "45678")
CEL = STYLE == "3"
LINE = {"soft": 0, "1": .011, "2": .014, "3": .021, "6": .009}.get(STYLE, 0)
os.makedirs(OUT, exist_ok=True)
OLD = {n: bpy.data.objects.get(n + "1-lvl1") for n in ("Hovel", "Sawmill", "Tower")}
sc = bpy.context.scene
for ob in sc.objects:
    ob.hide_render = True

COL = dict(
    log="D98F4E", log2="CC7F42", log3="E3A05F", logend="F3CC8E", dark="8A4F33", dark2="75412C",
    roof="F2683C", roof2="E9582F", roof3="F97F4F", roofd="C2432B",
    slate="7F93AE", slate2="7286A2", slate3="8FA3BD", slated="51627F",
    blue="3F86F0", blue2="3576DF", blue3="5A9BFA", blued="2A56B8",
    stone="CFC6D2", stone2="B9AFC2", cream="FFE9BF", door="A6552F", glass="FFD766", gold="FFC63D",
    steel="E4ECF5", iron="6B6A86", leaf="5CBF4A", leaf2="7BD45A", leaf3="47A846", sand="F3D58C",
    sand2="E9C574", red="F0524F", pink="FF9EB5", white="FFFFFF", water="5CCBF2", line="140D14", line1="4A2A22", grass="8FD456")

COL.update({
    "4": dict(log="FFB03B", log2="FF9F2E", log3="FFC057", logend="FFE7A6", dark="C2571F", dark2="8E3B1A", door="E0531F",
              roof="FF4B4B", roof2="F53C44", roof3="FF6A5E", roofd="C9213A", slate="37C3C9", slate2="29B2BD", slate3="5AD6D6",
              slated="16838F", blue="3D7BFF", blue2="2F69F2", blue3="5C95FF", blued="2347B5", stone="D9D6EE", stone2="BFBBE0",
              cream="FFF6E0", leaf="3ECF5A", leaf2="66E36B", leaf3="2FB64F", grass="84DB5B"),
    "5": dict(log="B5713A", log2="9F5F30", log3="C98547", logend="E2AE6C", dark="6B3B24", dark2="4A2618", door="7F3F22",
              roof="D9502B", roof2="BF3F25", roof3="EC6F3A", roofd="8E2A20", slate="5F7C95", slate2="4F6A85", slate3="7A98AC",
              slated="34475F", blue="3A6FCB", blue2="2D5AB2", blue3="5489DE", blued="1F3C80", stone="A8A7B5", stone2="8C8BA0",
              cream="E8CF9C", glass="FFC94A", leaf="4C9A3A", leaf2="6CB547", leaf3="3B7F35", sand="D9B06C", grass="7DBB4B"),
    "6": dict(log="A8705A", log2="96604F", log3="BC8468", logend="EBC39B", dark="5E3A4C", dark2="462A3C", door="8C3F4E",
              roof="8B5BD6", roof2="7A4AC6", roof3="A274E6", roofd="54309A", slate="3FAE9C", slate2="339C8C", slate3="5CC4AF",
              slated="1F6E68", blue="3F74DE", blue2="3263CB", blue3="5D8FF0", blued="27459A", stone="B9AED0", stone2="9F94BC",
              cream="FFE2B0", glass="FFDC5E", grass="86CF62"),
    "7": dict(log="EBC49C", log2="E2B78E", log3="F3D2AF", logend="FFF0D6", dark="BC8F78", dark2="9C7468", door="D99A84",
              roof="FF9E8F", roof2="F88F84", roof3="FFB5A4", roofd="DE7470", slate="A9C6DE", slate2="9BB9D4", slate3="BCD5E8",
              slated="7D9CBC", blue="8DB4F5", blue2="7FA6EC", blue3="A6C6FB", blued="6285CC", stone="E2DCEB", stone2="D2CAE0",
              cream="FFFAEE", glass="FFEDB0", leaf="93D3A2", leaf2="AFE2B4", leaf3="7DC394", sand="F8E6C2", sand2="F0D9AC",
              red="FF9A9E", steel="F2F6FB", iron="A5A4BC", water="A4DFF5", gold="FFDD8C", grass="B7E3A0"),
    "8": dict(wall="FFE8C4", log="D08A50", log2="C07A44", log3="DD9C62", logend="F6C98A", dark="A8623C", dark2="7A4530", door="C46A3A",
              roof="FF6B4A", roofd="E04E36", slate="7C97BA", slated="5C7598", blue="4A8DF8", blued="2F68CE",
              stone="C9C5D8", stone2="C9C5D8", cream="FFFFFF", grass="96DB62"),
}.get(STYLE, {}))


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)


def mat(name, height=1.6):
    """Flat colour, darker and cooler at the foot, a light rim -- all of it cheap in the game's shader."""
    key = "Soft_%s" % name
    m = bpy.data.materials.get(key)
    if m:
        return m
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes["Principled BSDF"]
    p.inputs["Roughness"].default_value = 0.35 if name in ("steel", "gold", "water") else 0.75
    p.inputs["Specular IOR Level"].default_value = 0.25
    N, L = nt.nodes.new, nt.links.new
    geo, sep, ramp, mul = N("ShaderNodeNewGeometry"), N("ShaderNodeSeparateXYZ"), N("ShaderNodeMapRange"), N("ShaderNodeMix")
    L(geo.outputs["Position"], sep.inputs[0])
    L(sep.outputs["Z"], ramp.inputs["Value"])
    ramp.inputs["From Max"].default_value = 0.55
    ramp.interpolation_type = 'SMOOTHSTEP'
    mul.data_type = 'RGBA'
    c = lin(COL[name.replace("_hi", "")])
    if name.endswith("_hi"):      # a painted highlight along the worn edge
        c = tuple(min(1, x * 1.35 + .09) for x in c[:3]) + (1,)
    mul.inputs["A"].default_value = (c[0] * .62, c[1] * .55, c[2] * .72, 1)
    mul.inputs["B"].default_value = c
    L(ramp.outputs["Result"], mul.inputs["Factor"])
    L(mul.outputs["Result"], p.inputs["Base Color"])
    if TOY:
        p.inputs["Roughness"].default_value, p.inputs["Specular IOR Level"].default_value = .22, .6
    if PLAIN:
        ramp.inputs["From Max"].default_value = 1.7 if name in ("roof", "slate") else 2.6 if name == "blue" else .8
        mul.inputs["A"].default_value = (c[0] * .72, c[1] * .55, c[2] * .66, 1)
    if PASTEL:
        mul.inputs["A"].default_value = (c[0] * .84, c[1] * .76, c[2] * .9, 1)
    if PAINT and name not in ("glass", "gold"):      # broad brush tone, warm lights and cool darks
        tc, mp, nz, cr, mx = (N("ShaderNodeTexCoord"), N("ShaderNodeMapping"), N("ShaderNodeTexNoise"),
                              N("ShaderNodeMapRange"), N("ShaderNodeMix"))
        mp.inputs["Scale"].default_value = (1, 1, .55)
        nz.inputs["Scale"].default_value, nz.inputs["Detail"].default_value = 5, 2
        nz.inputs["Distortion"].default_value = .3
        cr.inputs["From Min"].default_value, cr.inputs["From Max"].default_value = .36, .66
        mx.data_type = 'RGBA'
        mx.inputs["A"].default_value = (c[0] * .72, c[1] * .68, c[2] * .84, 1)
        mx.inputs["B"].default_value = (min(1, c[0] * 1.22), min(1, c[1] * 1.16), c[2] * 1.02, 1)
        L(tc.outputs["Object"], mp.inputs[0]); L(mp.outputs[0], nz.inputs["Vector"])
        L(nz.outputs[0], cr.inputs["Value"]); L(cr.outputs[0], mx.inputs["Factor"])
        L(mx.outputs["Result"], mul.inputs["B"])
    lw, pw = N("ShaderNodeLayerWeight"), N("ShaderNodeMath")
    pw.operation = 'MULTIPLY_ADD'
    lw.inputs["Blend"].default_value = 0.25
    pw.inputs[1].default_value, pw.inputs[2].default_value = 0.16, 0.0
    if name == "glass":
        pw.inputs[2].default_value = 0.55
    L(lw.outputs["Facing"], pw.inputs[0])
    L(mul.outputs["Result"], p.inputs["Emission Color"])
    L(pw.outputs[0], p.inputs["Emission Strength"])
    if CEL:      # light or shade, nothing between; the shade is the colour itself, cooler
        d, rgb, step, mix, em = (N("ShaderNodeBsdfDiffuse"), N("ShaderNodeShaderToRGB"), N("ShaderNodeValToRGB"),
                                 N("ShaderNodeMix"), N("ShaderNodeEmission"))
        step.color_ramp.interpolation = 'CONSTANT'
        step.color_ramp.elements[1].position = .52
        mix.data_type = 'RGBA'
        mix.inputs["A"].default_value = (c[0] * .5, c[1] * .44, c[2] * .66, 1)
        mix.inputs["B"].default_value = tuple(min(1, x * 1.06) for x in c[:3]) + (1,)
        L(d.outputs[0], rgb.inputs[0]); L(rgb.outputs[0], step.inputs[0])
        L(step.outputs[0], mix.inputs["Factor"]); L(mix.outputs["Result"], em.inputs[0])
        L(em.outputs[0], nt.nodes["Material Output"].inputs[0])
    return m


def line_mat():
    m = bpy.data.materials.get("SoftLine")
    if not m:
        m = bpy.data.materials.new("SoftLine")
        m.use_nodes = True
        nt = m.node_tree
        e = nt.nodes.new("ShaderNodeEmission")
        e.inputs[0].default_value = lin(COL["line1" if STYLE == "1" else "line"])
        nt.links.new(e.outputs[0], nt.nodes["Material Output"].inputs[0])
        m.use_backface_culling = True
    return m


class Model:
    def __init__(self, name):
        self.name, self.parts, self.rnd = name, [], random.Random(name)

    def add(self, bm, colors, smooth=True, matrix=None, line=True):
        if matrix is not None:
            bm.transform(matrix)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if LINE and line:
            hull = bm.copy()
            hull.normal_update()
            for v, n in [(v, v.normal.copy()) for v in hull.verts]:
                # a sharp corner's averaged normal is pushed further, so the line keeps its width round it
                k = min((abs(n.dot(f.normal)) for f in v.link_faces), default=1)
                v.co += n * LINE / max(k, .55)
            bmesh.ops.reverse_faces(hull, faces=hull.faces)
            hm = bpy.data.meshes.new(self.name + "_line")
            for f in hull.faces:
                f.material_index = 0
            hull.to_mesh(hm)
            hull.free()
            hm.materials.append(line_mat())
            ho = bpy.data.objects.new(self.name + "_line", hm)
            ho.visible_shadow = False
            sc.collection.objects.link(ho)
            self.parts.append(ho)
        me = bpy.data.meshes.new(self.name)
        for f in bm.faces:
            f.smooth = smooth
        bm.to_mesh(me)
        bm.free()
        for c in ([colors] if isinstance(colors, str) else colors):
            me.materials.append(mat(c))
        ob = bpy.data.objects.new(self.name, me)
        sc.collection.objects.link(ob)
        self.parts.append(ob)
        return ob

    def rbox(self, c, half, color, r=0.04, top=1.0, seg=2, rot=None):
        """A box with fat rounded edges; `top` scales its upper face."""
        if HEWN:
            r, seg = r * (.62 if PAINT else .42), 1
        if TOY:
            r, seg = r * 1.5, 3
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=2)
        for v in bm.verts:
            k = top if v.co.z > 0 else 1.0
            v.co = Vector((v.co.x * half[0] * k, v.co.y * half[1] * k, v.co.z * half[2]))
        ev = bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(r, min(half) * .95), segments=seg, profile=.5, affect='EDGES')
        if PAINT:
            for f in ev['faces']:
                f.material_index = 1
            color = [color, color + "_hi"]
        mx = Matrix.Translation(c)
        if rot:
            mx = mx @ Matrix.Rotation(math.radians(rot[1]), 4, rot[0])
        return self.add(bm, color, smooth=not HEWN, matrix=mx)

    def lathe(self, prof, color, sides=10, at=(0, 0, 0), axis='z', caps=None):
        """prof = [(r, h)...]; caps = colour of the two end faces."""
        bm = bmesh.new()
        rings = [[bm.verts.new((r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides), h))
                  for i in range(sides)] for r, h in prof]
        for a, b in zip(rings, rings[1:]):
            for i in range(sides):
                bm.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i]))
        for ring in (rings[0], rings[-1]):
            f = bm.faces.new(ring)
            f.material_index = 1 if caps else 0
        turn = {'z': Matrix(), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(-math.pi / 2, 4, 'X')}[axis]
        return self.add(bm, [color, caps] if caps else color, matrix=Matrix.Translation(at) @ turn)

    def log(self, at, axis, half, r, color, sides=9):
        if HEWN:      # a squared beam, its sawn end pale
            h = {'x': (half, r * .86, r * .86), 'y': (r * .86, half, r * .86)}[axis]
            self.rbox(at, h, color, r * .7)
            for k in (-1, 1):
                c = Vector(at) + Vector((half * k, 0, 0) if axis == 'x' else (0, half * k, 0))
                e = (.006, r * .58, r * .58) if axis == 'x' else (r * .58, .006, r * .58)
                self.rbox(c, e, 'logend', .004)
            return
        e = r * .35
        self.lathe([(r * .72, -half), (r, -half + e), (r, half - e), (r * .72, half)], color, sides, at, axis,
                   caps='logend')

    def tube(self, pts, r, color, sides=7):
        bm = bmesh.new()
        pts = [Vector(p) for p in pts]
        rings = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            q = t.to_track_quat('Z', 'Y')
            rr = r[i] if isinstance(r, (list, tuple)) else r
            rings.append([bm.verts.new(p + q @ Vector((rr * math.cos(a), rr * math.sin(a), 0)))
                          for a in (2 * math.pi * k / sides for k in range(sides))])
        for a, b in zip(rings, rings[1:]):
            for i in range(sides):
                bm.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i]))
        for ring in (rings[0], rings[-1]):
            bm.faces.new(ring)
        return self.add(bm, color)

    def blob(self, at, r, color, squash=.85, sub=2):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        return self.add(bm, color, matrix=Matrix.Translation(at) @ Matrix.Diagonal((1, 1, squash, 1)))

    def slab(self, pts, plane, depth, color, normal='-y', r=0.015):
        """A flat outline (s, z) standing out of a wall by `depth`, its edge rounded."""
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new((s, 0, z)) for s, z in pts])
        top = bmesh.ops.extrude_face_region(bm, geom=[f])['geom']
        r = r * .6 if HEWN else r
        moved = [v for v in top if isinstance(v, bmesh.types.BMVert)]
        bmesh.ops.translate(bm, verts=moved, vec=(0, -depth, 0))
        ed = [e for e in bm.edges if e.verts[0] in moved and e.verts[1] in moved]
        ev = bmesh.ops.bevel(bm, geom=ed, offset=r, segments=1 if PAINT else 2, profile=.5, affect='EDGES')
        if PAINT and r > .004:
            for f in ev['faces']:
                f.material_index = 1
            color = [color, color + "_hi"]
        turn = {'-y': 0, '+x': 90, '+y': 180, '-x': -90}[normal]
        c = {'-y': (0, plane, 0), '+y': (0, plane, 0), '+x': (plane, 0, 0), '-x': (plane, 0, 0)}[normal]
        return self.add(bm, color, smooth=not HEWN, line=r > (.0036 if HEWN else .006),
                        matrix=Matrix.Translation(c) @ Matrix.Rotation(math.radians(turn), 4, 'Z'))

    def shingles(self, P, rows, tiles, colors, t=.04, closed=False, dip=.3):
        """Rows of fat scalloped tiles over the surface P(u 0..1, v 0..1); v runs down the roof."""
        bm = bmesh.new()
        k = 4
        if PLAIN:      # one clean surface, the colour runs from the ridge to the eave
            n = 24 if closed else 8
            grid = [[bm.verts.new(P(i / n, j / 6) + Vector((0, 0, .035))) for i in range(n if closed else n + 1)] for j in range(7)]
            for a, b in zip(grid, grid[1:]):
                for i in range(n):
                    j = (i + 1) % len(a)
                    bm.faces.new((a[i], a[j], b[j], b[i]))
            return self.add(bm, colors[0])
        if TOY:
            t, tiles, rows = t * 1.5, max(5, int(tiles * .75)), max(3, rows - 1)

        def lift(u, v, h):
            e = 1e-3
            a, b = P(u + e, v) - P(u - e, v), P(u, v + e) - P(u, v - e)
            n = a.cross(b).normalized()
            if n.z < 0:
                n = -n
            return P(u, v) + n * h

        for row in range(rows):
            shift = .5 if row % 2 else 0.0
            v0, v1 = row / rows, (row + 1) / rows
            cols = tiles * k
            line = []
            for c in range(cols + 1):
                u = c / cols
                ph = (u * tiles + shift) % 1.0
                round_ = math.sqrt(max(0, 1 - (2 * ph - 1) ** 2))
                low = v1 + (round_ - 1) * dip / rows + .12 / rows
                puff = t * (.55 + .45 * round_)
                line.append([bm.verts.new(lift(u, v0, t * .25)), bm.verts.new(lift(u, low - .08 / rows, puff)),
                             bm.verts.new(lift(u, low, puff * .1 - .01))])
            for c in range(cols):
                a, b = line[c], line[c + 1]
                tone = random.Random(row * 101 + int(c / k + shift) % (tiles if closed else 99)).choice((0, 0, 1, 2))
                for j in range(2):
                    f = bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
                    f.material_index = tone
        return self.add(bm, colors)


def g(v):
    """The roof's fall: steep at the ridge, swooping out at the eave."""
    return .8 * (1 - v) + .2 * (1 - v) ** 2 if HEWN else .42 * (1 - v) + .58 * (1 - v) ** 2


def swoop_roof(m, yc, hl, hs, ze, zr, tones, dark, rows=5, tiles=7, board='cream', sag=.09):
    sag = sag * .35 if HEWN else sag

    def surf(side):
        def P(u, v):
            x = (2 * u - 1)
            return Vector((x * hl * (1 + .07 * (1 - v)), yc + side * hs * v, ze + (zr - ze) * g(v) + sag * x * x * (1 - .55 * v)))
        return P

    for side in (-1, 1):
        P = surf(side)
        bm = bmesh.new()      # the solid under the tiles
        nu, nv = 6, 6
        up = [[bm.verts.new(P(i / nu, j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]
        dn = [[bm.verts.new(P(i / nu, j / nv) - Vector((0, 0, .085))) for j in range(nv + 1)] for i in range(nu + 1)]
        for i in range(nu):
            for j in range(nv):
                bm.faces.new((up[i][j], up[i + 1][j], up[i + 1][j + 1], up[i][j + 1]))
                bm.faces.new((dn[i][j], dn[i + 1][j], dn[i + 1][j + 1], dn[i][j + 1]))
            bm.faces.new((up[i][nv], up[i + 1][nv], dn[i + 1][nv], dn[i][nv]))
        m.add(bm, dark)
        m.shingles(lambda u, v, P=P: P(.025 + .95 * u, v), rows, tiles, tones, t=.055)
        for u in (0, 1):      # fat barge boards, curling up at the eave
            pts = [P(u, v) + Vector((0, 0, .0)) for v in (0, .2, .4, .6, .8, 1.0, 1.06)]
            m.tube(pts, [.066, .066, .064, .062, .062, .066, .04], board)
    ridge = [surf(1)(u, 0) + Vector((0, 0, .045)) for u in (-.03, .0, .2, .4, .6, .8, 1.0, 1.03)]
    m.tube(ridge, [.05, .085, .078, .075, .075, .078, .085, .05], dark, sides=9)
    return surf


def arch(w, h, n=8):
    r = w / 2
    if HEWN:      # a door with its upper corners cut
        c = w * .24
        return [(-r, 0), (r, 0), (r, h - c), (r - c, h), (-r + c, h), (-r, h - c)]
    pts = [(-r, 0), (r, 0)]
    for i in range(n + 1):
        a = math.pi * i / n
        pts.append((r * math.cos(a), h - r + r * math.sin(a)))
    return pts


def at(pts, s, z, k=1.0):
    return [(s + p * k, z + q * k) for p, q in pts]


def door(m, s, z, plane, w=.36, h=.6, n='-y'):
    m.slab(at(arch(w + .13, h + .065), s, z), plane, .055, 'cream', n, .025)
    m.slab(at(arch(w, h), s, z), plane, .085, 'door', n, .02)
    for o in (-.06, .06):
        zz = z + h - .1
        m.slab([(s + o - .008, z + .02), (s + o + .008, z + .02), (s + o + .008, zz), (s + o - .008, zz)], plane, .092, 'dark2', n, .003)
    if n == '-y':
        m.blob((s + w * .3, plane - .1, z + h * .45), .032, 'gold', 1, 1)


def window(m, s, z, plane, w=.24, h=.3, n='-y', box=True):
    m.slab(at(arch(w + .11, h + .1), s, z - .045), plane, .06, 'cream', n, .025)
    m.slab(at(arch(w, h), s, z), plane, .068, 'glass', n, .008)
    b = .014
    m.slab([(s - b, z), (s + b, z), (s + b, z + h - .01), (s - b, z + h - .01)], plane, .085, 'cream', n, .004)
    m.slab([(s - w / 2, z + h * .45 - b), (s + w / 2, z + h * .45 - b), (s + w / 2, z + h * .45 + b), (s - w / 2, z + h * .45 + b)],
           plane, .085, 'cream', n, .004)
    if box and n == '-y':
        m.rbox((s, plane - .1, z - .06), (w * .72, .06, .05), 'dark', .025)
        for i, c in enumerate(('red', 'leaf2', 'pink', 'leaf2', 'red')):
            m.blob((s + (i - 2) * w * .3, plane - .11, z + .005), .046, c, .9, 1)


def bush(m, x, y, r=.17):
    m.blob((x, y, r * .6), r, 'leaf')
    m.blob((x + r * .8, y - r * .25, r * .45), r * .68, 'leaf2')
    m.blob((x - r * .55, y - r * .5, r * .42), r * .6, 'leaf3')


def barrel(m, x, y, r=.12, h=.27, top='water'):
    m.lathe([(r * .82, 0), (r * 1.02, h * .3), (r * 1.05, h * .55), (r * .88, h)], 'log2', 11, (x, y, 0))
    for z in (.24, .76):
        m.lathe([(r * 1.0, h * z - .018), (r * 1.1, h * z - .012), (r * 1.1, h * z + .012), (r * 1.0, h * z + .018)], 'iron', 11, (x, y, 0))
    m.lathe([(r * .74, h), (r * .72, h + .012)], top, 11, (x, y, 0))


def stones(m, x0, x1, y0, y1, h=.13, r=.1):
    """A footing of fat round stones along the walls."""
    if PLAIN:
        m.rbox(((x0 + x1) / 2, (y0 + y1) / 2, h * .5), ((x1 - x0) / 2 + .07, (y1 - y0) / 2 + .07, h * .6), 'stone', .06)
        return

    def row(p, q):
        d = Vector(q) - Vector(p)
        n = max(2, round(d.length / (r * 1.75)))
        for i in range(n + 1):
            c = Vector(p) + d * i / n
            k = m.rnd.uniform(.85, 1.12)
            tone = 'stone' if m.rnd.random() < .6 else 'stone2'
            if HEWN:
                m.rbox((c.x, c.y, h * .42), (r * .8 * k, r * .8 * k, h * .5 * k), tone, .06)
            else:
                m.blob((c.x, c.y, h * .35), r * k, tone, .85, 1)
    row((x0, y0), (x1, y0)); row((x0, y0), (x0, y1)); row((x1, y0), (x1, y1)); row((x0, y1), (x1, y1))


def log_walls(m, x0, x1, y0, y1, z0, n, r):
    """Fat round logs, their pale ends crossing at the corners."""
    if PLAIN:
        top = z0 + r + (n - 1) * r * 1.72 + r
        m.rbox(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + top) / 2), ((x1 - x0) / 2 + .05, (y1 - y0) / 2 + .05, (top - z0) / 2), 'wall', .06)
        for x in (x0 - .03, x1 + .03):
            for y in (y0 - .03, y1 + .03):
                m.rbox((x, y, (z0 + top) / 2), (.055, .055, (top - z0) / 2), 'dark', .04)
        return top
    for i in range(n):
        z = z0 + r + i * r * 1.72
        c = ('log', 'log2', 'log3')[(i * 2) % 3]
        for y in (y0, y1):
            m.log(((x0 + x1) / 2, y, z), 'x', (x1 - x0) / 2 + .11, r, c)
        for x in (x0, x1) if i < n - 1 else ():      # the last pair would poke through the eave
            m.log((x, (y0 + y1) / 2, z + r * .8), 'y', (y1 - y0) / 2 + .11, r, ('log2', 'log3', 'log')[i % 3])
    top = z0 + r + (n - 1) * r * 1.72 + r
    m.rbox(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + top) / 2), ((x1 - x0) / 2, (y1 - y0) / 2, (top - z0) / 2), 'log2', .02, seg=1)
    return top


def gables(m, x1, yc, hw, z0, surf, color, inset=.0):
    P = surf(1)
    hs = P(.5, 1).y - yc
    for sx in (-1, 1):
        u = .5 + .5 * sx * .9
        pts = [(yc + hw * k, P(u, abs(k) * hw / hs).z - .06) for k in (-1, -.75, -.5, -.25, 0, .25, .5, .75, 1)]
        pts = [(yc + hw, z0), (yc - hw, z0)] + pts
        n = '+x' if sx > 0 else '-x'
        m.slab([(p if sx > 0 else -p, z) for p, z in (pts if sx > 0 else pts)], sx * (x1 - .08), .08 + inset, color, n, .01)


def hovel():
    m = Model("Hovel")
    x0, x1, y0, y1 = -.66, .66, -.36, .66
    yc = (y0 + y1) / 2
    stones(m, x0 - .02, x1 + .02, y0 - .02, y1 + .02)
    top = log_walls(m, x0, x1, y0, y1, .07, 5, .095)
    surf = swoop_roof(m, yc, .84, .68, top - .06, top + .7, ['roof', 'roof2', 'roof3'], 'roofd', rows=5, tiles=7)
    gables(m, x1, yc, .5, top - .1, surf, 'cream')
    for s, n in ((1, '+x'), (-1, '-x')):
        m.slab(at(arch(.2, .22), yc * s, top + .06), s * x1, .05, 'dark', n, .02)
        m.slab(at(arch(.13, .16), yc * s, top + .085), s * x1, .06, 'glass', n, .005)
    door(m, -.26, .05, y0 - .08, .4, .66)
    window(m, .32, .36, y0 - .08, .26, .32)
    m.rbox((-.26, y0 - .25, .045), (.25, .13, .05), 'stone', .04)
    # a crooked fat chimney
    cz = top + .3
    for i, (w, dx) in enumerate(((.15, 0), (.14, .01), (.13, .025))):
        m.rbox((.42 + dx, .42, cz + i * .17), (w, w, .1), 'stone' if i % 2 == 0 else 'stone2', .05)
    m.rbox((.455, .42, cz + .47), (.18, .18, .055), 'stone2', .045)
    m.rbox((.455, .42, cz + .53), (.1, .1, .02), 'iron', .015)
    barrel(m, .8, -.62)
    bush(m, .78, -.3, .15)
    for i, (x, z) in enumerate(((-.84, .075), (-.68, .075), (-.76, .205))):
        m.log((x, -.68, z), 'y', .19, .075, ('log', 'log3', 'log2')[i])
    for x, y, r in ((-.3, -.78, .12), (-.2, -.92, .09)):
        m.lathe([(r, 0), (r, .012), (r * .8, .025)], 'stone', 9, (x, y, 0))
    return m


def sawmill():
    m = Model("Sawmill")
    m.lathe([(1.0, 0), (.98, .012), (.93, .02)], 'sand', 28, (0, -.32, 0)).scale = (.93, .62, 1)
    x0, x1, y0, y1 = -.68, .68, .2, .76
    yc = (y0 + y1) / 2
    stones(m, x0 - .02, x1 + .02, y0 - .02, y1 + .02)
    top = log_walls(m, x0, x1, y0, y1, .07, 5, .092)
    surf = swoop_roof(m, yc, .86, .46, top - .04, top + .52, ['slate', 'slate2', 'slate3'], 'slated', rows=4, tiles=7)
    gables(m, x1, yc, .28, top - .1, surf, 'cream')
    m.slab(at(arch(.66, .7), -.28, .05), y0 - .07, .055, 'cream', '-y', .025)
    m.slab(at(arch(.52, .63), -.28, .05), y0 - .07, .062, 'dark2', '-y', .01)
    window(m, .38, .36, y0 - .07, box=False)
    # a saw-blade sign over the door
    # the bench: a fat log running into a big shiny blade
    by = -.26
    m.rbox((-.02, by, .24), (.56, .15, .045), 'log3', .035)
    for x in (-.44, .4):
        for y in (-.09, .09):
            m.rbox((x, by + y, .1), (.05, .05, .11), 'dark', .025)
    m.log((-.28, by, .385), 'x', .36, .115, 'log2', 11)
    bm = bmesh.new()
    n, R = 14, .27
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        ring += [(math.cos(a) * R, math.sin(a) * R), (math.cos(a + .3) * R * .84, math.sin(a + .3) * R * .84)]
    f = bm.faces.new([bm.verts.new((x, 0, z)) for x, z in ring])
    ex = bmesh.ops.extrude_face_region(bm, geom=[f])['geom']
    bmesh.ops.translate(bm, verts=[v for v in ex if isinstance(v, bmesh.types.BMVert)], vec=(0, .035, 0))
    m.add(bm, 'steel', smooth=False, matrix=Matrix.Translation((.24, by - .017, .4)))
    m.lathe([(.085, -.035), (.085, .035)], 'gold', 11, (.24, by, .4), 'y')
    m.blob((.24, by - .02, .03), .15, 'sand2', .45, 2)
    # raw logs, sawn boards, a stump with an axe
    for i, (x, z) in enumerate(((-.84, .095), (-.63, .095), (-.735, .27))):
        m.log((x, -.68, z), 'y', .25, .1, ('log', 'log2', 'log3')[i], 10)
    for i in range(3):
        for j in range(3):
            m.rbox((.5 + j * .15, -.68, .04 + i * .065), (.068, .27, .028), ('log3', 'logend', 'log')[(i + j) % 3], .02, seg=1)
    m.lathe([(.14, 0), (.115, .05), (.115, .15), (.1, .165)], 'dark', 11, (.02, -.76, 0), caps='logend')
    m.tube([(.02, -.76, .17), (.1, -.77, .3), (.18, -.78, .4)], .02, 'log3')
    m.rbox((.03, -.76, .2), (.075, .02, .05), 'steel', .015, rot=('Y', -35))
    bush(m, .84, .02, .11)
    return m


def tower():
    m = Model("Tower")
    # fat upright logs, leaning in a little, bound with ropes
    n, h, r = 4, 1.32, .118
    pos = []
    for i in range(n):
        s = -.345 + i * .23
        pos += [(s, -.345), (s, .345)] + ([(-.345, s), (.345, s)] if 0 < i < n - 1 else [])
    if PLAIN:
        m.rbox((0, 0, h / 2), (.44, .44, h / 2), 'wall', .08, top=.93)
        pos = []
    for i, (x, y) in enumerate(pos):
        k = 1.04
        if HEWN:
            m.rbox((x * k, y * k, h / 2), (r * .93, r * .93, h / 2), ('log', 'log2', 'log3')[i * 2 % 3], .06, top=.96)
            continue
        pts = [(x * k * (1.06 - .14 * t), y * k * (1.06 - .14 * t), h * t) for t in (0, .33, .66, 1)]
        m.tube(pts, [r * 1.05, r * 1.02, r, r * .97], ('log', 'log2', 'log3')[i * 2 % 3], 9)
    m.rbox((0, 0, .66), (.33, .33, .66), 'log2', .02, seg=1)
    stones(m, -.4, .4, -.4, .4, r=.095)
    for z, w in ((.78, .487), (1.2, .468)):
        m.rbox((0, 0, z), (w, w, .042), 'dark', .035)
    door(m, 0, .05, -.46, .3, .52)
    m.slab(at(arch(.17, .22), 0, .9), -.44, .05, 'cream', '-y', .02)
    m.slab(at(arch(.09, .15), 0, .935), -.44, .056, 'dark2', '-y', .004)
    m.slab(at(arch(.17, .22), 0, .9), -.44, .05, 'cream', '-x', .02)
    m.slab(at(arch(.09, .15), 0, .935), -.44, .056, 'dark2', '-x', .004)
    # the lookout: a chunky deck, round posts and rails
    p = 1.37
    m.rbox((0, 0, p), (.5, .5, .055), 'log3', .045)
    for x in (-.36, .36):
        for y in (-.36, .36):
            m.lathe([(.06, p + .04), (.052, p + .3), (.06, p + .56)], 'dark', 9, (x, y, 0))
    for s in (-1, 1):
        for z in (.19, .32):
            m.log((0, .37 * s, p + z), 'x', .4, .036, 'log', 7)
            m.log((.37 * s, 0, p + z), 'y', .4, .036, 'log', 7)
    # a pointed hat with a swooping brim
    z0, rise, H = p + .5, .74, .5

    def P(u, v):
        a = 2 * math.pi * u
        c, s = math.cos(a), math.sin(a)
        k = (abs(c) ** 5.0 + abs(s) ** 5.0) ** (-1 / 5.0)
        q = 1 / (1 + (k - 1) * v) if False else 1
        rr = H * (1 + (k - 1) * v) * v * q
        return Vector((rr * c, rr * s, z0 + rise * g(max(v, 0)) + .05 * (k - 1) * v))
    bm = bmesh.new()
    ns, nv = 24, 4
    grid = [[bm.verts.new(P(i / ns, max(j / nv, .02)) - Vector((0, 0, .03))) for i in range(ns)] for j in range(nv + 1)]
    for a, b in zip(grid, grid[1:]):
        for i in range(ns):
            bm.faces.new((a[i], a[(i + 1) % ns], b[(i + 1) % ns], b[i]))
    bm.faces.new(grid[-1])
    bm.faces.new(grid[0])
    m.add(bm, 'blued')
    m.shingles(lambda u, v: P(u, max(v, .03)), 5, 12, ['blue', 'blue2', 'blue3'], t=.045, closed=True)
    m.tube([P(i / 24, 1.0) + Vector((0, 0, -.015)) for i in range(25)], .036, 'blued', 7)
    tip = z0 + rise
    m.lathe([(.075, tip - .07), (.06, tip - .0), (.03, tip + .03)], 'gold', 9)
    m.tube([(0, 0, tip), (0, 0, tip + .32)], .016, 'dark')
    m.blob((0, 0, tip + .33), .035, 'gold', 1, 1)
    bm = bmesh.new()          # a flag with a wave in it
    top_, bot = [], []
    for i in range(6):
        t = i / 5
        y = .035 * math.sin(t * 5)
        top_.append(bm.verts.new((t * .3, y, .06 - .035 * t)))
        bot.append(bm.verts.new((t * .3, y, -.085 + .055 * t)))
    for i in range(5):
        bm.faces.new((top_[i], top_[i + 1], bot[i + 1], bot[i]))
    m.add(bm, 'red', matrix=Matrix.Translation((.012, 0, tip + .24)))
    bush(m, .47, -.56, .1)
    return m


def finish(m, x, y=0.0):
    for o in m.parts:
        o.select_set(False)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in m.parts if not o.name.split('.')[0].endswith('_line'))
    old = OLD.get(m.name)
    print("MODEL", m.name, "tris=%d" % tris, "old=%d" % sum(len(p.vertices) - 2 for p in old.data.polygons))
    if CROOKED:      # wider at the shoulders, leaning, the roof's tip nodding over
        k = {"Tower": .55}.get(m.name, 1.0)
        for o in m.parts:
            o.data.transform(o.matrix_basis)
            o.matrix_basis = Matrix()
            for v in o.data.vertices:
                c, z = v.co, max(v.co.z, 0) * k
                if max(abs(c.x), abs(c.y)) < 1.2:
                    f = .9 + .17 * min(z, .9)
                    twist = .1 * z
                    px, py = c.x * f, c.y * f
                    c.x = px * math.cos(twist) - py * math.sin(twist) + .13 * z * z * (1 if m.name != "Sawmill" else -1)
                    c.y = px * math.sin(twist) + py * math.cos(twist)
                    c.z = c.z * (1 + .1 * z)
    root = bpy.data.objects.new(m.name + "_root", None)
    sc.collection.objects.link(root)
    for o in m.parts:
        o.parent = root
    root.location = (x, y, 0)
    return root


SPOTS = dict(Hovel=-2.35, Sawmill=0.15, Tower=2.35)
new_parts, old_parts = [], []
if WHAT != "old":
    for name, fn in (("Hovel", hovel), ("Sawmill", sawmill), ("Tower", tower)):
        md = fn()
        finish(md, SPOTS[name])
        new_parts += md.parts
for name, ob in OLD.items():
    if ob:
        c = ob.copy()
        c.location, c.hide_render = (SPOTS[name], 0, 0), False
        sc.collection.objects.link(c)
        old_parts.append(c)

# -- the stage -----------------------------------------------------------------------------------
bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -.002))
ground = bpy.context.active_object
gm = bpy.data.materials.new("Ground")
gm.use_nodes = True
gb = gm.node_tree.nodes["Principled BSDF"]
gb.inputs["Roughness"].default_value = 1
gb.inputs["Specular IOR Level"].default_value = 0
ground.data.materials.append(gm)
sd = bpy.data.lights.new("Sun", 'SUN')
sun = bpy.data.objects.new("Sun", sd)
sc.collection.objects.link(sun)
sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
world = sc.world or bpy.data.worlds.new("W")
sc.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
sc.eevee.taa_render_samples = 24
cd = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cd)
sc.collection.objects.link(cam)
sc.camera = cam


def shoot(kind, look, dist, w, h, pitch, yaw, file):
    soft = kind == "new"
    for o in new_parts:
        o.hide_render = not soft
    for o in old_parts:
        o.hide_render = soft
    gb.inputs["Base Color"].default_value = lin(COL['grass']) if soft else (.42, .62, .16, 1)
    sd.energy, sd.angle = (3.0, math.radians(9)) if soft else (2.4, math.radians(1))
    sd.color = (1, .93, .8) if soft else (1, .957, .839)
    bg.inputs[0].default_value = (.62, .66, 1, 1) if soft else (.55, .72, .95, 1)
    bg.inputs[1].default_value = (.85 if PASTEL else .5 if PAINT else .62) if soft else .4
    if soft and PASTEL:
        sd.energy = 2.3
    cd.lens = 50
    sc.render.resolution_x, sc.render.resolution_y = w, h
    p, y = math.radians(pitch), math.radians(yaw)
    look = Vector(look)
    cam.location = look + Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * dist
    cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, file)
    bpy.ops.render.render(write_still=True)


for kind in (("new", "old") if WHAT == "all" else (WHAT,)):
    shoot(kind, (0.0, .1, 1.0), 13.2, 1920, 800, 42, -14, "row_%s.png" % kind)
    if kind == "new":
        for name, x in SPOTS.items():
            for k, v in SPOTS.items():
                bpy.data.objects[k + "_root"].location.x = x if k == name else 400
            shoot(kind, (x, -.1, .95 if name == "Tower" else .5), 5.6 if name == "Tower" else 4.3, 900, 900, 34, -26, "close_%s.png" % name)
