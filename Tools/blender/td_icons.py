"""Icons of the tower-defence mini-game's towers (the wheel, the menu button): each kind's level 1 at the game's view,
transparent background, 256 px -> Assets/_Project/UI/MiniGame/Tower_<Kind>.png.

    blender --background <copy of Blender/Buildings-Size1-Models.blend> --python td_icons.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import detail  # noqa: E402
import kit  # noqa: E402
from mathutils import Vector  # noqa: E402

os.environ.setdefault('TD_KIND', 'ruin')
import td_towers as T  # noqa: E402

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'UI', 'MiniGame')
folder = os.path.dirname(bpy.data.filepath)
img = kit.ensure_palette(os.path.join(folder, 'Buildings-Palette.png'))
mat = kit.ensure_material(img)
detail.build_material_nodes(mat, img, detail.ensure_atlas(os.path.join(folder, detail.ATLAS_FILE)))
sc = bpy.context.scene
for o in sc.objects:
    o.hide_render = True
sun = bpy.data.objects.new('IconSun', bpy.data.lights.new('IconSun', 'SUN'))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
sc.collection.objects.link(sun)
world = sc.world or bpy.data.worlds.new('W')
sc.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (0.8, 0.85, 0.95, 1)
world.node_tree.nodes['Background'].inputs[1].default_value = 0.7
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
sc.render.film_transparent = True
sc.render.resolution_x = sc.render.resolution_y = 256
sc.view_settings.view_transform = 'Standard'
cam = bpy.data.objects.new('IconCam', bpy.data.cameras.new('IconCam'))
cam.data.type = 'ORTHO'
sc.collection.objects.link(cam)
sc.camera = cam
for kind, build in (('Archer', T.build_archer), ('Cannon', T.build_cannon), ('Mage', T.build_mage), ('Ballista', T.build_ballista)):
    me = build(1).to_mesh('Icon' + kind)
    me.materials.append(mat)
    detail.add_layers(me, kit.NAMES, kit.COLS, kit.ROWS)
    o = bpy.data.objects.new('Icon' + kind, me)
    sc.collection.objects.link(o)
    h = max(v.co.z for v in me.vertices)
    look = Vector((0, 0, h * 0.45))
    p, y = math.radians(35), math.radians(-30)
    cam.location = look + Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * 10
    cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.ortho_scale = max(1.55, h * 1.15)
    sc.render.filepath = os.path.join(OUT, f'Tower_{kind}.png')
    bpy.ops.render.render(write_still=True)
    o.hide_render = True
    print('ICON', sc.render.filepath)
