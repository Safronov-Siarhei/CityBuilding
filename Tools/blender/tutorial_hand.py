"""The mini-games' tutorial hand (2026-12-11, the user disliked the flat drawn one): a soft cartoon hand pointing with
the index finger, built from subdivided primitives, an ink outline by an inverted hull, rendered transparent.

    blender --background --python Tools/blender/tutorial_hand.py -- <out_dir>
writes Hand_Glove.png (white glove with a cuff) and Hand_Skin.png (bare hand, warm skin), 512x512, fingertip up."""
import math
import os
import sys

import bpy
from mathutils import Vector

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else '.'


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, colour, rough=0.55):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*colour, 1)
    b.inputs['Roughness'].default_value = rough
    return m


def blob(name, loc, scale, rot=(0, 0, 0), m=None, level=2):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    sd = o.modifiers.new('sd', 'SUBSURF')
    sd.levels = sd.render_levels = level
    bpy.ops.object.shade_smooth()
    if m:
        o.data.materials.append(m)
    return o


def capsule(name, a, b, r, m):
    """A finger segment from a to b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=r, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = d.to_track_quat('Z', 'Y')
    o.name = name
    o.data.materials.append(m)
    bpy.ops.object.shade_smooth()
    for p in (a, b):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=p, segments=20, ring_count=12)
        s = bpy.context.object
        s.data.materials.append(m)
        bpy.ops.object.shade_smooth()
    return o


def hand(glove):
    skin = mat('Skin', (0.9, 0.89, 0.88) if glove else (0.98, 0.72, 0.56), 0.45 if glove else 0.6)
    # palm: a soft rounded block, fingers point +Z
    blob('Palm', (0.04, 0, 0.02), (0.8, 0.42, 0.82), m=skin)
    # index finger, straight up
    capsule('Index', (-0.2, 0, 0.2), (-0.2, 0, 1.4), 0.2, skin)
    # middle, ring, little: curled into the palm (two segments each, knuckles forward)
    for i, x in enumerate((0.08, 0.32, 0.53)):
        r = 0.18 - i * 0.014
        top = 0.62 - i * 0.04
        capsule(f'F{i}a', (x, 0.0, top - 0.1), (x, -0.26, top + 0.06), r, skin)
        capsule(f'F{i}b', (x, -0.26, top + 0.06), (x, -0.36, top - 0.22), r, skin)
    # thumb: across the front of the palm
    capsule('ThumbA', (-0.55, -0.05, -0.15), (-0.5, -0.28, 0.12), 0.17, skin)
    capsule('ThumbB', (-0.5, -0.28, 0.12), (-0.18, -0.36, 0.2), 0.155, skin)
    if glove:
        cuff = mat('Cuff', (0.78, 0.76, 0.74), 0.5)
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.5, depth=0.32, location=(0.04, 0, -0.52))
        c = bpy.context.object
        c.scale = (1.0, 0.7, 1.0)
        c.data.materials.append(cuff)
        bpy.ops.object.shade_smooth()
        bev = c.modifiers.new('b', 'BEVEL')
        bev.width, bev.segments = 0.08, 4
        # glove stitch lines on the back: three dark ribs
        ink = mat('Stitch', (0.75, 0.73, 0.7))
        for x in (-0.05, 0.18, 0.4):
            blob('Rib', (x, 0.27, 0.0), (0.025, 0.02, 0.28), m=ink, level=1)
    else:
        # wrist
        capsule('Wrist', (0.04, 0, -0.4), (0.04, 0, -0.95), 0.36, skin)
        nail = mat('Nail', (1.0, 0.86, 0.8), 0.3)
        blob('Nail', (-0.2, -0.16, 1.36), (0.11, 0.05, 0.13), m=nail)


def outline():
    ink = bpy.data.materials.new('Ink')
    ink.use_nodes = True
    ink.use_backface_culling = True
    b = ink.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (0.23, 0.14, 0.06, 1)
    b.inputs['Roughness'].default_value = 1
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        o.data.materials.append(ink)
        s = o.modifiers.new('ol', 'SOLIDIFY')
        s.thickness = 0.045
        s.offset = 1
        s.use_flip_normals = True
        s.material_offset = len(o.data.materials) - 1


def scene(path):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in
                                                                       bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = 512
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('W')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.8, 0.8, 0.85, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
    sc.world = w
    # the hand leans a little (fingertip up-left), seen from the front-right
    root = bpy.data.objects.new('Root', None)
    sc.collection.objects.link(root)
    for o in list(bpy.data.objects):
        if o.type == 'MESH':
            o.parent = root
    root.rotation_euler = (math.radians(8), math.radians(-14), math.radians(-12))
    bpy.ops.object.camera_add(location=(1.6, -6.5, 0.55))
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 3.3
    cam.rotation_euler = (math.radians(90), 0, math.radians(14))
    sc.camera = cam
    bpy.ops.object.light_add(type='SUN', location=(0, 0, 5))
    sun = bpy.context.object
    sun.rotation_euler = (math.radians(50), math.radians(-25), math.radians(20))
    sun.data.energy = 3.2
    sun.data.use_shadow = False
    bpy.ops.object.light_add(type='SUN', location=(0, 0, 5))
    fill = bpy.context.object
    fill.rotation_euler = (math.radians(70), math.radians(40), math.radians(-120))
    fill.data.energy = 1.0
    fill.data.use_shadow = False
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


for glove, name in ((True, 'Hand_Glove.png'), (False, 'Hand_Skin.png')):
    clear()
    hand(glove)
    outline()
    scene(os.path.join(OUT, name))
    print('rendered', name)
