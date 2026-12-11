"""Background renders for the memory game «Найди пару» (the user, 2026-12-11: the oak table + parchment rejected).
Three looks, seen from above (the cards lie on the surface): the cards cover the middle, so the life is at the left and
right edges and the bottom; the top band stays calm for the HUD.
    tavern  -- a dark tavern table: planks, mugs of ale, a candle, coins, dice, bread
    square  -- a town square: cobbles, grass beds with bushes and flowers at the sides, barrels, a lamp post
    royal   -- a king's game table: green cloth in a carved wooden rim with gold corners, candlesticks, a crown, a goblet

    blender.exe --background --python Tools/blender/pairs_bg.py -- <variant> <out.png> [width height]
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
VAR = argv[0] if argv else 'tavern'
OUT = argv[1] if len(argv) > 1 else VAR + '.png'
RW = int(argv[2]) if len(argv) > 2 else 1920
RH = int(argv[3]) if len(argv) > 3 else 1080
rnd = random.Random(5)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def srgb(r, g, b):
    def lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b))


_mats = {}


def mat(name, rgb, rough=0.8, metal=0.0, emit=None, strength=0.0):
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*srgb(*rgb), 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metal
    if emit:
        p.inputs['Emission Color'].default_value = (*srgb(*emit), 1)
        p.inputs['Emission Strength'].default_value = strength
    _mats[name] = m
    return m


def obj(name, bm, m):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mm in (m if isinstance(m, list) else [m]):
        me.materials.append(mm)
    for p in me.polygons:
        p.use_smooth = False
    o = bpy.data.objects.new(name, me)
    sc.collection.objects.link(o)
    if isinstance(m, list):
        for p in me.polygons:
            p.material_index = rnd.randrange(len(m))
    return o


def box(at, half, m, rz=0.0, name='Box'):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * half[0], v.co.y * half[1], v.co.z * half[2]))
    o = obj(name, bm, m)
    o.location = at
    o.rotation_euler = (0, 0, rz)
    return o


def cyl(at, r, h, m, seg=12, r2=None, name='Cyl', rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    o = obj(name, bm, m)
    o.location = (at[0], at[1], at[2] + h / 2)
    o.rotation_euler = rot
    return o


def ball(at, r, m, sub=1, squash=1.0, name='Ball'):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in bm.verts:
        v.co = Vector((v.co.x * rnd.uniform(0.9, 1.1), v.co.y * rnd.uniform(0.9, 1.1), v.co.z * squash))
    o = obj(name, bm, m)
    o.location = at
    return o


def torus(at, R, r, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=16, minor_segments=6, location=at, rotation=rot)
    o = bpy.context.active_object
    o.data.materials.append(m)
    return o


def lamp(at, energy, rgb=(255, 200, 130), radius=0.2):
    li = bpy.data.lights.new('L', 'POINT')
    li.energy = energy
    li.color = srgb(*rgb)
    li.shadow_soft_size = radius
    o = bpy.data.objects.new('L', li)
    o.location = at
    sc.collection.objects.link(o)


def sun(rot, energy, rgb=(255, 244, 225)):
    li = bpy.data.lights.new('Sun', 'SUN')
    li.energy = energy
    li.color = srgb(*rgb)
    li.angle = math.radians(6)
    o = bpy.data.objects.new('Sun', li)
    o.rotation_euler = rot
    sc.collection.objects.link(o)


GOLD = mat('Gold', (240, 190, 70), 0.3, 0.9)
CREAM = mat('Cream', (246, 232, 200), 0.7)
FLAME = mat('Flame', (255, 210, 120), 0.5, emit=(255, 180, 80), strength=20)

# the screen at ortho scale 16 shows x -8..8, y about -4.5..4.5; the cards cover x -4.8..4.8, y -3.9..3.1


def mug(x, y, s=1.0):
    wood = mat('MugWood', (150, 96, 52), 0.7)
    cyl((x, y, 0), 0.42 * s, 0.85 * s, [wood, mat('MugWood2', (128, 80, 42), 0.7)], 14, 0.38 * s)
    for k in (0.2, 0.62):
        cyl((x, y, k * s), 0.44 * s, 0.07 * s, mat('Band', (90, 92, 100), 0.4, 0.8), 14)
    cyl((x, y, 0.85 * s), 0.37 * s, 0.1 * s, mat('Foam', (250, 244, 228), 0.9), 14)
    torus((x + 0.48 * s, y, 0.45 * s), 0.2 * s, 0.06 * s, wood, (math.radians(90), 0, 0))


def candle(x, y, h=0.9, holder=True, s=1.6):
    if holder:
        cyl((x, y, 0), 0.45 * s, 0.06 * s, GOLD, 16)
        torus((x + 0.5 * s, y, 0.05 * s), 0.14 * s, 0.035 * s, GOLD, (math.radians(90), 0, 0))
    cyl((x, y, 0.06 * s), 0.14 * s, h * s, CREAM, 10)
    ball((x, y, (h + 0.18) * s), 0.09 * s, FLAME, squash=1.8)
    lamp((x, y, h * s + 0.8), 160, radius=0.1)


def coin(x, y):
    o = cyl((x, y, 0.065), 0.27, 0.05, GOLD, 12)
    o.rotation_euler = (rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.15), 0)


def tavern():
    planks = [mat(f'Plank{i}', c, 0.75) for i, c in enumerate(((112, 70, 38), (98, 60, 32), (124, 80, 44), (104, 66, 34)))]
    gap = mat('Gap', (40, 24, 14), 0.9)
    box((0, 0, -0.08), (10, 7, 0.05), gap)
    for i, y in enumerate([j * 1.1 - 6 for j in range(12)]):
        box((0, y, 0), (10, 0.52, 0.06), planks[i % 4], name='Plank')
        for _ in range(3):
            box((rnd.uniform(-9, 9), y + rnd.uniform(-0.3, 0.3), 0.061), (rnd.uniform(0.6, 1.6), 0.015, 0.002), gap)
    mug(-6.5, 1.4, 1.8)
    mug(-5.9, -2.4, 1.5)
    mug(6.4, -0.9, 1.7)
    candle(6.2, 2.6, 1.0)
    candle(-7.3, 3.0, 0.7, holder=False)
    for _ in range(9):
        coin(rnd.uniform(5.1, 7.5), rnd.uniform(-3.8, -1.8))
    for _ in range(5):
        coin(rnd.uniform(-7.4, -5.2), rnd.uniform(2.4, 3.6))
    for dx in (0.0, 0.55):
        d = box((5.4 + dx, 0.8 - dx, 0.18), (0.3, 0.3, 0.3), mat('Die', (240, 232, 214), 0.5), rz=rnd.uniform(0, 1.5))
    loaf = ball((-5.9, -4.0, 0.3), 0.8, mat('Bread', (206, 146, 72), 0.8), sub=2, squash=0.5)
    loaf.scale = (1.6, 0.9, 1.0)
    loaf.rotation_euler = (0, 0, 0.3)
    for k in (-0.6, 0.0, 0.6):
        box((-5.9 + k * 0.95, -4.0 + k * 0.29, 0.66), (0.06, 0.4, 0.02), mat('Cut', (240, 210, 150), 0.8), rz=0.3 + 1.3)
    ball((7.0, 3.7, 0.4), 0.45, mat('Apple', (190, 40, 36), 0.5))
    # a pewter plate with cheese, a pipe, a knife -- more life at the edges
    pewter = mat('Pewter', (150, 150, 158), 0.35, 0.7)
    cyl((-6.9, -0.4, 0), 0.75, 0.06, pewter, 18)
    cyl((-6.9, -0.4, 0.06), 0.55, 0.03, mat('PlateIn', (130, 130, 138), 0.4, 0.7), 18)
    o = cyl((-6.95, -0.3, 0.09), 0.42, 0.28, mat('Cheese', (250, 200, 80), 0.6), 3)
    box((7.2, 1.0, 0.06), (0.75, 0.06, 0.03), mat('Blade', (190, 192, 200), 0.3, 0.9), rz=0.5)
    box((6.55, 0.62, 0.08), (0.25, 0.08, 0.06), mat('Haft', (80, 48, 26), 0.7), rz=0.5)
    pipe = mat('Pipe', (90, 54, 30), 0.6)
    cyl((5.4, -3.9, 0), 0.18, 0.4, pipe, 10)
    box((6.0, -4.05, 0.06), (0.6, 0.05, 0.05), pipe, rz=-0.25)
    for _ in range(6):
        coin(rnd.uniform(-7.6, -6.2), rnd.uniform(-3.6, -2.0))
    lamp((0, 0, 9), 2600, (255, 214, 160), 4.0)
    lamp((-7.5, 4.0, 3), 300, (255, 190, 120), 1.0)
    return (0.06, 0.04, 0.03)


def square():
    stones = [mat(f'Cob{i}', c, 0.9) for i, c in enumerate(((150, 146, 140), (132, 128, 124), (166, 160, 150), (120, 118, 116), (156, 148, 132)))]
    mortar = mat('Mortar', (96, 92, 86), 1.0)
    box((0, 0, -0.06), (10, 7, 0.04), mortar)
    for j in range(-12, 13):
        off = 0.25 if j % 2 else 0.0
        for i in range(-20, 21):
            x, y = i * 0.5 + off, j * 0.4
            if abs(x) > 6.2:
                continue
            box((x, y, 0), (0.22, 0.17, 0.05 + rnd.uniform(0, 0.03)), stones[rnd.randrange(5)], rz=rnd.uniform(-0.08, 0.08), name='Cob')
    grass = [mat(f'Grass{i}', c, 0.95) for i, c in enumerate(((110, 168, 70), (96, 152, 60), (124, 180, 80)))]
    for sx in (-1, 1):
        box((sx * 8.4, 0, 0.02), (2.2, 6, 0.08), grass[0], name='Bed')
        box((sx * 6.32, 0, 0.04), (0.1, 6, 0.1), mat('Curb', (176, 170, 156), 0.8))
        for _ in range(9):
            ball((sx * rnd.uniform(7.0, 8.0), rnd.uniform(-4.6, 4.2), 0.5), rnd.uniform(0.55, 0.85), grass, squash=0.8)
        for _ in range(26):
            c = rnd.choice(((240, 90, 90), (250, 220, 90), (250, 250, 240), (180, 120, 230)))
            ball((sx * rnd.uniform(6.6, 8.2), rnd.uniform(-4.6, 4.2), 0.25), 0.14, mat(f'Fl{c}', c, 0.6))
    wood = [mat('BarrelA', (146, 94, 48), 0.75), mat('BarrelB', (128, 80, 40), 0.75)]
    for x, y in ((-5.4, -3.6), (-4.4, -4.3)):
        cyl((x, y, 0), 0.6, 1.3, wood, 12)
        for k in (0.2, 1.0):
            cyl((x, y, k), 0.63, 0.08, mat('Hoop', (80, 80, 86), 0.4, 0.8), 12)
    cyl((5.7, 3.4, 0), 0.08, 2.4, mat('Post', (50, 50, 56), 0.5, 0.6), 8)
    ball((5.7, 3.4, 2.5), 0.22, FLAME)
    for x, y in ((5.2, -3.9), (5.6, -2.9)):
        box((x, y, 0.45), (0.45, 0.45, 0.45), mat('Crate', (170, 120, 70), 0.8), rz=rnd.uniform(0, 0.6))
    sun((math.radians(38), math.radians(10), math.radians(30)), 4.0)
    return (0.45, 0.55, 0.7)


def royal():
    felt = mat('Felt', (36, 98, 64), 1.0)
    box((0, -0.4, 0), (5.7, 4.3, 0.05), felt)
    rim = [mat('RimA', (110, 52, 30), 0.55), mat('RimB', (92, 42, 24), 0.55)]
    for sx in (-1, 1):
        box((sx * 6.05, -0.4, 0.12), (0.38, 4.7, 0.16), rim)
    for sy in (-1, 1):
        box((0, -0.4 + sy * 4.65, 0.12), (6.4, 0.38, 0.16), rim)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl((sx * 6.05, -0.4 + sy * 4.65, 0.2), 0.42, 0.14, GOLD, 8)
    under = mat('Velvet', (110, 26, 32), 0.9)
    box((0, 0, -0.1), (10, 7, 0.05), under)
    for x, y in ((-7.2, 2.4), (7.2, 2.4)):
        cyl((x, y, 0), 0.5, 0.08, GOLD, 16)
        cyl((x, y, 0.08), 0.12, 1.1, GOLD, 10)
        cyl((x, y, 1.18), 0.32, 0.08, GOLD, 12)
        for dx in (-0.22, 0.22):
            cyl((x + dx, y, 1.26), 0.1, 0.6, CREAM, 8)
            ball((x + dx, y, 1.98), 0.07, FLAME, squash=1.8)
        lamp((x, y, 2.6), 90, radius=0.2)
    # the crown
    cx, cy = -7.0, -2.6
    cyl((cx, cy, 0), 0.75, 0.45, GOLD, 16)
    for k in range(8):
        a = k * math.pi / 4
        cyl((cx + 0.68 * math.cos(a), cy + 0.68 * math.sin(a), 0.45), 0.13, 0.4, GOLD, 4, 0.0)
        ball((cx + 0.74 * math.cos(a), cy + 0.74 * math.sin(a), 0.22), 0.09,
             mat('Gem' + str(k % 3), ((200, 30, 40), (40, 90, 220), (40, 170, 80))[k % 3], 0.15), sub=0)
    cyl((cx, cy, 0.02), 0.62, 0.3, mat('CrownVelvet', (150, 24, 30), 0.9), 16)
    # a goblet and a scroll
    gx, gy = 6.9, -2.4
    cyl((gx, gy, 0), 0.4, 0.06, GOLD, 14)
    cyl((gx, gy, 0.06), 0.08, 0.6, GOLD, 8)
    cyl((gx, gy, 0.66), 0.18, 0.55, GOLD, 14, 0.42)
    cyl((-6.9, 0.4, 0.2), 0.22, 1.9, CREAM, 12, rot=(0, math.radians(90), math.radians(70)))
    lamp((0, 0, 9), 500, (255, 226, 180), 3.0)
    return (0.02, 0.01, 0.01)


world_rgb = {'tavern': tavern, 'square': square, 'royal': royal}[VAR]()
world = bpy.data.worlds.new('W')
sc.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (*world_rgb, 1)
world.node_tree.nodes['Background'].inputs[1].default_value = 1.0

cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 16.0
cam.location = (0, -4.2, 12)
cam.rotation_euler = (math.radians(19), 0, 0)
sc.camera = cam

sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 48
sc.render.resolution_x, sc.render.resolution_y = RW, RH
sc.render.image_settings.file_format = 'PNG'
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print('rendered', OUT)
