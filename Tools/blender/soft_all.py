"""Every level-1 building in one restyle look, one picture each (the user, 2026-12-26: «покажи мне первый уровень всех зданий в
стиле 11»). Renders only. A part renders every n-th building, so several Blenders can share the work.

    blender --background Blender/Buildings-Size1-Models.blend --python Tools/blender/soft_all.py -- <out> <atlas dir> flat|paint <part> <parts> [Name,Name]
"""
import math
import os
import sys

import bpy
from mathutils import Vector as V

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import soft_mobile as k  # noqa: E402
import soft_buildings as b  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:]
part, parts, only = int(args[3]), int(args[4]), args[5].split(",") if len(args) > 5 else None
sc = bpy.context.scene
old = {o.name[:-6]: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith("1-lvl1")}
old["Fence"] = sum(len(p.vertices) - 2 for p in bpy.data.objects["Fence1-lvl1-Straight"].data.polygons)
for o in sc.objects:
    o.hide_render = True
mt = k.material()
for nd in mt.node_tree.nodes:
    if nd.type == "MIX":
        nd.inputs["B"].default_value = (.8, .73, .84, 1)


def plain(name, c):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value, p.inputs["Roughness"].default_value, p.inputs["Specular IOR Level"].default_value = c, 1, 0
    return m


bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.004))
bpy.context.active_object.data.materials.append(plain("Lawn", (.3, .58, .13, 1)))
bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, -.002))
sea = bpy.context.active_object      # under the bridges and the Shipyard
sea.data.materials.append(plain("Sea", (.12, .58, .86, 1)))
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
sc.eevee.taa_render_samples = 16
cd = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cd)
sc.collection.objects.link(cam)
sc.camera = cam
cd.type = 'ORTHO'
sc.render.resolution_x = sc.render.resolution_y = 480
SEA = dict(Bridge=(.86, 1.02, 0, 0), Drawbridge=(.9, 1.5, 0, 0), Shipyard=(3.6, 2.7, 0, -1.0), Moat=(1, 1, 0, 0))
TURN = dict(Fence=62, Gate=62, FortifiedGate=62, Bridge=62, Drawbridge=62)
jobs = [j for _, group in b.ALL for j in group]
for i, (name, fn, _) in enumerate(jobs):
    if (only and name not in only) or (not only and i % parts != part):
        continue
    try:
        m = fn()
    except Exception as e:
        import traceback
        traceback.print_exc()
        print("Error in", name, e)
        continue
    me = bpy.data.meshes.new(name)
    m.bm.to_mesh(me)
    me.materials.append(mt)
    print("MODEL", name, sum(len(p.vertices) - 2 for p in me.polygons), old.get(name, 0))
    rot = math.radians(TURN.get(name, 0))
    obs = []
    for dy in ((-1, 0, 1) if name in ("Fence", "Moat") else (0,)):      # a run of three
        o = bpy.data.objects.new(name, me)
        o.rotation_euler.z = rot
        o.location = (-math.sin(rot) * dy, math.cos(rot) * dy, 0) if name == "Fence" else (dy, 0, 0)
        sc.collection.objects.link(o)
        obs.append(o)
    bpy.context.view_layer.update()
    w, d, x, y = SEA.get(name, (0, 0, 0, 0))
    sea.scale, sea.rotation_euler.z = (w * (6 if name in ("Bridge", "Drawbridge") else 1) + .001, d * (1 if name != "Bridge" else .8) + .001, 1), rot
    if name in ("Bridge", "Drawbridge"):
        sea.scale = (6, .8 if name == "Bridge" else 1.5, 1)
    sea.location.x, sea.location.y = x, y
    yaw, p = math.radians(-20), math.radians(38)
    right = V((math.cos(yaw), math.sin(yaw), 0))
    fwd = V((math.sin(yaw) * math.cos(p), -math.cos(yaw) * math.cos(p), math.sin(p)))
    up = fwd.cross(right)
    co = [o.matrix_world @ v.co for o in obs for v in me.vertices if v.co.z > -.05]
    a, c = [q.dot(right) for q in co], [q.dot(up) for q in co]
    ctr = right * ((min(a) + max(a)) / 2) + up * ((min(c) + max(c)) / 2)
    cd.ortho_scale = max(max(a) - min(a), max(c) - min(c), 1.1) * 1.24
    cam.location = ctr + fwd * 40 - up * cd.ortho_scale * .045      # room for the name below
    cam.rotation_euler = (-fwd).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(k.OUT, "all_%s_%s.png" % (k.SKIN, name))
    bpy.ops.render.render(write_still=True)
    for o in obs:
        bpy.data.objects.remove(o)
