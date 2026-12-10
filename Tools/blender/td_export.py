"""Exports the tower-defence mini-game's models (approved 2026-12-10, td_towers.py) as FBX for Unity:
Models/MiniGame/Td<Kind>-lvl<N>.fbx (archer, cannon, mage, ballista x3) and TdRuin-<N>.fbx (3 looks). Same axes,
palette material and detail layers as export_fbx.py.

    blender --background <copy of Blender/Buildings-Size1-Models.blend> --python td_export.py
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import detail  # noqa: E402
import kit  # noqa: E402

os.environ.setdefault('TD_KIND', 'ruin')
import td_towers as T  # noqa: E402

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Models', 'MiniGame')
os.makedirs(OUT, exist_ok=True)
folder = os.path.dirname(bpy.data.filepath)
img = kit.ensure_palette(os.path.join(folder, 'Buildings-Palette.png'))
mat = kit.ensure_material(img)
detail.build_material_nodes(mat, img, detail.ensure_atlas(os.path.join(folder, detail.ATLAS_FILE)))
sc = bpy.context.scene

jobs = [(f'TdRuin-{n}', lambda n=n: T.build_ruin(n)) for n in (1, 2, 3)]
for kind, build in (('Archer', T.build_archer), ('Mage', T.build_mage)):
    for n in (1, 2, 3):
        jobs.append((f'Td{kind}-lvl{n}', lambda build=build, n=n: build(n)))
# the cannon and the ballista come in two parts: the base, and the top that turns to its target in the game
for kind, build in (('Cannon', T.build_cannon), ('Ballista', T.build_ballista)):
    for n in (1, 2, 3):
        jobs.append((f'Td{kind}-lvl{n}', lambda build=build, n=n: build(n, 'base')))
        jobs.append((f'Td{kind}Top-lvl{n}', lambda build=build, n=n: build(n, 'top')))



from kit import Builder  # noqa: E402


def fir():
    b = Builder()
    b.cylinder(0, 0, 0, 0.5, 0.12, 'wood_dark', sides=6)
    for j, (z0, r) in enumerate(((0.35, 0.75), (0.95, 0.58), (1.5, 0.4))):
        b.pyramid(0, 0, z0, r, r, z0 + 0.9, 'leaf' if j % 2 else 'grass_dark', sides=7, rot_deg=j * 15)
    return b


def leafy():
    b = Builder()
    b.cylinder(0, 0, 0, 0.7, 0.13, 'wood_mid', sides=6)
    b.ball(0, 0, 0.5, 0.7, 1.2, 'leaf', sides=7)
    return b


def bush():
    b = Builder()
    b.ball(0, 0, 0, 0.45, 0.6, 'leaf', sides=7)
    b.ball(0.35, 0.1, 0, 0.3, 0.4, 'grass_dark', sides=6)
    return b


def mountain(seed, snow):
    b = Builder()
    b.crag(0, 0, 4.0, 3.2, 5.5 if snow else 4.2, 'stone_mid', top='white' if snow else 'stone_light', sides=7,
           rot_deg=seed * 13, taper=0.32, seed=seed)
    b.crag(2.2, -0.8, 2.2, 1.9, 3.0, 'stone_mid', top='grass', sides=6, rot_deg=seed * 7, taper=0.4, seed=seed + 5)
    return b


jobs += [('TdFir', fir), ('TdLeafy', leafy), ('TdBush', bush), ('TdMountain-1', lambda: mountain(1, True)),
         ('TdMountain-2', lambda: mountain(2, False)), ('TdMountain-3', lambda: mountain(3, True))]
for name, build in jobs:
    me = build().to_mesh(name)
    me.materials.append(mat)
    detail.add_layers(me, kit.NAMES, kit.COLS, kit.ROWS)
    o = bpy.data.objects.new(name, me)
    sc.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    path = os.path.join(OUT, name + '.fbx')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        axis_forward='Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='FACE',
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False,
        colors_type='LINEAR', prioritize_active_color=True)
    print('EXPORTED', path, sum(len(p.vertices) - 2 for p in me.polygons))
