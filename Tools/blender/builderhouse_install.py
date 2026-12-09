"""Builds the Builder's House's approved levels (the user, 2026-12-09: «Утверждаю») into the models file and saves it:
BuilderHouse1-lvl1..5 (builderhouse1.LEVELS), in the collection «Строители».

    blender --background <Buildings-Size1-Models.blend> --python builderhouse_install.py

then export_fbx.py with the same names:
    ... --python export_fbx.py -- <unity project> BuilderHouse1-lvl1 ... BuilderHouse1-lvl5
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import detail  # noqa: E402
import kit  # noqa: E402
import builderhouse1  # noqa: E402
from mathutils import Vector  # noqa: E402

COLLECTION = "Строители"


def install(name, mesh, location, coll):
    obj = bpy.data.objects.get(name)
    if obj is None:
        obj = bpy.data.objects.new(name, mesh)
        coll.objects.link(obj)
    else:
        old = obj.data
        obj.data = mesh
        if old.users == 0:
            bpy.data.meshes.remove(old)
    obj.location = location
    return obj


def to_mesh(name, b, mat):
    me = b.to_mesh(name)
    me.materials.append(mat)
    detail.add_layers(me, kit.NAMES, kit.COLS, kit.ROWS)
    return me


def main():
    coll = bpy.data.collections.get(COLLECTION)
    if coll is None:
        coll = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(coll)
    folder = os.path.dirname(bpy.data.filepath)
    img = kit.ensure_palette(os.path.join(folder, "Buildings-Palette.png"))
    mat = kit.ensure_material(img)
    atlas = detail.ensure_atlas(os.path.join(folder, detail.ATLAS_FILE))
    detail.build_material_nodes(mat, img, atlas)
    for n, build in enumerate(builderhouse1.LEVELS, 1):
        name = f"BuilderHouse1-lvl{n}"
        saved = dict(detail.OVERRIDE)
        if n == 5:
            detail.OVERRIDE['gold'] = detail.TILES
        me = to_mesh(name, build(), mat)
        detail.OVERRIDE.clear()
        detail.OVERRIDE.update(saved)
        obj = install(name, me, Vector((60.0 + n * 2.0, -66.0, 0.0)), coll)
        print(f"MODEL {name}: tris={sum(len(p.vertices) - 2 for p in obj.data.polygons)}")
    kit.file_display_settings()
    bpy.ops.wm.save_mainfile()


main()
