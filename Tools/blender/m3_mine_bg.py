"""A 3D mine tunnel rendered as the background of the ore match-3 (the user, 2026-12-11: «сделай красивую 3д шахту,
отрендерим и поставим на фон»). Low-poly faceted rock in the game's look: a tunnel going into the depth with timber
frames, rails, warm lanterns, glowing crystal clusters, a cart of ore and crates in the foreground. The board covers the
middle of the screen, so the life is at the edges (left strip, right strip, top and bottom bands).

    blender.exe --background --python Tools/blender/m3_mine_bg.py -- <out.png> [width height] [blend to save]
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else 'mine.png'
RW = int(argv[1]) if len(argv) > 1 else 1920
RH = int(argv[2]) if len(argv) > 2 else 1080
BLEND = argv[3] if len(argv) > 3 else None
rnd = random.Random(21)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


# ------------------------------------------------------------------ materials

def mat(name, colour, rough=0.85, emit=None, strength=0.0, metal=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*colour, 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metal
    if emit:
        p.inputs['Emission Color'].default_value = (*emit, 1)
        p.inputs['Emission Strength'].default_value = strength
    return m


def srgb(r, g, b):
    def lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b))


ROCKS = [mat(f'Rock{i}', srgb(*c)) for i, c in enumerate(((118, 96, 80), (100, 82, 70), (134, 108, 88), (90, 74, 66), (124, 104, 92)))]
DIRT = [mat(f'Dirt{i}', srgb(*c)) for i, c in enumerate(((96, 74, 52), (84, 64, 46), (104, 82, 58)))]
WOOD = [mat(f'Wood{i}', srgb(*c), 0.8) for i, c in enumerate(((132, 86, 46), (118, 76, 40), (146, 98, 54)))]
IRON = mat('Iron', srgb(120, 120, 128), 0.45, metal=0.8)
RAIL = mat('Rail', srgb(170, 170, 178), 0.35, metal=0.9)
LAMP = mat('Lamp', srgb(255, 214, 120), 0.4, emit=srgb(255, 190, 90), strength=12.0)
GLOW_FAR = mat('FarGlow', srgb(255, 170, 80), 1.0, emit=srgb(255, 150, 60), strength=4.0)
CRYST = {
    'violet': mat('CrystViolet', srgb(120, 60, 220), 0.15, emit=srgb(140, 70, 255), strength=1.6),
    'blue': mat('CrystBlue', srgb(50, 150, 230), 0.15, emit=srgb(60, 160, 255), strength=1.6),
}
ORE = [mat('OreGold', srgb(250, 200, 60), 0.3, metal=0.7), mat('OreCopper', srgb(220, 120, 60), 0.35, metal=0.6),
       mat('OreIron', srgb(120, 150, 190), 0.4, metal=0.5), mat('OreCoal', srgb(40, 38, 40), 0.7)]


def link(obj):
    sc.collection.objects.link(obj)
    return obj


def mesh_obj(name, bm, mats):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    for poly in me.polygons:
        poly.use_smooth = False
    return link(bpy.data.objects.new(name, me))


def scatter_faces(obj, count):
    for poly in obj.data.polygons:
        poly.material_index = rnd.randrange(count)


def box(name, size, at, m, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)   # `size` below is HALF the extent
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    o = mesh_obj(name, bm, [m] if not isinstance(m, list) else m)
    o.location = at
    o.rotation_euler = rot
    if isinstance(m, list):
        scatter_faces(o, len(m))
    return o


def rock_lump(name, at, r, mats, squash=0.7):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    for v in bm.verts:
        v.co *= 1 + rnd.uniform(-0.22, 0.22)
        v.co.z *= squash
    o = mesh_obj(name, bm, mats)
    scatter_faces(o, len(mats))
    o.location = at
    o.rotation_euler = (0, 0, rnd.uniform(0, 6.3))
    return o


def crystal(name, at, h, w, m, tilt=(0, 0)):
    bm = bmesh.new()
    seg = 6
    ring_lo = [bm.verts.new((w * math.cos(a), w * math.sin(a), 0)) for a in (i * 2 * math.pi / seg for i in range(seg))]
    ring_hi = [bm.verts.new((w * math.cos(a), w * math.sin(a), h * 0.78)) for a in (i * 2 * math.pi / seg for i in range(seg))]
    tip = bm.verts.new((0, 0, h))
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((ring_lo[i], ring_lo[j], ring_hi[j], ring_hi[i]))
        bm.faces.new((ring_hi[i], ring_hi[j], tip))
    bm.faces.new(list(reversed(ring_lo)))
    o = mesh_obj(name, bm, [m])
    o.location = at
    o.rotation_euler = (tilt[0], tilt[1], rnd.uniform(0, 6.3))
    return o


def cluster(name, at, scale, colour, light=True):
    m = CRYST[colour]
    n = 6
    for i in range(n):
        a = rnd.uniform(0, 6.3)
        d = rnd.uniform(0, 0.25) * scale
        h = rnd.uniform(0.35, 0.9) * scale * (1.4 if i == 0 else 1.0)
        crystal(f'{name}_{i}', (at[0] + d * math.cos(a), at[1] + d * math.sin(a), at[2]), h, 0.08 * scale + 0.04,
                m, (rnd.uniform(-0.45, 0.45), rnd.uniform(-0.45, 0.45)))
    rock_lump(name + '_base', (at[0], at[1], at[2] - 0.05), 0.28 * scale, ROCKS, 0.45)
    if light:
        col = (0.6, 0.35, 1.0) if colour == 'violet' else (0.35, 0.7, 1.0)
        point(name + '_light', (at[0] + (0.4 if at[0] < 0 else -0.4), at[1] - 0.2, at[2] + 0.6 * scale), 45 * scale, col, 0.3)


def point(name, at, energy, colour, radius=0.15):
    l = bpy.data.lights.new(name, 'POINT')
    l.energy = energy
    l.color = colour
    l.shadow_soft_size = radius
    o = link(bpy.data.objects.new(name, l))
    o.location = at
    return o


# ------------------------------------------------------------------ the tunnel

LENGTH, STEP = 40.0, 0.6


def tunnel():
    bm = bmesh.new()
    seg = 30
    rows = int(LENGTH / STEP) + 1
    grid = []
    for r in range(rows):
        y = -3 + r * STEP
        row = []
        for s in range(seg + 1):
            a = math.radians(-12 + 204 * s / seg)
            rad = 3.0 + rnd.uniform(-0.28, 0.28) + 0.25 * math.sin(y * 0.7 + s)
            x = rad * math.cos(a) * 1.05
            z = 0.2 + rad * math.sin(a) * 0.95
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for r in range(rows - 1):
        for s in range(seg):
            bm.faces.new((grid[r][s], grid[r + 1][s], grid[r + 1][s + 1], grid[r][s + 1]))
    o = mesh_obj('Tunnel', bm, ROCKS)
    scatter_faces(o, len(ROCKS))
    # floor
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=16, y_segments=70, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * 3.4, 17 + v.co.y * 21, rnd.uniform(-0.04, 0.05)))
    f = mesh_obj('Floor', bm, DIRT)
    scatter_faces(f, len(DIRT))
    # loose rocks along the walls
    for i in range(70):
        y = rnd.uniform(-1, LENGTH - 6)
        side = rnd.choice((-1, 1))
        rock_lump(f'Loose{i}', (side * rnd.uniform(2.1, 2.8), y, 0.05), rnd.uniform(0.12, 0.38), ROCKS)


def frames():
    for k in range(12):
        y = 0.6 + k * 3.2
        hw = 2.15
        for side in (-1, 1):
            box(f'Post{k}{side}', (0.12, 0.12, 1.45), (side * hw, y, 1.4), WOOD,
                (0, side * 0.04, rnd.uniform(-0.03, 0.03)))
        box(f'Beam{k}', (hw + 0.3, 0.13, 0.12), (0, y, 2.85), WOOD, (0, rnd.uniform(-0.02, 0.02), 0))
        for side in (-1, 1):
            box(f'Brace{k}{side}', (0.06, 0.06, 0.4), (side * (hw - 0.35), y, 2.48), WOOD, (0, side * 0.8, 0))
        if k % 2 == 0:
            side = 1 if k % 4 == 0 else -1
            lamp(f'Lamp{k}', (side * (hw - 0.22), y - 0.18, 2.1))


def lamp(name, at):
    box(name + '_hook', (0.03, 0.03, 0.12), (at[0], at[1], at[2] + 0.22), IRON)
    box(name + '_top', (0.11, 0.11, 0.03), (at[0], at[1], at[2] + 0.12), IRON)
    box(name + '_glass', (0.08, 0.08, 0.11), at, LAMP)
    box(name + '_bot', (0.11, 0.11, 0.03), (at[0], at[1], at[2] - 0.12), IRON)
    point(name + '_light', (at[0], at[1] - 0.1, at[2]), 160, (1.0, 0.62, 0.28), 0.1)


def rails():
    for side in (-1, 1):
        box(f'Rail{side}', (0.035, LENGTH / 2, 0.035), (side * 0.48, LENGTH / 2 - 2, 0.12), RAIL)
    for i in range(int(LENGTH / 0.55)):
        box(f'Sleeper{i}', (0.36, 0.06, 0.03), (rnd.uniform(-0.03, 0.03), -2 + i * 0.55, 0.06), WOOD,
            (0, 0, rnd.uniform(-0.06, 0.06)))


def cart(at, rot):
    root = bpy.data.objects.new('Cart', None)
    link(root)
    parts = [box('CartBody', (0.42, 0.62, 0.26), (0, 0, 0.48), WOOD),
             box('CartRimF', (0.45, 0.03, 0.04), (0, -0.63, 0.74), IRON),
             box('CartRimB', (0.45, 0.03, 0.04), (0, 0.63, 0.74), IRON),
             box('CartRimL', (0.03, 0.65, 0.04), (-0.44, 0, 0.74), IRON),
             box('CartRimR', (0.03, 0.65, 0.04), (0.44, 0, 0.74), IRON)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.17, depth=0.08, location=(sx * 0.45, sy * 0.4, 0.2),
                                                rotation=(0, math.radians(90), 0))
            w = bpy.context.active_object
            w.data.materials.append(IRON)
            parts.append(w)
    for i in range(16):
        o = rock_lump(f'CartOre{i}', (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.45, 0.45), 0.78 + rnd.uniform(0, 0.12)),
                      rnd.uniform(0.09, 0.15), [rnd.choice(ORE)], 0.8)
        parts.append(o)
    for p in parts:
        p.parent = root
    root.location = at
    root.rotation_euler = rot


def crates(at):
    box('Crate1', (0.32, 0.32, 0.32), (at[0], at[1], 0.32), WOOD, (0, 0, 0.3))
    box('Crate2', (0.26, 0.26, 0.26), (at[0] - 0.15, at[1] + 0.1, 0.9), WOOD, (0, 0, -0.2))
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.28, depth=0.75, location=(at[0] + 0.7, at[1] + 0.3, 0.38))
    b = bpy.context.active_object
    b.data.materials.append(WOOD[1])
    for z in (0.15, 0.6):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.29, depth=0.05, location=(at[0] + 0.7, at[1] + 0.3, z))
        bpy.context.active_object.data.materials.append(IRON)
    # a pickaxe leaning on the crate
    box('PickHandle', (0.025, 0.025, 0.5), (at[0] - 0.45, at[1] - 0.25, 0.48), WOOD, (0, 0.35, 0.4))
    box('PickHead', (0.32, 0.03, 0.04), (at[0] - 0.62, at[1] - 0.25, 0.94), IRON, (0, 0.35, 0.4))


def far_glow():
    box('FarGlow', (2.6, 0.05, 2.4), (0, LENGTH - 5.5, 1.6), GLOW_FAR)
    point('FarLight', (0, LENGTH - 7, 1.8), 600, (1.0, 0.6, 0.3), 1.0)


# ------------------------------------------------------------------ build

tunnel()
frames()
rails()
far_glow()
cart((-1.45, 1.6, 0.0), (0, 0, math.radians(18)))
crates((1.55, 1.9))
cluster('CrLeft', (-1.95, 0.9, 0.0), 1.3, 'violet')
cluster('CrRight', (1.75, 0.6, 0.0), 1.1, 'blue')
cluster('CrWallL', (-2.0, 3.6, 0.9), 0.8, 'blue')
cluster('CrWallR', (2.0, 4.8, 1.0), 0.8, 'violet')
cluster('CrTop', (0.9, 2.6, 2.95), 0.6, 'violet', light=False)
for i in range(8):
    y = 6 + i * 3.6
    side = rnd.choice((-1, 1))
    cluster(f'CrFar{i}', (side * 2.05, y, rnd.uniform(0.0, 0.8)), 0.7, rnd.choice(('violet', 'blue')), light=(i % 2 == 0))
# a soft warm fill near the camera so the foreground reads
point('Fill', (0, -0.2, 2.4), 200, (1.0, 0.78, 0.55), 1.5)

world = bpy.data.worlds.new('World')
sc.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (0.01, 0.008, 0.012, 1)

cam = link(bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')))
cam.data.lens = 20
cam.location = (0, -1.6, 1.45)
cam.rotation_euler = (math.radians(87), 0, 0)
sc.camera = cam

sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 48
try:
    sc.eevee.shadow_pool_size = '1024'
except Exception as e:
    print('pool', e)
sc.render.resolution_x, sc.render.resolution_y = RW, RH
sc.render.image_settings.file_format = 'PNG'
sc.view_settings.view_transform = 'Standard'
sc.view_settings.exposure = 0.5
try:
    tree = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    sc.compositing_node_group = tree
    rl = tree.nodes.new('CompositorNodeRLayers')
    gl = tree.nodes.new('CompositorNodeGlare')
    for k, v in (('Type', 'Bloom'), ('Glare Type', 'Bloom')):
        if k in gl.inputs:
            gl.inputs[k].default_value = v
    if hasattr(gl, 'glare_type'):
        gl.glare_type = 'BLOOM'
    for k, v in (('Threshold', 1.0), ('Strength', 0.6), ('Size', 0.6)):
        if k in gl.inputs:
            gl.inputs[k].default_value = v
    out = tree.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    go = tree.nodes.new('NodeGroupOutput')
    tree.links.new(rl.outputs['Image'], gl.inputs['Image'])
    tree.links.new(gl.outputs['Image'], go.inputs[0])
    print('bloom on')
except Exception as e:
    print('bloom skipped', e)
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
if BLEND:
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print('rendered', OUT)
