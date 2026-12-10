"""Concept board for the tower-defence mini-game (the user, 2026-12-10; card Design/features/daily-minigames.md).
v2 after the user's core revision: a SMOOTH road (no corners) from the orc portal (left) to the Town Hall (right);
build places are RUINS (td_towers.build_ruin) the player restores into towers (td_towers, approved round 2); a real
forest and mountains frame the field. Renders the board under the fixed camera and writes where the ruins land on
screen (for the UI overlay, Tools/ui/minigame_td_concept.py). Never saves.

    blender --background <copy of Blender/Buildings-Size1-Models.blend> --python minigame_td_concept.py -- <out.png> <pads.json>
"""
import bpy, sys, math, json, os, random
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit  # noqa: E402
import detail  # noqa: E402
from kit import Builder  # noqa: E402

os.environ.setdefault('TD_KIND', 'ruin')
import td_towers as T  # noqa: E402

out, padsjson = sys.argv[sys.argv.index('--') + 1:][:2]
R = 'D:/Fork/CityBuilding/'
M = R + 'Assets/_Project/Models/'
sc = bpy.context.scene
for o in sc.objects:
    o.hide_render = True
folder = os.path.dirname(bpy.data.filepath)
KIMG = kit.ensure_palette(os.path.join(folder, 'Buildings-Palette.png'))
KMAT = kit.ensure_material(KIMG)
detail.build_material_nodes(KMAT, KIMG, detail.ensure_atlas(os.path.join(folder, detail.ATLAS_FILE)))
IMGS = {}
N = [0]


def kit_obj(b, at, yaw=0.0, scale=1.0):
    N[0] += 1
    me = b.to_mesh(f'TD{N[0]}')
    me.materials.append(KMAT)
    detail.add_layers(me, kit.NAMES, kit.COLS, kit.ROWS)
    o = bpy.data.objects.new(f'TD{N[0]}', me)
    sc.collection.objects.link(o)
    o.location = Vector(at)
    o.rotation_euler[2] = math.radians(yaw)
    o.scale = (scale, scale, scale)
    return o


def palette(path):
    if path not in IMGS:
        IMGS[path] = bpy.data.images.load(M + 'Palette/' + path)
    return IMGS[path]


def place(fbx, at, yaw=0.0, scale=1.0, pal='BuildingsPalette.png'):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=M + fbx)
    new = [o for o in bpy.data.objects if o not in before]
    img = palette(pal)
    for o in new:
        if o.type != 'MESH':
            continue
        mats = []
        for s in o.material_slots:
            m = bpy.data.materials.new('Imp')
            m.use_nodes = True
            nt = m.node_tree
            bs = nt.nodes.get('Principled BSDF')
            tx = nt.nodes.new('ShaderNodeTexImage')
            tx.image = img
            tx.interpolation = 'Closest'
            nt.links.new(tx.outputs[0], bs.inputs['Base Color'])
            bs.inputs['Roughness'].default_value = 0.9
            s.material = m
    for r in [o for o in new if o.parent is None]:
        r.location = Vector(at)
        r.rotation_euler[2] += math.radians(yaw)
        r.scale = r.scale * scale
    return new


def mesh(name, verts, faces, colour):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    o = bpy.data.objects.new(name, me)
    sc.collection.objects.link(o)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = colour
    m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
    me.materials.append(m)
    return o


# the ground
mesh('Ground', [(-40, -25, 0), (40, -25, 0), (40, 45, 0), (-40, 45, 0)], [(0, 1, 2, 3)], (0.22, 0.42, 0.09, 1))

# the road: a Catmull-Rom spline through the control points, sampled into a smooth ribbon
CTRL = [(-13.5, 4.0), (-11, 4.0), (-7.5, 4.6), (-5.2, 1.0), (-6.4, -3.4), (-2.4, -5.0), (1.4, -2.2), (0.4, 2.6),
        (4.2, 5.0), (8.0, 2.4), (7.6, -2.2), (9.8, -3.6), (10.8, -3.6)]


def spline(pts, steps=24):
    p = [Vector(pts[0]) * 2 - Vector(pts[1])] + [Vector(q) for q in pts] + [Vector(pts[-1]) * 2 - Vector(pts[-2])]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(steps):
            t = k / steps
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t +
                              (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t))
    out.append(Vector(pts[-1]))
    return out


ROAD = spline(CTRL)
HALF = 0.9


def ribbon(name, half, z, colour):
    verts, faces = [], []
    for i, p in enumerate(ROAD):
        a, b = ROAD[max(0, i - 1)], ROAD[min(len(ROAD) - 1, i + 1)]
        d = (b - a).normalized()
        n = Vector((-d.y, d.x))
        verts += [(p.x + n.x * half, p.y + n.y * half, z), (p.x - n.x * half, p.y - n.y * half, z)]
        if i:
            faces.append((2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i))
    return mesh(name, verts, faces, colour)


ribbon('RoadEdge', HALF + 0.14, 0.015, (0.48, 0.36, 0.2, 1))
ribbon('Road', HALF, 0.02, (0.66, 0.5, 0.29, 1))


def road_dist(x, y):
    q = Vector((x, y))
    return min((q - p).length for p in ROAD)


# the ruins (build places); towers restored on some
RUINS = [(-8.8, 7.0), (-2.6, 2.0), (-9.0, -1.2), (-4.0, -7.6), (4.0, 1.4), (-2.0, -1.6), (3.6, 7.6), (11.0, 2.2),
         (4.8, -2.6), (10.0, -7.2)]
for i, (x, y) in enumerate(RUINS):  # keep each clear of the road
    for _ in range(40):
        if road_dist(x, y) >= 2.1:
            break
        q = Vector((x, y))
        p = min(ROAD, key=lambda r: (q - r).length)
        d = (q - p).normalized() if (q - p).length > 1e-3 else Vector((0, 1))
        x, y = (p + d * 2.15).x, (p + d * 2.15).y
    RUINS[i] = (x, y)
TOWERS = {1: ('archer', 1), 2: ('cannon', 1), 4: ('archer', 2), 6: ('mage', 2), 7: ('cannon', 2), 8: ('ballista', 1)}
BUILD = {'archer': T.build_archer, 'cannon': T.build_cannon, 'mage': T.build_mage, 'ballista': T.build_ballista}
S = 1.75
for i, (x, y) in enumerate(RUINS):
    if i in TOWERS:
        kind, lvl = TOWERS[i]
        kit_obj(BUILD[kind](lvl), (x, y, 0), 0, S)
    else:
        kit_obj(T.build_ruin(1 + i % 3), (x, y, 0), 37 * i, S)

# the orc portal (left) and the Town Hall (right)
place('Orcs/OrcPortal1-lvl1.fbx', (-14.2, 4.0, 0), -90, 1.0, 'OrcPalette.png')
place('Buildings/Castle1-lvl1.fbx', (12.6, -3.6, 0), 90, 0.9)

# orcs on the road
ORCS = [('Orcs/OrcGrunt.fbx', 0.07), ('Orcs/OrcGrunt.fbx', 0.1), ('Orcs/OrcThrower.fbx', 0.14), ('Orcs/OrcGrunt.fbx', 0.22),
        ('Orcs/OrcBrute.fbx', 0.31), ('Orcs/OrcGrunt.fbx', 0.36), ('Orcs/OrcChief.fbx', 0.5), ('Orcs/OrcGrunt.fbx', 0.55),
        ('Orcs/OrcGrunt-lvl2.fbx', 0.6)]
for f, t in ORCS:
    i = int(t * (len(ROAD) - 2))
    p, d = ROAD[i], ROAD[i + 1] - ROAD[i]
    place(f, (p.x, p.y, 0.02), math.degrees(math.atan2(d.x, -d.y)), 1.6, 'OrcPalette.png')

# the frame: a dense forest round the field, mountains behind
random.seed(7)
TREES = ['Buildings/DecTree1-lvl1.fbx', 'Buildings/DecTree1-lvl2.fbx', 'Buildings/DecTree1-lvl1.fbx', 'Buildings/DecBush1-lvl1.fbx']


def in_field(x, y):
    # the open field the forest must not enter: the play area round the road and the ruins
    if road_dist(x, y) < 2.4:
        return True
    if min((Vector((x, y)) - Vector(r)).length for r in RUINS) < 2.0:
        return True
    return -12.5 < x < 12.5 and -8.8 < y < 9.6 and not (abs(x) > 11.0 and abs(y) > 7.5)


spots = []
for _ in range(20000):
    x, y = random.uniform(-24, 24), random.uniform(-14, 14)
    if in_field(x, y):
        continue
    if x < -12 and abs(y - 4.0) < 2.6 or x > 10 and abs(y + 3.6) < 4.2:
        continue  # keep the portal and the hall clear
    if any((Vector((x, y)) - s).length < 1.05 for s in spots):
        continue
    spots.append(Vector((x, y)))
    if len(spots) >= 520:
        break
fb = Builder()
for k, s in enumerate(spots):
    sz = random.uniform(0.85, 1.35)
    if k % 3:
        # a fir: a trunk and three stacked cones
        fb.cylinder(s.x, s.y, 0, 0.5 * sz, 0.12 * sz, 'wood_dark', sides=6)
        for j, (z0, r) in enumerate(((0.35, 0.75), (0.95, 0.58), (1.5, 0.4))):
            fb.pyramid(s.x, s.y, z0 * sz, r * sz, r * sz, (z0 + 0.9) * sz, 'leaf' if (k + j) % 2 else 'grass_dark',
                       sides=7, rot_deg=k * 23 + j * 15)
    else:
        # a round leafy tree
        fb.cylinder(s.x, s.y, 0, 0.7 * sz, 0.13 * sz, 'wood_mid', sides=6)
        fb.ball(s.x, s.y, 0.5 * sz, 0.7 * sz, 1.2 * sz, 'leaf', sides=7)
kit_obj(fb, (0, 0, 0))
# a few loose bushes and stones inside the field
for (x, y) in ((-10.5, 1.5), (6.5, -6.0), (-6.5, 8.2), (8.6, 7.6), (1.8, -7.6), (-11.5, -5.5)):
    if road_dist(x, y) > 2:
        fb2 = Builder()
        fb2.ball(x, y, 0, 0.45, 0.6, 'leaf', sides=7)
        fb2.ball(x + 0.35, y + 0.1, 0, 0.3, 0.4, 'grass_dark', sides=6)
        kit_obj(fb2, (0, 0, 0))

mb = Builder()
for k in range(26):
    x = -34 + k * 2.7 + random.uniform(-0.8, 0.8)
    y = 13.2 + random.uniform(-0.5, 1.5) + abs(x) * 0.05
    h = random.uniform(3.2, 6.0)
    r = random.uniform(3.2, 5.0)
    mb.crag(x, y, r, r * 0.8, h, 'stone_mid', top='white' if h > 5.0 else 'stone_light', sides=7, rot_deg=k * 13,
            taper=0.32, lean=(random.uniform(-0.6, 0.6), 0), seed=k)
for side in (-1, 1):
    for k in range(7):
        x = side * (21 + random.uniform(-1, 2))
        y = -2 + k * 2.8
        h = random.uniform(4, 7.5)
        mb.crag(x, y, 3.6, 3.2, h, 'stone_mid', top='grass' if h < 5.5 else 'stone_light', sides=7, rot_deg=k * 17,
                taper=0.35, seed=40 + k + (side > 0) * 10)
kit_obj(mb, (0, 0, 0))

# light, sky, camera: fixed, from the front and above
sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
sc.collection.objects.link(sun)
w = sc.world or bpy.data.worlds.new('W')
sc.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.62, 0.78, 0.95, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 0.8
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 33
look = Vector((0, 1.0, 0))
pitch = math.radians(50)
cam.location = look + Vector((0, -math.cos(pitch), math.sin(pitch))) * 31
cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
pads = []
for x, y in RUINS:
    v = world_to_camera_view(sc, cam, Vector((x, y, 0.3)))
    pads.append([round(v.x * 1920), round((1 - v.y) * 1080)])
hall = world_to_camera_view(sc, cam, Vector((12.6, -3.6, 2.5)))
portal = world_to_camera_view(sc, cam, Vector((-14.2, 4.0, 2.0)))
chief = ROAD[int(0.5 * (len(ROAD) - 2))]
cv = world_to_camera_view(sc, cam, Vector((chief.x, chief.y, 1.8)))
json.dump({'pads': pads, 'empty': [i for i in range(len(RUINS)) if i not in TOWERS],
           'hall': [round(hall.x * 1920), round((1 - hall.y) * 1080)],
           'portal': [round(portal.x * 1920), round((1 - portal.y) * 1080)],
           'chief': [round(cv.x * 1920), round((1 - cv.y) * 1080)]}, open(padsjson, 'w'))
print('PADS', pads)
