"""Concept board for the tower-defence mini-game (the user, 2026-12-10; card Design/features/daily-minigames.md):
one road from the orc portal (left) to the village gate (right), stone build pads along it, towers on some, orcs on the
road; the game's own models. Renders the 3D board under the fixed camera and writes where the pads land on screen
(for the UI overlay, Tools/ui/minigame_td_concept.py). Never saves.

    blender --background --factory-startup --python minigame_td_concept.py -- <out.png> <pads.json>
"""
import bpy, sys, math, json, os
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

out, padsjson = sys.argv[sys.argv.index('--') + 1:][:2]
R = 'D:/Fork/CityBuilding/'
M = R + 'Assets/_Project/Models/'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
IMGS = {}


def palette(path):
    if path not in IMGS:
        IMGS[path] = bpy.data.images.load(M + 'Palette/' + path)
    return IMGS[path]


def place(fbx, at, yaw=0.0, scale=1.0, pal='BuildingsPalette.png'):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx if ':' in fbx else M + fbx)
    new = [o for o in bpy.data.objects if o not in before]
    img = palette(pal)
    for o in new:
        if o.type != 'MESH':
            continue
        for s in o.material_slots:
            m = s.material
            if m is None or m.get('done'):
                continue
            m['done'] = 1
            m.use_nodes = True
            nt = m.node_tree
            bs = nt.nodes.get('Principled BSDF')
            tx = nt.nodes.new('ShaderNodeTexImage')
            tx.image = img
            tx.interpolation = 'Closest'
            nt.links.new(tx.outputs[0], bs.inputs['Base Color'])
            bs.inputs['Roughness'].default_value = 0.9
    roots = [o for o in new if o.parent is None]
    for r in roots:
        r.location = Vector(at)
        r.rotation_euler[2] += math.radians(yaw)
        r.scale = r.scale * scale
    return roots


def flat(name, verts_xy, z, colour):
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x, y, z) for x, y in verts_xy], [], [list(range(len(verts_xy)))])
    o = bpy.data.objects.new(name, me)
    sc.collection.objects.link(o)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = colour
    m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
    me.materials.append(m)
    return o


def disc(name, x, y, r, z, colour, n=20):
    return flat(name, [(x + r * math.cos(2 * math.pi * i / n), y + r * math.sin(2 * math.pi * i / n)) for i in range(n)], z, colour)


# the ground
flat('Ground', [(-30, -20), (30, -20), (30, 25), (-30, 25)], 0, (0.22, 0.42, 0.09, 1))
# the road: a polyline, drawn as quads
PATH = [(-11.5, 3.5), (-7, 3.5), (-5, 0.5), (-6, -3.5), (-1.5, -4.5), (1.5, -1), (0.5, 3.5), (5, 4.5), (7.5, 1), (7, -3), (10.9, -3.5)]
HALF = 0.85
for i in range(len(PATH) - 1):
    a, b = Vector(PATH[i]), Vector(PATH[i + 1])
    d = (b - a).normalized()
    n = Vector((-d.y, d.x)) * HALF
    flat(f'Road{i}', [tuple(a + n - d * 0.5), tuple(a - n - d * 0.5), tuple(b - n + d * 0.5), tuple(b + n + d * 0.5)], 0.02, (0.62, 0.46, 0.25, 1))
for i, p in enumerate(PATH):
    disc(f'Joint{i}', p[0], p[1], HALF, 0.021, (0.62, 0.46, 0.25, 1))

# the build pads (stone discs); towers on some
PADS = [(-8.5, 6), (-3, 2.5), (-8.5, -1.5), (-3.5, -7), (3.5, 1.5), (-1.5, 1), (3, 6.5), (10, 3), (4.5, -2.5), (9.5, -6)]
for i, (x, y) in enumerate(PADS):
    disc(f'PadRim{i}', x, y, 1.15, 0.03, (0.30, 0.27, 0.24, 1))
    disc(f'Pad{i}', x, y, 0.95, 0.04, (0.50, 0.47, 0.42, 1))
TOWERS = {1: 'Buildings/Tower1-lvl1.fbx', 2: 'Buildings/FortifiedTower1-lvl1.fbx', 4: 'Buildings/Tower1-lvl3.fbx',
          6: 'Buildings/Tower1-lvl2.fbx', 7: 'Buildings/FortifiedTower1-lvl2.fbx'}
for k, f in TOWERS.items():
    place(f, (PADS[k][0], PADS[k][1], 0.04), 180, 0.72 if 'Fortified' in f else 1.0)
place('Soldiers/SiegeBallista.fbx', (PADS[8][0], PADS[8][1], 0.04), 210, 1.6)

# the orc portal (left) and the village (right)
place('Orcs/OrcPortal1-lvl1.fbx', (-12.6, 3.5, 0), -90, 1.0, 'OrcPalette.png')
place('Buildings/Gate1-lvl2.fbx', (11.6, -3.5, 0), 0)
place('Buildings/Hovel1-lvl1.fbx', (12.6, 0.2, 0), 180)
place('Buildings/Cottage1-lvl1.fbx', (12.4, -7.0, 0), 180)

# orcs on the road
ORCS = [('Orcs/OrcGrunt.fbx', 0.5), ('Orcs/OrcGrunt.fbx', 0.8), ('Orcs/OrcThrower.fbx', 1.25), ('Orcs/OrcGrunt.fbx', 2.3),
        ('Orcs/OrcBrute.fbx', 3.4), ('Orcs/OrcGrunt.fbx', 3.9), ('Orcs/OrcChief.fbx', 5.5), ('Orcs/OrcGrunt.fbx', 6.1), ('Orcs/OrcGrunt-lvl2.fbx', 6.6)]
for f, t in ORCS:
    i = int(t)
    a, b = Vector(PATH[i]), Vector(PATH[i + 1])
    p = a.lerp(b, t - i)
    d = b - a
    place(f, (p.x, p.y, 0.02), math.degrees(math.atan2(d.x, -d.y)), 1.6, 'OrcPalette.png')

# scenery round the edge
import random
random.seed(4)
TREES = ['Buildings/DecTree1-lvl1.fbx', 'Buildings/DecTree1-lvl2.fbx', 'Buildings/DecBush1-lvl1.fbx']
STONES = ['Terrain/Stone%d.fbx' % k for k in (1, 2, 3, 4)]
spots = []
for _ in range(400):
    x, y = random.uniform(-16, 16), random.uniform(-9, 12)
    if min((Vector((x, y)) - Vector(p)).length for p in PATH) < 2.2: continue
    if min((Vector((x, y)) - Vector(p)).length for p in PADS) < 2.0: continue
    if abs(x) > 10 and abs(y - (3.5 if x < 0 else -3.5)) < 5: continue
    if any((Vector((x, y)) - s).length < 1.6 for s in spots): continue
    spots.append(Vector((x, y)))
    if len(spots) >= 46: break
for k, s in enumerate(spots):
    if k % 5 == 4:
        place(random.choice(STONES), (s.x, s.y, 0), random.uniform(0, 360), random.uniform(0.8, 1.1), 'TerrainPalette.png')
    else:
        place(random.choice(TREES), (s.x, s.y, 0), random.uniform(0, 360), random.uniform(0.9, 1.2))

# light, sky, camera: fixed, from the front and above (the game's 50 degrees)
sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
sun.data.energy = 3.2
sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
sc.collection.objects.link(sun)
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.82, 0.9, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 38
look = Vector((0, -0.6, 0))
pitch = math.radians(52)
cam.location = look + Vector((0, -math.cos(pitch), math.sin(pitch))) * 30
cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
pads = []
for x, y in PADS:
    v = world_to_camera_view(sc, cam, Vector((x, y, 0.04)))
    pads.append([round(v.x * 1920), round((1 - v.y) * 1080)])
json.dump({'pads': pads, 'empty': [i for i in range(len(PADS)) if i not in TOWERS and i != 8]}, open(padsjson, 'w'))
