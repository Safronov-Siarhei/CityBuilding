"""Concepts for the Builder's House (Дом строителя; the user, 2026-12-09, card builders-house.md): three level-1
variants on a 1x1 plot (x/y -0.5..0.5, front to -y), a City building (orange roofs), as pure builders for
render_levels.py (LEVELS = the three variants, rendered as _L1.._L3):

  A «Плотницкая»  -- a half-timbered cottage with an open lean-to workshop at its side: a sawhorse with a plank,
                     a ladder against the wall, planks stacked, a hammer-and-saw sign over the door.
  B «Леса»        -- a cottage still dressed in its own scaffolding on one side, a hoist arm with a rope and a
                     bucket, stone blocks and a wheelbarrow in the yard.
  C «Каменщик»    -- a stone ground floor under a timber gable, a big hanging sign with a crossed hammer and
                     trowel, a mortar trough, a pile of dressed stone, a lime-white barrel.
"""
import details as d
from details import FOOTING, G_TOP
from kit import Builder, Facade


def hammer(b, x, y, z, s=1.0, angle_from=(0.0, 0.0)):
    """A hammer lying flat on something at height z (handle along x)."""
    b.box(x - 0.09 * s, x + 0.05 * s, y - 0.012 * s, y + 0.012 * s, z, z + 0.02 * s, 'wood_light')
    b.box(x + 0.05 * s, x + 0.08 * s, y - 0.035 * s, y + 0.035 * s, z, z + 0.035 * s, 'iron')


def sign_tools(f, s, z, w=0.22, h=0.16, board='wood_mid'):
    """A board with a crossed hammer and saw/trowel painted in gold, on a wall."""
    f.rect(s - w / 2, s + w / 2, z, z + h, 0.025, board)
    f.rect(s - w / 2 - 0.015, s + w / 2 + 0.015, z + h - 0.015, z + h + 0.01, 0.03, 'wood_dark')
    cz = z + h / 2
    f.beam(s - 0.07, cz - 0.05, s + 0.07, cz + 0.05, 0.018, 0.035, 'gold')
    f.beam(s - 0.07, cz + 0.05, s + 0.07, cz - 0.05, 0.018, 0.035, 'gold')
    f.rect(s + 0.045, s + 0.085, cz + 0.035, cz + 0.07, 0.04, 'iron')


def ladder(b, x, y0, y1, top, lean=0.12):
    """A ladder leaning on a wall that faces -y: rails from (y0, 0) up to (y1, top)."""
    for dx in (-0.045, 0.045):
        b.rod((x + dx, y0, 0.0), (x + dx, y1, top), 0.012, 'wood_light')
    n = 6
    for k in range(1, n):
        t = k / n
        y = y0 + (y1 - y0) * t
        b.rod((x - 0.045, y, top * t), (x + 0.045, y, top * t), 0.008, 'wood_mid')


def sawhorse(b, x, y, z=0.16):
    for dx in (-0.09, 0.09):
        b.rod((x + dx, y - 0.05, 0.0), (x + dx, y, z), 0.012, 'wood_dark')
        b.rod((x + dx, y + 0.05, 0.0), (x + dx, y, z), 0.012, 'wood_dark')
    b.box(x - 0.12, x + 0.12, y - 0.015, y + 0.015, z - 0.02, z, 'wood_mid')
    b.box(x - 0.2, x + 0.18, y - 0.04, y + 0.04, z, z + 0.02, 'wood_light')     # the plank on it
    hammer(b, x + 0.02, y, z + 0.02, s=0.8)


def planks(b, x0, x1, y, layers=3, w=0.07):
    for k in range(layers):
        for j in range(2):
            yy = y + (j - 0.5) * (w + 0.01)
            b.box(x0, x1 - 0.02 * (k % 2), yy - w / 2, yy + w / 2, k * 0.022, k * 0.022 + 0.02, 'wood_light' if (k + j) % 2 else 'wood_mid')


def stone_blocks(b, x, y):
    for (dx, dy, z) in ((0, 0, 0), (0.09, 0, 0), (0.045, 0.0, 0.06), (0, 0.08, 0)):
        b.box(x + dx - 0.04, x + dx + 0.04, y + dy - 0.035, y + dy + 0.035, z, z + 0.055, 'stone_light', bevel=0.005)


def wheelbarrow(b, x, y, load='stone_mid'):
    b.box(x - 0.06, x + 0.06, y - 0.09, y + 0.05, 0.07, 0.15, 'wood_mid')
    b.box(x - 0.045, x + 0.045, y - 0.075, y + 0.035, 0.13, 0.165, load)
    b.hcylinder('x', (x, y - 0.12, 0.045), 0.015, 0.045, 'wood_dark', sides=8)
    for dx in (-0.05, 0.05):
        b.rod((x + dx, y + 0.05, 0.1), (x + dx, y + 0.17, 0.12), 0.01, 'wood_dark')
        b.rod((x + dx, y + 0.03, 0.07), (x + dx, y + 0.03, 0.0), 0.01, 'wood_dark')


def cottage(b, x0, x1, y0, y1, upper='plaster', ground='plaster', ridge='x'):
    """A one-storey house with a 45-degree orange roof; returns the ridge height."""
    d.footing(b, x0, x1, y0, y1)
    b.box(x0, x1, y0, y1, FOOTING, G_TOP, ground, bevel=d.WALL_BEVEL)
    xc, yc = (x0 + x1) / 2, (y0 + y1) / 2
    if ridge == 'x':
        hs = (y1 - y0) / 2
        zr = G_TOP + hs * d.PITCH
        b.gable_block('x', x0, x1, y0, y1, G_TOP, zr, upper)
        d.roof(b, xc, yc, 'x', (x1 - x0) / 2 + 0.06, hs, G_TOP, overhang=0.07)
    else:
        hs = (x1 - x0) / 2
        zr = G_TOP + hs * d.PITCH
        b.gable_block('y', y0, y1, x0, x1, G_TOP, zr, upper)
        d.roof(b, xc, yc, 'y', (y1 - y0) / 2 + 0.06, hs, G_TOP, overhang=0.07)
    return zr


def variant_a():
    """«Плотницкая»: half-timbered cottage + open lean-to workshop."""
    b = Builder()
    X0, X1, Y0, Y1 = -0.42, 0.1, -0.12, 0.36
    cottage(b, X0, X1, Y0, Y1, ridge='y')
    f = Facade(b, '-y', Y0)
    d.timber(f, X0 + 0.02, X1 - 0.02, FOOTING, G_TOP, posts=(X0 + 0.04, X1 - 0.04), braces=((X0 + 0.04, X0 + 0.14),))
    d.plank_door(f, (X0 + X1) / 2 + 0.03)
    sign_tools(f, (X0 + X1) / 2 + 0.03, G_TOP + 0.04, w=0.2, h=0.13)
    d.gable_frame(f, (X0 + X1) / 2, (X1 - X0) / 2, G_TOP, G_TOP + (X1 - X0) / 2)
    d.shutter_window(Facade(b, '-x', X0), (Y0 + Y1) / 2, FOOTING)
    d.chimney(b, X0 + 0.1, Y1 - 0.1, G_TOP, G_TOP + 0.42)
    # the lean-to workshop on the right: four posts, a shed roof, a workbench at the back
    for x in (X1 + 0.02, 0.44):
        for y in (Y0 + 0.02, Y1 - 0.02):
            b.box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, 0.0, 0.5 if x > 0.3 else 0.58, 'wood_dark')
    d.shed_roof(b, 'y', Y0 - 0.04, Y1 + 0.04, X1, 0.5, 0.62, 0.48, color='roof_orange', dark='roof_orange_dark')
    b.box(X1 + 0.03, 0.42, Y1 - 0.12, Y1 - 0.03, 0.2, 0.24, 'wood_light')                 # the bench
    for x in (X1 + 0.06, 0.39):
        b.box(x - 0.015, x + 0.015, Y1 - 0.1, Y1 - 0.05, 0.0, 0.2, 'wood_dark')
    hammer(b, 0.25, Y1 - 0.075, 0.24)
    sawhorse(b, 0.27, 0.02)
    planks(b, 0.12, 0.46, -0.36)
    ladder(b, X0 + 0.1, -0.33, Y0 - 0.01, G_TOP + 0.05)
    d.bucket(b, -0.16, -0.38, 0.0)
    return b


def variant_b():
    """«Леса»: a cottage with scaffolding on one side and a hoist."""
    b = Builder()
    X0, X1, Y0, Y1 = -0.3, 0.26, -0.1, 0.38
    zr = cottage(b, X0, X1, Y0, Y1, ridge='x')
    f = Facade(b, '-y', Y0)
    d.plank_door(f, X0 + 0.15)
    d.cross_window(f, X1 - 0.14, FOOTING + 0.18)
    sign_tools(Facade(b, '+x', X1), (Y0 + Y1) / 2, G_TOP + 0.03, w=0.2, h=0.14)   # on the side gable
    # scaffolding along the left wall: poles, two decks, cross braces
    sx = X0 - 0.14
    for y in (Y0 + 0.02, (Y0 + Y1) / 2, Y1 - 0.02):
        b.box(sx - 0.015, sx + 0.015, y - 0.015, y + 0.015, 0.0, 1.0, 'wood_light')
        b.box(X0 - 0.02, X0, y - 0.015, y + 0.015, 0.0, 0.95, 'wood_light')
    for z in (0.38, 0.78):
        b.box(sx - 0.02, X0, Y0 - 0.02, Y1 + 0.02, z, z + 0.025, 'wood_mid')
    b.rod((sx, Y0 + 0.02, 0.05), (sx, (Y0 + Y1) / 2, 0.75), 0.01, 'wood_mid')
    b.rod((sx, (Y0 + Y1) / 2, 0.05), (sx, Y1 - 0.02, 0.75), 0.01, 'wood_mid')
    # the hoist arm over the scaffold, a rope and a bucket of mortar
    b.box(sx - 0.015, sx + 0.015, Y0 + 0.005, Y0 + 0.035, 1.0, 1.12, 'wood_dark')
    b.rod((sx, Y0 + 0.02, 1.1), (sx - 0.2, Y0 - 0.06, 1.1), 0.016, 'wood_dark')
    b.rod((sx - 0.19, Y0 - 0.055, 1.1), (sx - 0.19, Y0 - 0.055, 0.42), 0.004, 'burlap')
    d.bucket(b, sx - 0.19, Y0 - 0.055, 0.36, r=0.04, color='wood_mid')
    stone_blocks(b, 0.18, -0.36)
    wheelbarrow(b, -0.1, -0.33)
    planks(b, sx - 0.05, sx + 0.25, -0.42, layers=2, w=0.06)
    d.crate(b, 0.38, 0.0, size=0.14, angle=15)
    return b


def variant_c():
    """«Каменщик»: stone ground floor, timber gable, a hanging sign, a mortar trough and dressed stone."""
    b = Builder()
    X0, X1, Y0, Y1 = -0.36, 0.22, -0.08, 0.38
    zr = cottage(b, X0, X1, Y0, Y1, upper='plaster', ground='stone_light', ridge='y')
    f = Facade(b, '-y', Y0)
    d.quoins(b, X0, Y0, -1, -1, FOOTING, G_TOP)
    d.quoins(b, X1, Y0, 1, -1, FOOTING, G_TOP)
    d.arch_door(f, (X0 + X1) / 2)
    d.gable_frame(f, (X0 + X1) / 2, (X1 - X0) / 2, G_TOP, zr)
    d.plain_window(Facade(b, '+x', X1), (Y0 + Y1) / 2, FOOTING, sill='stone_mid')
    d.chimney(b, X0 + 0.1, Y1 - 0.08, G_TOP, zr + 0.16)
    # a bracket over the door's right with the hanging sign
    bx = X1 + 0.02
    b.rod((bx, Y0 - 0.02, G_TOP - 0.02), (bx + 0.24, Y0 - 0.02, G_TOP - 0.02), 0.022, 'iron')
    for dx in (0.07, 0.2):
        b.rod((bx + dx, Y0 - 0.02, G_TOP - 0.02), (bx + dx, Y0 - 0.02, G_TOP - 0.08), 0.004, 'iron')
    sign = Facade(b, '-y', Y0 - 0.035)
    sign_tools(sign, bx + 0.135, G_TOP - 0.26, w=0.2, h=0.18)
    # the yard: a trough of mortar, dressed stone, a lime barrel, a trowel
    b.box(-0.3, -0.06, -0.42, -0.28, 0.0, 0.08, 'wood_mid')
    b.box(-0.28, -0.08, -0.4, -0.3, 0.06, 0.085, 'plaster_white')
    b.rod((-0.12, -0.35, 0.08), (-0.02, -0.3, 0.18), 0.01, 'wood_dark')          # the hoe in the mortar
    stone_blocks(b, 0.12, -0.38)
    d.stone_pile(b, 0.38, -0.2, size=0.12)
    d.barrel(b, 0.38, 0.12, r=0.07, h=0.18, top='plaster_white')
    b.box(0.0, 0.06, -0.3, -0.26, 0.085, 0.09, 'iron')                            # a trowel on the trough
    return b


LEVELS = [variant_a, variant_b, variant_c]
