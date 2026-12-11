"""Concept render for mini-game 3 «Морской забег» (2026-12-11): the camera behind our war ship sailing forward on three
lanes; reefs and rocks, a red circle where a shore cannonball will land, a sea serpent across two lanes, gold chests; a
shore with a cannon tower on each side. Low-poly faceted sea in the game's look. The HUD is drawn over it afterwards by
Tools/ui/minigame_searun_concept.py.

    blender.exe --background --python Tools/blender/searun_concept.py -- <out.png> [width height]
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else 'searun.png'
RW = int(argv[1]) if len(argv) > 1 else 1920
RH = int(argv[2]) if len(argv) > 2 else 1080
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
rnd = random.Random(5)
LANE = 2.6

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def srgb(r, g, b):
    def lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b))


def mat(name, colour, rough=0.8, emit=None, strength=0.0, metal=0.0, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*srgb(*colour), 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metal
    p.inputs['Alpha'].default_value = alpha
    if emit:
        p.inputs['Emission Color'].default_value = (*srgb(*emit), 1)
        p.inputs['Emission Strength'].default_value = strength
    return m


SEA = [mat(f'Sea{i}', c, 0.25) for i, c in enumerate(((46, 154, 206), (43, 149, 202), (49, 158, 209), (44, 151, 204)))]
FOAM = mat('Foam', (235, 248, 255), 0.6)
ROCK = [mat(f'Rock{i}', c) for i, c in enumerate(((120, 112, 104), (100, 94, 90), (136, 126, 114)))]
GRASS = [mat(f'Grass{i}', c) for i, c in enumerate(((96, 168, 70), (84, 150, 60), (110, 180, 80)))]
SAND = mat('Sand', (230, 206, 150))
WOOD = mat('Wood', (130, 84, 44))
GOLD = mat('Gold', (250, 200, 60), 0.3, metal=0.8, emit=(255, 190, 60), strength=0.6)
RED = mat('Danger', (230, 40, 30), 0.5, emit=(255, 40, 20), strength=2.5)
SERP = [mat('Serpent', (60, 150, 110), 0.5), mat('SerpentBelly', (220, 200, 120), 0.6)]
IRON = mat('Iron', (70, 70, 76), 0.5, metal=0.6)


def link(o):
    sc.collection.objects.link(o)
    return o


def mesh_obj(name, bm, mats, scatter=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = False
        if scatter:
            p.material_index = rnd.randrange(len(mats))
    return link(bpy.data.objects.new(name, me))


def lump(name, at, r, mats, squash=0.8):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    for v in bm.verts:
        v.co *= 1 + rnd.uniform(-0.25, 0.25)
        v.co.z *= squash
    o = mesh_obj(name, bm, mats)
    o.location = at
    o.rotation_euler = (0, 0, rnd.uniform(0, 6.3))
    return o


def box(name, half, at, m, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * half[0], v.co.y * half[1], v.co.z * half[2]))
    o = mesh_obj(name, bm, [m], False)
    o.location = at
    o.rotation_euler = rot
    return o


# the sea: a faceted grid with small random waves
bm = bmesh.new()
bmesh.ops.create_grid(bm, x_segments=110, y_segments=170, size=1.0)
for v in bm.verts:
    v.co = Vector((v.co.x * 40, 70 + v.co.y * 80, rnd.uniform(-0.08, 0.08)))
mesh_obj('Sea', bm, SEA)


def shore(side):
    """A green-topped cliff coast along one side, with a sandy strip at the water."""
    for k in range(18):
        y = -6 + k * 7 + rnd.uniform(-1, 1)
        x = side * (11.0 + rnd.uniform(0, 2.5))
        lump(f'Cliff{side}{k}', (x, y, 0.2), rnd.uniform(3.0, 4.6), ROCK, 0.9)
        lump(f'Top{side}{k}', (x + side * 0.8, y, 2.6), rnd.uniform(2.6, 3.6), GRASS, 0.45)
        lump(f'Sand{side}{k}', (side * 9.2, y + 2, -0.3), rnd.uniform(1.4, 2.2), [SAND], 0.3)
        if rnd.random() < 0.5:
            tree(f'Tree{side}{k}', (x + side * 1.0, y + rnd.uniform(-2, 2), 4.2))


def tree(name, at):
    box(name + '_t', (0.15, 0.15, 0.7), (at[0], at[1], at[2] + 0.6), WOOD)
    lump(name + '_c', (at[0], at[1], at[2] + 1.8), 1.0, GRASS, 1.1)


def tower(at):
    """A shore cannon tower: stone drum, crenels, a cannon pointing at the lanes."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=1.3, depth=3.2, location=(at[0], at[1], at[2] + 1.6))
    t = bpy.context.active_object
    t.data.materials.append(ROCK[2])
    for i in range(8):
        a = i * math.pi / 4
        box(f'Cren{i}', (0.28, 0.28, 0.3), (at[0] + 1.2 * math.cos(a), at[1] + 1.2 * math.sin(a), at[2] + 3.5), ROCK[0])
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.22, depth=1.6, location=(at[0] - 1.2, at[1] - 0.3, at[2] + 2.9),
                                        rotation=(0, math.radians(80), math.radians(10)))
    bpy.context.active_object.data.materials.append(IRON)


def ship():
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', '_Project', 'Models', 'Ships', 'ShipWar.fbx'))
    pal = bpy.data.images.load(os.path.join(ROOT, 'Blender', 'Buildings-Palette.png'))
    for o in list(bpy.context.selected_objects):
        if o.type != 'MESH':
            continue
        m = bpy.data.materials.new('ShipPalette')
        m.use_nodes = True
        nt = m.node_tree
        tex = nt.nodes.new('ShaderNodeTexImage')
        tex.image = pal
        tex.interpolation = 'Closest'
        nt.links.new(tex.outputs['Color'], nt.nodes['Principled BSDF'].inputs['Base Color'])
        nt.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.8
        o.data.materials.clear()
        o.data.materials.append(m)
        o.location = (0, 0, 0.05)
        o.rotation_euler = (math.radians(90), 0, 0)
        return o


def wake(x):
    for i in range(14):
        y = -1.8 - i * 0.7
        for side in (-1, 1):
            lump(f'Wake{i}{side}', (x + side * (0.5 + i * 0.09), y, -0.02), 0.28 + i * 0.02, [FOAM], 0.15)


def chest(name, at):
    box(name, (0.42, 0.3, 0.28), (at[0], at[1], 0.2), WOOD, (0, 0, 0.3))
    box(name + '_lid', (0.44, 0.32, 0.1), (at[0], at[1], 0.55), GOLD, (0, 0, 0.3))
    box(name + '_band', (0.45, 0.06, 0.3), (at[0], at[1], 0.25), GOLD, (0, 0, 0.3))
    l = bpy.data.lights.new(name + '_l', 'POINT')
    l.energy, l.color = 15, (1.0, 0.8, 0.3)
    link(bpy.data.objects.new(name + '_l', l)).location = (at[0], at[1] - 0.6, 1.2)
    for k in range(5):
        lump(f'{name}_ring{k}', (at[0] + 0.7 * math.cos(k * 1.26), at[1] + 0.7 * math.sin(k * 1.26), 0), 0.18, [FOAM], 0.15)


def danger(at):
    bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.09, major_segments=32, location=(at[0], at[1], 0.12))
    bpy.context.active_object.data.materials.append(RED)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.45, minor_radius=0.07, major_segments=24, location=(at[0], at[1], 0.12))
    bpy.context.active_object.data.materials.append(RED)
    # the ball falling onto it
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.35, location=(at[0] + 0.5, at[1] + 0.5, 4.5))
    bpy.context.active_object.data.materials.append(IRON)


def serpent(y):
    """Humps of a sea serpent arching out of the water across the left and middle lanes."""
    for i, x in enumerate((-LANE * 1.3, -LANE * 0.65, 0.0, LANE * 0.45)):
        bpy.ops.mesh.primitive_torus_add(major_radius=1.1, minor_radius=0.42, major_segments=14, minor_segments=7,
                                         location=(x, y, 0.0), rotation=(math.radians(90), 0, 0))
        o = bpy.context.active_object
        o.data.materials.append(SERP[0])
        for p in o.data.polygons:
            p.use_smooth = False
    # the head rising at the right end, the tail at the left
    lump('SerpHead', (LANE * 0.9, y, 1.5), 0.8, [SERP[0]], 1.0)
    lump('SerpJaw', (LANE * 1.25, y - 0.2, 1.0), 0.35, [SERP[1]], 0.6)
    for side in (-1, 1):
        box(f'Eye{side}', (0.08, 0.08, 0.08), (LANE * 1.15, y - 0.45 + side * 0.15, 1.45), mat('Eye', (255, 230, 60), 0.3, emit=(255, 220, 40), strength=3))


shore(-1)
shore(1)
tower((9.0, 22, 0.6))
tower((-9.2, 30, 0.6))
s = ship()
wake(0)
for i, (lane, y) in enumerate(((-1, 9), (1, 14), (0, 22), (1, 34), (-1, 40), (0, 48))):
    lump(f'Reef{i}', (lane * LANE, y, -0.2), rnd.uniform(0.8, 1.2), ROCK, 0.7)
    for k in range(3):
        lump(f'Reef{i}_{k}', (lane * LANE + rnd.uniform(-0.8, 0.8), y + rnd.uniform(-0.8, 0.8), -0.1), 0.4, ROCK, 0.6)
chest('Chest1', (1 * LANE, 6))
chest('Chest2', (0, 15))
chest('Chest3', (-1 * LANE, 27))
danger((-1 * LANE, 17))
serpent(30)
# faint lane marks: rows of foam dots between lanes
for side in (-0.5, 0.5):
    for k in range(30):
        lump(f'Mark{side}{k}', (side * LANE, 2 + k * 1.6, 0.0), 0.16, [FOAM], 0.2)

sun = link(bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')))
sun.data.energy = 3.2
sun.rotation_euler = (math.radians(50), math.radians(15), math.radians(-30))
world = bpy.data.worlds.new('World')
sc.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (*srgb(150, 205, 240), 1)
world.node_tree.nodes['Background'].inputs[1].default_value = 0.9

cam = link(bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')))
# the sandbox camera (the user, 2026-12-11): 50 degrees of pitch, yaw 0, vertical FOV 60, looking down at the ship
cam.data.sensor_fit = 'VERTICAL'
cam.data.angle = math.radians(60)
DIST, PITCH = 22.0, math.radians(50)
look = Vector((0, 8.0, 0))
cam.location = look + Vector((0, -DIST * math.cos(PITCH), DIST * math.sin(PITCH)))
cam.rotation_euler = (math.radians(90) - PITCH, 0, 0)
sc.camera = cam
sc.render.engine = 'BLENDER_EEVEE'
sc.eevee.taa_render_samples = 32
try:
    sc.eevee.shadow_pool_size = '1024'
except Exception:
    pass
sc.render.resolution_x, sc.render.resolution_y = RW, RH
sc.render.image_settings.file_format = 'PNG'
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print('rendered', OUT)
