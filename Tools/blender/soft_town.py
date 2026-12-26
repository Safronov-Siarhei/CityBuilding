"""Styles 5 and 11 on a real map (the user, 2026-12-26: «больше разных зданий в стиле 5 и 11 и покажи сравнение на карте»).
Eleven building kinds on Map 3's start meadow, the same town, light and camera for every look. Renders only, saves nothing.

    blender --background Blender/Map-3-Summer.blend --python Tools/blender/soft_town.py -- <out> <atlas dir> paint|flat|old
"""
import csv
import math
import os
import sys

import bpy
from mathutils import Vector as V

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import soft_mobile as k  # noqa: E402
from soft_buildings import castle, church, barracks, cottage, warehouse, tavern, well, farm  # noqa: E402

OUT, SKIN = k.OUT, k.SKIN
sc = bpy.context.scene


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
