"""The Google Play icons rendered in 3D from the game's own models (the user, 2026-11-10: «отрендерить
ещё в блендере 3д иконки»), the same two ideas as make_icons.py:

  orc  -- OrcChief behind a crenellated stone wall, his double axe up, a sunset sky, fire light;
  king -- HeroKing with a hammer raised (his sword arm hidden, a blocky arm and hammer built here),
          the town softly out of focus behind, a blue sky.

Opens the models file, builds the scene, renders, never saves:

    blender --background Buildings-Size1-Models.blend --python Tools/store/render_icons_3d.py -- <orc|king|siege|figure_king|figure_orc|figure_skeleton_l|figure_skeleton_r> <out.png> [size]
"""
import math
import os
import random
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
which, out_path = argv[0], argv[1]
size = int(argv[2]) if len(argv) > 2 else 1024

sc = bpy.context.scene
for o in sc.objects:
    o.hide_render = True
col = bpy.data.collections.new("StoreIcon")
sc.collection.children.link(col)


def lin(c):
    """sRGB 0..255 -> linear 0..1 (the view transform is Standard, so colours read as typed)."""
    return tuple(((v / 255) / 12.92) if v / 255 <= 0.04045 else (((v / 255) + 0.055) / 1.055) ** 2.4 for v in c) + (1.0,)


def mat(name, rgb, rough=0.75, metal=0.0, emit=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin(rgb)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = lin(rgb)
        b.inputs["Emission Strength"].default_value = emit
    return m


def box(name, centre, dims, material, rot=(0, 0, 0), bevel=0.006):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centre, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    if bevel:
        m = o.modifiers.new("Bevel", 'BEVEL')
        m.width = bevel
        m.segments = 2
    for c in o.users_collection:
        c.objects.unlink(o)
    col.objects.link(o)
    return o


def beam(name, a, b, thick, material):
    """A square-section box from point a to point b."""
    a, b = Vector(a), Vector(b)
    o = box(name, (a + b) / 2, (thick, thick, (b - a).length), material)
    o.rotation_euler = (b - a).to_track_quat('Z', 'Y').to_euler()
    return o


def show(root_name, at, yaw=0.0):
    r = bpy.data.objects[root_name]
    r.location = at
    r.rotation_euler = (0, 0, math.radians(yaw))
    for o in [r] + list(r.children_recursive):
        if not o.name.endswith("-size"):
            o.hide_render = False
    return r


def sun(name, rot_deg, energy, rgb, angle=2.0):
    d = bpy.data.lights.new(name, 'SUN')
    d.energy = energy
    d.color = lin(rgb)[:3]
    d.angle = math.radians(angle)
    o = bpy.data.objects.new(name, d)
    col.objects.link(o)
    o.rotation_euler = tuple(math.radians(v) for v in rot_deg)
    return o


def point(name, at, watts, rgb, radius=0.05):
    d = bpy.data.lights.new(name, 'POINT')
    d.energy = watts
    d.color = lin(rgb)[:3]
    d.shadow_soft_size = radius
    o = bpy.data.objects.new(name, d)
    col.objects.link(o)
    o.location = at
    return o


def camera(at, look, lens, fstop=None, focus=None):
    d = bpy.data.cameras.new("IconCam")
    d.lens = lens
    if fstop:
        d.dof.use_dof = True
        d.dof.aperture_fstop = fstop
        d.dof.focus_distance = focus
    o = bpy.data.objects.new("IconCam", d)
    col.objects.link(o)
    o.location = at
    o.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = o
    return o


def backdrop(cam, distance, stops):
    """A sky behind everything: a plane filling the view at `distance`, an emissive vertical gradient."""
    m = bpy.data.materials.new("Sky")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    em = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Y"], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], em.inputs[0])
    nt.links.new(em.outputs[0], out.inputs[0])
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = stops[0][0], lin(stops[0][1])
    els[1].position, els[1].color = stops[-1][0], lin(stops[-1][1])
    for pos, rgb in stops[1:-1]:
        e = els.new(pos)
        e.color = lin(rgb)
    half = distance * 18.0 / cam.data.lens * 1.15
    bpy.ops.mesh.primitive_plane_add(size=2 * half)
    p = bpy.context.active_object
    p.name = "Sky"
    p.data.materials.append(m)
    for c in p.users_collection:
        c.objects.unlink(p)
    col.objects.link(p)
    p.parent = cam
    p.location = (0, 0, -distance)
    p.visible_shadow = False
    return p


def world(rgb, strength):
    w = sc.world or bpy.data.worlds.new("World")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = lin(rgb)
    bg.inputs[1].default_value = strength


# ---------------------------------------------------------------- the orc over the wall
def orc_scene():
    show("OrcChief", (0, 0, 0), yaw=12)
    rnd = random.Random(5)
    stones = [mat(f"Stone{k}", c, 0.9) for k, c in enumerate(((150, 146, 136), (128, 124, 116), (166, 160, 148), (116, 112, 106)))]
    moss = mat("Moss", (92, 140, 60), 0.9)
    # the wall: stone courses across, its top at TOP, merlons left and right of the gap he fills
    front, depth, TOP, course = -0.30, 0.20, 0.30, 0.075
    z = 0.0
    row = 0
    while z < TOP - 1e-3:
        x = -1.6 + (0.09 if row % 2 else 0)
        while x < 1.6:
            w = rnd.uniform(0.15, 0.24)
            box("Stone", (x + w / 2, front - depth / 2 + rnd.uniform(-0.006, 0.006), z + course / 2),
                (w - 0.012, depth, course - 0.012), rnd.choice(stones), bevel=0.012)
            if rnd.random() < 0.12:
                box("Moss", (x + w / 2, front - depth - 0.002, z + course - 0.02), (w * 0.6, 0.012, 0.03), moss, bevel=0.004)
            x += w
        z += course
        row += 1
    for x0, x1 in ((-1.6, -0.30), (0.34, 1.6)):
        x = x0
        while x < x1 - 0.05:
            w = min(0.22, x1 - x)
            box("Merlon", (x + w / 2, front - depth / 2, TOP + 0.075), (w - 0.014, depth, 0.15 - 0.014), rnd.choice(stones), bevel=0.012)
            x += w + (0.14 if x0 < 0 else 0.14)
    # cap stones along the top of the gap
    box("Cap", (0.02, front - depth / 2, TOP + 0.012), (0.64, depth + 0.02, 0.024), stones[2], bevel=0.008)

    cam = camera((-0.35, -2.0, 0.60), (0.06, 0, 0.54), 90)
    backdrop(cam, 6.0, ((0.0, (255, 190, 100)), (0.45, (238, 120, 60)), (1.0, (110, 28, 26))))
    world((255, 170, 110), 0.35)
    sun("Key", (50, 0, -35), 3.0, (255, 236, 215))
    sun("Rim", (60, 0, 160), 6.0, (255, 140, 60), angle=4)
    sun("Fill", (70, 0, 40), 0.7, (150, 170, 255))
    # fire light from below the wall, on his face and the stones
    point("Fire", (0.0, -0.55, 0.32), 6, (255, 140, 50), 0.2)
    point("FireBack", (-0.6, 0.6, 0.3), 25, (255, 110, 40), 0.3)
    # embers drifting
    ember = mat("Ember", (255, 170, 70), emit=12.0)
    for _ in range(26):
        x, zz = rnd.uniform(-0.9, 0.9), rnd.uniform(0.45, 1.25)
        if abs(x) < 0.45 and zz < 1.0:
            continue
        bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(0.004, 0.009), subdivisions=1, location=(x, rnd.uniform(0.2, 1.2), zz))
        e = bpy.context.active_object
        e.data.materials.append(ember)
        for c in e.users_collection:
            c.objects.unlink(e)
        col.objects.link(e)


# ---------------------------------------------------------------- the builder king
# palette cells (UV of the shared 32 x 20 Buildings palette) the King's meshes use
GOLD, BLACK, CREAM = (0.69, 0.5), (0.81, 0.5), (0.19, 0.7)
CROWN_CELLS = {GOLD, (0.06, 0.9), (0.81, 0.9), (0.56, 0.9), (0.69, 0.9)}  # gold, blue/red gems, purple cap


def retouch_king(k):
    """For the icon only (the file is never saved), the user, 2026-11-10: «корона кривая, какие-то
    треугольники, глаза чёрные -- не живые, чёрные штуки на плечах; сделать приятнее, как орк».
    The pyramid crown goes and a block crown replaces it; the black eye blocks get a white, an iris
    and a glint; the ermine's black tails are painted cream; rosy cheeks."""
    import bmesh

    def cell(bm, f, uvl):
        u = f.loops[0][uvl].uv
        return (round(u.x, 2), round(u.y, 2))

    # the collar: black tails -> cream
    body = k.data.copy()
    k.data = body
    bm = bmesh.new()
    bm.from_mesh(body)
    uvl = bm.loops.layers.uv["UVMap"]
    for f in bm.faces:
        if cell(bm, f, uvl) == BLACK:
            for lp in f.loops:
                lp[uvl].uv = (CREAM[0] + 0.0005, CREAM[1])
    bm.to_mesh(body)
    bm.free()

    # the head: the old crown out; what is left tells where the new one sits
    head = bpy.data.objects["HeroKing-Head"]
    me = head.data.copy()
    head.data = me
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv["UVMap"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if cell(bm, f, uvl) in CROWN_CELLS], context='FACES')
    vs = [v.co for v in bm.verts]
    top = max(v.z for v in vs)
    x0, x1 = min(v.x for v in vs), max(v.x for v in vs)
    y0, y1 = min(v.y for v in vs), max(v.y for v in vs)
    bm.to_mesh(me)
    bm.free()

    gold = mat("CrownGold", (250, 196, 64), 0.45, metal=0.25)
    velvet = mat("Velvet", (120, 60, 190), 0.8)
    pearl = mat("Pearl", (255, 250, 236), 0.3)
    ruby = mat("Ruby", (220, 40, 60), 0.2)
    sapphire = mat("Sapphire", (50, 110, 230), 0.2)
    white = mat("EyeWhite", (255, 255, 255), 0.4)
    iris = mat("Iris", (92, 58, 30), 0.3)
    pupil = mat("Pupil", (24, 18, 14), 0.3)
    cheek = mat("Cheek", (244, 150, 130), 0.7)

    def hp(name, loc, dims, material, bevel=0.002):
        o = box(name, (0, 0, 0), dims, material, bevel=bevel)
        o.parent = head
        o.location = loc
        return o

    cx, cy, w, dpt = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    band_h, grow = 0.032, 0.006
    bz = top - 0.018 + band_h / 2
    rim = bz + band_h / 2
    hp("CrownBand", (cx, cy, bz), (w + grow, dpt + grow, band_h), gold, 0.004)
    hp("CrownCap", (cx, cy, rim + 0.009), (w - 0.02, dpt - 0.02, 0.022), velvet, 0.006)
    hp("CrownOrb", (cx, cy, rim + 0.027), (0.016, 0.016, 0.016), gold, 0.003)
    # tall points round the rim, each with a pearl
    fy, by = cy - (dpt + grow) / 2 + 0.008, cy + (dpt + grow) / 2 - 0.008
    pts = [(cx - w / 2 + 0.006, fy), (cx, fy), (cx + w / 2 - 0.006, fy), (cx - w / 2 + 0.006, by), (cx + w / 2 - 0.006, by)]
    for i, (px, py) in enumerate(pts):
        hp(f"CrownPoint{i}", (px, py, rim + 0.02), (0.017, 0.014, 0.04), gold, 0.003)
        hp(f"CrownPearl{i}", (px, py, rim + 0.045), (0.012, 0.012, 0.012), pearl, 0.003)
    front = cy - (dpt + grow) / 2
    hp("Ruby", (cx, front - 0.003, bz), (0.016, 0.006, 0.016), ruby, 0.002)
    for s in (-1, 1):
        hp(f"Sapphire{s}", (cx + s * w * 0.32, front - 0.003, bz), (0.012, 0.006, 0.012), sapphire, 0.002)

    # eyes that look alive: a white, a brown iris turned a touch toward the camera, a glint
    for s in (-1, 1):
        ex = s * 0.025
        hp(f"EyeWhite{s}", (ex, -0.0615, 0.0925), (0.025, 0.004, 0.021), white, 0.0015)
        hp(f"Iris{s}", (ex - 0.003, -0.064, 0.091), (0.014, 0.003, 0.016), iris, 0.001)
        hp(f"Pupil{s}", (ex - 0.003, -0.0655, 0.091), (0.007, 0.002, 0.009), pupil, 0.0008)
        hp(f"Glint{s}", (ex - 0.0005, -0.0668, 0.095), (0.004, 0.0015, 0.004), white, 0.0005)
        hp(f"Cheek{s}", (s * 0.046, -0.0612, 0.071), (0.016, 0.003, 0.009), cheek, 0.001)


def king_scene():
    show("HeroKing", (0, 0, 0), yaw=8)
    bpy.data.objects["HeroKing-ArmSword"].hide_render = True
    bpy.data.objects["HeroKing-ArmShield"].hide_render = True
    k = bpy.data.objects["HeroKing"]
    robe = mat("Robe", (124, 70, 196), 0.7)
    skin = mat("Skin", (240, 186, 146), 0.6)
    ermine = mat("Ermine", (248, 246, 238), 0.8)
    wood = mat("Wood", (150, 96, 50), 0.8)
    iron = mat("Iron", (70, 72, 82), 0.45, metal=0.6)
    band = mat("Band", (232, 178, 40), 0.35, metal=0.8)
    retouch_king(k)

    # every new part is a child of the king, placed in his own frame (x his right, -y his front)
    def part(name, loc, dims, material, rot_y=0.0, bevel=0.008, parent=None):
        o = box(name, (0, 0, 0), dims, material, bevel=bevel)
        o.parent = parent or k
        o.location = loc
        o.rotation_euler = (0, rot_y, 0)
        return o

    Y = -0.03  # the arms' depth: through the middle of his body

    def arm(side, angle_deg):
        """A straight block arm from the shoulder; angle from hanging straight down, outward positive.
        Returns the fist's centre."""
        a = math.radians(angle_deg)
        d = Vector((side * math.sin(a), 0, -math.cos(a)))
        shoulder = Vector((side * 0.155, Y, 0.455))
        rot = math.atan2(d.x, d.z)
        part(f"Sleeve{side}", shoulder + d * 0.085, (0.078, 0.078, 0.17), robe, rot)
        part(f"Cuff{side}", shoulder + d * 0.168, (0.088, 0.088, 0.026), ermine, rot, bevel=0.004)
        fist = shoulder + d * 0.212
        part(f"Hand{side}", fist, (0.066, 0.066, 0.066), skin, rot)
        return fist

    # a big portrait (the user, 2026-11-10: «просто большой портрет короля без молота»): both arms
    # hang at his sides, so the shoulders are whole; no hammer
    arm(-1, 6)
    arm(1, 6)

    # nothing behind him but the sky gradient, like the orc's (the user: a plain background stands him out)

    # head and shoulders filling the icon, seen a little from his right and from just below his eyes
    cam = camera((-0.45, -2.0, 0.57), (0.0, 0, 0.60), 172)
    backdrop(cam, 9.0, ((0.0, (205, 232, 246)), (0.55, (130, 192, 238)), (1.0, (70, 140, 215))))
    world((180, 210, 255), 0.5)
    sun("Key", (50, 0, -30), 3.2, (255, 244, 225))
    sun("Rim", (55, 0, 155), 3.5, (255, 250, 235), angle=3)
    sun("Fill", (75, 0, 60), 0.8, (170, 200, 255))


# ---------------------------------------------------------------- full figures for the rate-us window
def figure_scene(root, yaw, retouch=False):
    """One hero standing, whole, on a transparent background, seen from the front and a bit above,
    by an orthographic camera fitted to his bounds (the rate-us window composes these over a blurred town)."""
    r = show(root, (0, 0, 0), yaw=yaw)
    if retouch:
        retouch_king(r)
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in [r] + list(r.children_recursive)
           if not o.hide_render and o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c = (lo + hi) / 2
    h = hi.z - lo.z
    print(f"FIGURE_HEIGHT {root} {h:.4f}")
    cam = camera((c.x, c.y - 3.0, c.z + 0.8), (c.x, c.y, c.z), 50)
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(h * 1.06, (hi.x - lo.x) * 1.06 * sc.render.resolution_y / sc.render.resolution_x)
    world((200, 215, 255), 0.6)
    sun("Key", (50, 0, -30), 3.2, (255, 244, 225))
    sun("Rim", (55, 0, 155), 3.0, (255, 250, 235), angle=3)
    sun("Fill", (75, 0, 60), 0.9, (170, 200, 255))


# ---------------------------------------------------------------- the store's feature graphic: orcs storm the wall
def copy_of(root_name, at, yaw=0.0, scale=1.0):
    """A linked copy of a model (root + children, meshes shared), so one model can stand many times."""
    src = bpy.data.objects[root_name]
    made = {}

    def dup(o, parent):
        c = o.copy()
        col.objects.link(c)
        c.hide_render = o.name.endswith("-size")
        made[o] = c
        if parent is not None:
            c.parent = parent
            c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
        for ch in o.children:
            dup(ch, c)
        return c

    r = dup(src, None)
    r.location = at
    r.rotation_euler = (0, 0, math.radians(yaw))
    r.scale = (scale, scale, scale)
    return r


def lie(root_name, x, y, yaw, face_down=True):
    """A dead model: a copy turned over onto its face or back, its lowest point set on the ground."""
    r = copy_of(root_name, (x, y, 0), yaw=0)
    r.rotation_euler = (math.radians(-90 if face_down else 90), 0, math.radians(yaw))
    bpy.context.view_layer.update()
    zs = [(o.matrix_world @ Vector(c)).z for o in [r] + list(r.children_recursive)
          if o.type == 'MESH' and not o.hide_render for c in o.bound_box]
    # horns and weapons stick out below the body: set on its lowest point, a body floats (the user, round 4),
    # so it sinks by a third of its lying thickness -- a part of it goes into the ground
    r.location.z -= min(zs) + 0.33 * (max(zs) - min(zs))
    return r


def arrow(at, direction, mats, length=0.34):
    """One arrow: shaft, iron head, white fletching, pointing along `direction` (its middle at `at`)."""
    d = Vector(direction).normalized()
    a, b = Vector(at) - d * length / 2, Vector(at) + d * length / 2
    beam("Shaft", a, b, 0.014, mats[0])
    beam("Head", b, b + d * 0.05, 0.03, mats[1])
    beam("Fletch", a, a + d * 0.08, 0.034, mats[2])


def siege_scene():
    """The user, 2026-12-07: «сделай штурм стены орками»; round 2: a Barbican instead of the plain gate, walls JOINED
    to the towers (the capital cutscene's layout: Barbican 3 cells, Fortified towers 2x2 on half cells, straight
    pieces between), many defenders, the siege tower's bridge down on the wall with orcs crossing and a fight on the
    wall walk, arrows in the air, dead orcs. 1024x500 store banner. Map cells = Blender units here."""
    rnd = random.Random(11)
    grass = mat("Grass", (96, 150, 62), 0.95)
    dirt = mat("Dirt", (140, 112, 74), 0.95)
    wood = mat("Plank", (120, 82, 48), 0.85)
    arrow_mats = (mat("ArrowShaft", (150, 110, 64), 0.8), mat("ArrowHead", (70, 70, 76), 0.5, 0.6),
                  mat("ArrowFletch", (240, 236, 226), 0.9))
    box("Ground", (0, 0, -0.05), (60, 60, 0.1), grass, bevel=0)
    box("Trampled", (0, -2.2, -0.004), (20, 3.6, 0.01), dirt, bevel=0)
    WALK = 1.3                                 # the level-5 wall's walk (walls_walk.HEIGHT[5])
    TOWERS = (-5.5, 5.5)
    # the wall along X at y = 0: the Barbican in the middle (3 cells), 2x2 towers, straight pieces between
    copy_of("FortifiedGate1-lvl5", (0, 0, 0), yaw=90)
    for i in range(2, 12):
        for sx in (-1, 1):
            x = sx * i
            if any(abs(x - t) < 1.1 for t in TOWERS):
                continue
            copy_of("Fence1-lvl5-Straight", (x, 0, 0), yaw=90)
    # the wall's own grey fort towers (the light FortifiedTower clashed with the grey wall: the user, round 3),
    # turned so their doors face the town
    for t in TOWERS:
        copy_of("WallFortTower-lvl5", (t, 0, 0), yaw=180)
    # the town behind the wall
    town = ["Church1-lvl4", "Cottage1-lvl4", "Manor1-lvl4", "Tavern1-lvl4", "Windmill1-lvl4", "Cottage1-lvl4",
            "Baker1-lvl4", "Hovel1-lvl4", "Castle1-lvl4", "Cottage1-lvl4", "Granary1-lvl4", "Warehouse1-lvl4"]
    spots = [(-5.5, 3.0), (-3.6, 2.6), (-1.8, 3.4), (1.6, 2.6), (4.2, 3.6), (6.0, 2.8), (-7.5, 3.2),
             (2.9, 4.6), (0.0, 6.5), (-4.6, 5.2), (6.8, 5.4), (-2.4, 5.6)]
    for name, (x, y) in zip(town, spots):
        copy_of(name, (x, y, 0), yaw=rnd.choice((0, 90, 180, 270)))
    # the siege tower against the wall left of the Barbican, its bridge down on the wall walk
    ST_X = -3.0
    copy_of("SiegeTower", (ST_X, -1.2, 0), yaw=180)
    # two more on their way up inside: one at the ladder, one at the foot
    # at the ladder on the middle floor (z 0.8), a little smaller so his horns stay under the top floor (1.35)
    copy_of("OrcGrunt", (ST_X - 0.12, -1.45, 0.8), yaw=180, scale=0.85)
    copy_of("OrcThrower", (ST_X + 0.18, -1.5, 0.05), yaw=-15)
    for k in (-1, 0, 1):
        beam("Bridge", (ST_X + k * 0.22, -0.72, 1.5), (ST_X + k * 0.22, 0.05, WALK + 0.03), 0.2, wood)
    archers = ("SoldierArcher-lvl3", "SoldierCrossbow-lvl3", "SoldierArcher-lvl2", "SoldierCrossbow-lvl2")
    fighters = ("SoldierManAtArms-lvl3", "SoldierKnight-lvl3", "SoldierSpearman-lvl3", "SoldierManAtArms-lvl2")
    orcs = ["OrcGrunt", "OrcGrunt-lvl2", "OrcGrunt-lvl3", "OrcBrute", "OrcBrute-lvl2", "OrcThrower", "OrcTorchbearer"]
    # the fight on the wall walk: only the SMALL orcs up there (the user, round 3), off the bridge, fighters
    # meeting them from both sides FACE to face. A model faces -Y; facing (dx, dy) is yaw = atan2(dx, -dy).
    def face(dx, dy):
        return math.degrees(math.atan2(dx, -dy))
    copy_of("OrcGrunt", (ST_X, -0.45, 1.44), yaw=180)
    copy_of("OrcThrower", (ST_X + 0.15, -1.0, 1.49), yaw=185)
    for (dx, yaw) in ((-0.35, face(-1, 0)), (0.38, face(1, 0))):
        copy_of("OrcGrunt", (ST_X + dx, 0.08, WALK), yaw=yaw)
    for (dx, yaw) in ((-0.9, face(1, 0)), (-1.3, face(1, 0.1)), (0.9, face(-1, 0)), (1.3, face(-1, 0.1))):
        copy_of(rnd.choice(fighters), (ST_X + dx, 0.02, WALK), yaw=yaw)
    # defenders all along the walk (the Barbican's and the towers' tops are pointed roofs), shooting down at the horde (models face -Y)
    walk_x = [x / 10 for x in range(-110, 111, 6)]
    for x in walk_x:
        if abs(x - ST_X) < 1.7 or any(abs(x - t) < 1.05 for t in TOWERS) or abs(x) < 1.75:
            continue
        near = x - ST_X
        yaw = face(-near, 0.15) if abs(near) < 3.2 else rnd.uniform(-20, 20)  # near the fight: turned to it
        copy_of(rnd.choice(archers), (x + rnd.uniform(-0.08, 0.08), rnd.uniform(-0.12, 0.05), WALK), yaw=yaw)
    # siege engines and the horde, facing the wall (+Y): yaw 180
    copy_of("SiegeRam", (0.0, -1.55, 0), yaw=180)
    copy_of("OrcChief", (1.15, -3.0, 0), yaw=160, scale=1.25)
    placed = [(1.15, -3.0), (0.0, -1.55), (ST_X, -1.2)]
    # a clearing in the foreground: the dead lie there in plain sight, arrows in them
    front_dead = [(0.2, -6.3, 40, True), (1.7, -5.6, 200, False), (3.1, -6.6, 120, True), (-1.3, -5.4, 300, True),
                  (2.4, -7.4, 80, False)]
    for (x, y, yaw, down) in front_dead:
        lie(rnd.choice(("OrcGrunt", "OrcGrunt-lvl2", "OrcGrunt-lvl3", "OrcBrute")), x, y, yaw, face_down=down)
        for _k in range(rnd.randint(1, 2)):
            arrow((x + rnd.uniform(-0.12, 0.12), y + rnd.uniform(-0.1, 0.1), 0.24),
                  (rnd.uniform(-0.2, 0.2), 0.5, -1.0), arrow_mats, 0.3)
        placed.append((x, y))
    placed += [(x + dx, y + dy) for (x, y, _, _) in front_dead for dx in (-0.4, 0.4) for dy in (-0.4, 0.4)]
    torches, targets = [], []
    for _ in range(70):
        for _try in range(30):
            x, y = rnd.uniform(-9, 9), rnd.uniform(-1.4, -7.5)
            if all((x - a) ** 2 + (y - b) ** 2 > 0.45 ** 2 for a, b in placed):
                break
        placed.append((x, y))
        k = rnd.choice(orcs)
        copy_of(k, (x, y, 0), yaw=180 + rnd.uniform(-25, 25))
        targets.append((x, y))
        if k == "OrcTorchbearer":
            torches.append((x, y))
    # the dead: orcs fallen under the wall and before the gate, arrows in them and in the ground
    for _ in range(14):
        for _try in range(30):
            x, y = rnd.uniform(-8, 8), rnd.uniform(-0.9, -4.5)
            if all((x - a) ** 2 + (y - b) ** 2 > 0.5 ** 2 for a, b in placed):
                break
        placed.append((x, y))
        lie(rnd.choice(orcs[:5]), x, y, rnd.uniform(0, 360), face_down=rnd.random() < 0.6)
        for _k in range(rnd.randint(0, 1)):
            arrow((x + rnd.uniform(-0.12, 0.12), y + rnd.uniform(-0.12, 0.12), 0.22),
                  (rnd.uniform(-0.2, 0.2), 0.5, -1.0), arrow_mats, 0.3)
    for _ in range(12):
        x, y = rnd.uniform(-9, 9), rnd.uniform(-0.9, -7)
        arrow((x, y, 0.1), (rnd.uniform(-0.2, 0.2), 0.6, -1.0), arrow_mats, 0.3)
    # arrows in flight: from the walk down onto the horde, each somewhere along its arc
    shooters = [x for x in walk_x if abs(x - ST_X) > 1.7 and abs(x) > 1.75]
    for _ in range(18):
        sx = rnd.choice(shooters)
        tx, ty = rnd.choice(targets)
        t = rnd.uniform(0.25, 0.8)
        p0, p1 = Vector((sx, 0.0, WALK + 0.45)), Vector((tx, ty, 0.5))
        at = p0.lerp(p1, t) + Vector((0, 0, 0.9 * 4 * t * (1 - t)))
        d = (p1 - p0) + Vector((0, 0, 0.9 * 4 * (1 - 2 * t)))
        arrow(at, d, arrow_mats)
    # light
    cam = camera((2.6, -9.6, 1.55), (-0.3, 0.0, 1.25), 36)
    backdrop(cam, 40.0, ((0.0, (255, 196, 120)), (0.35, (240, 132, 70)), (0.75, (150, 60, 60)), (1.0, (70, 30, 50))))
    world((255, 180, 130), 0.45)
    sun("Key", (62, 0, -150), 3.4, (255, 214, 170))
    sun("Fill", (50, 0, 30), 0.9, (150, 170, 255))
    for (x, y) in torches:
        point("Torch", (x, y - 0.1, 0.95), 4, (255, 140, 50), 0.1)
    fire = mat("Fire", (255, 150, 50), emit=8.0)
    smoke = mat("Smoke", (118, 104, 100), 1.0)
    for (x, y, z, s) in ((-5.6, 2.4, 1.0, 0.5), (4.6, 3.3, 1.3, 0.45), (-1.6, 4.0, 1.2, 0.35)):
        point("Blaze", (x, y, z), 120 * s, (255, 120, 40), 0.4)
        for _ in range(int(40 * s)):
            bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(0.01, 0.03), subdivisions=1,
                                                  location=(x + rnd.gauss(0, 0.4), y + rnd.gauss(0, 0.3), z + rnd.uniform(0, 2.5)))
            e = bpy.context.active_object
            e.data.materials.append(fire)
            for c in e.users_collection:
                c.objects.unlink(e)
            col.objects.link(e)
        for k in range(26):
            t = k / 25
            r = (0.18 + 0.5 * t) * s * 2 * rnd.uniform(0.7, 1.1)
            bpy.ops.mesh.primitive_ico_sphere_add(radius=r, subdivisions=2,
                                                  location=(x + 2.2 * t * s * 2 + rnd.gauss(0, 0.12), y + 1.2 * t + rnd.gauss(0, 0.1),
                                                            z + 0.5 + 3.4 * t * s * 2 + rnd.gauss(0, 0.1)))
            e = bpy.context.active_object
            e.data.materials.append(smoke)
            for c in e.users_collection:
                c.objects.unlink(e)
            col.objects.link(e)




SCENES = {"orc": orc_scene, "king": king_scene,
          "figure_king": lambda: figure_scene("HeroKing", 22),
          "figure_orc": lambda: figure_scene("OrcChief", -22),
          # the plague banner's sides (the user, 2026-11-13): the dungeon's skeleton, turned in from each side
          "figure_skeleton_l": lambda: figure_scene("MonsterSkeleton", 24),
          "figure_skeleton_r": lambda: figure_scene("MonsterSkeleton", -24),
          "siege": siege_scene}
# any model by name: figure:<Object>:<yaw> (concept renders, e.g. the torchbearer 2026-11-14)
if which.startswith("figure:"):
    _, _name, _yaw = which.split(":")
    SCENES[which] = lambda: figure_scene(_name, float(_yaw))
FIGURE = which.startswith("figure")
if FIGURE:
    sc.render.resolution_x, sc.render.resolution_y = size * 3 // 4, size
SCENES[which]()

sc.render.engine = 'BLENDER_EEVEE'
sc.render.film_transparent = FIGURE
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGBA' if FIGURE else 'RGB'
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
if which == "siege":  # the feature graphic: 1024 x 500 at `size` wide
    sc.render.resolution_x, sc.render.resolution_y = size, size * 500 // 1024
elif not FIGURE:
    sc.render.resolution_x = sc.render.resolution_y = size
sc.render.resolution_percentage = 100
try:
    sc.eevee.taa_render_samples = 64
except AttributeError:
    pass
os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
sc.render.filepath = out_path
bpy.ops.render.render(write_still=True)
print("RENDERED", out_path)
