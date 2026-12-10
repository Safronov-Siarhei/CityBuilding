"""The tower-defence mini-game's towers (the user, 2026-12-10; card Design/features/daily-minigames.md), three levels
each, on a build pad about one cell across (x/y -0.5..0.5), front (where they shoot) to -y. The archer is the game's own
Tower1 (levels 1-3); these are the three new kinds:

- Cannon:   a squat round stone bastion with a battlemented top and a black iron cannon; L2 taller with a red flag and
            a stack of balls; L3 two barrels, iron bands, a gold rim.
- Mage:     a slender round stone tower under a purple cone with a glowing crystal over it; L2 lit windows and a
            second crystal ring; L3 a taller, glazed roof, gold bands, a big crystal crown.
- Ballista: a timber platform on a stone base with a bolt-thrower on top; L2 a stone base and a roof-less parapet;
            L3 a double bow, iron-shod, gold fittings.

    blender --background <copy of Buildings-Size1-Models.blend> --python render_levels.py -- td_towers <out_dir>
    (TD_KIND=cannon|mage|ballista picks the kind; LEVELS has three)
"""
import math
import os

import details as d
from details import FOOTING
from kit import Builder, Facade


def battlement(b, r, z, h, color, n=10):
    for i in range(n):
        a = 2 * math.pi * i / n
        b.zbox(r * math.cos(a), r * math.sin(a), z, z + h, 0.045, 0.035, math.degrees(a), color)


def cannon_barrel(b, x, y, z, length=0.42, r=0.075):
    # a black barrel pointing forward (-y), a muzzle ring, a wooden carriage
    b.box(x - 0.09, x + 0.09, y - 0.1, y + 0.14, z, z + 0.08, 'wood_dark')
    for wx in (x - 0.1, x + 0.1):
        b.hcylinder('x', (wx, y - 0.02, z + 0.06), 0.018, 0.065, 'wood_mid', sides=8)
    b.hcylinder('y', (x, y - length * 0.35, z + 0.14), length / 2, r, 'iron', sides=8)
    b.hcylinder('y', (x, y - length * 0.35 - length / 2, z + 0.14), 0.02, r * 1.25, 'stone_dark', sides=8)
    b.ball(x, y + length * 0.18, z + 0.1, r * 0.9, r * 1.6, 'iron', sides=8)


def build_cannon(level):
    b = Builder()
    r = 0.4
    top = 0.62 + 0.18 * (level - 1)
    d.footing(b, -0.46, 0.46, -0.46, 0.46)
    b.cylinder(0, 0, FOOTING, top, r, 'stone_light', sides=10, bevel=0.01)
    for z in [FOOTING + 0.15 + 0.16 * k for k in range(int((top - FOOTING) / 0.16))]:
        b.ring(0, 0, z, z + 0.015, r - 0.01, r + 0.008, ['stone_mid'], sides=10)
    b.ring(0, 0, top, top + 0.06, r - 0.06, r + 0.04, ['stone_mid'], sides=10)
    b.cylinder(0, 0, top, top + 0.03, r - 0.06, 'cobble', sides=10)
    battlement(b, r + 0.0, top + 0.06, 0.1, 'stone_light')
    d.plank_door(Facade(b, '-y', -r + 0.02), 0, w=0.16, h=0.26)
    if level == 1:
        cannon_barrel(b, 0, 0.02, top + 0.03)
    elif level == 2:
        cannon_barrel(b, 0, 0.02, top + 0.03, 0.48, 0.085)
        for k, (bx, by) in enumerate(((0.2, 0.16), (0.27, 0.12), (0.23, 0.2))):
            b.ball(bx, by, top + 0.03, 0.035, 0.07, 'iron', sides=6)
        b.rod((-0.28, 0.2, top + 0.03), (-0.28, 0.2, top + 0.52), 0.016, 'wood_dark')
        b.prism([(0.0, 0.0), (0.0, -0.16), (0.22, -0.08)], (-0.28, 0.2, top + 0.5), (1, 0, 0), (0, 0, 1), 0.01, 'banner_red', back_cap=True)
    else:
        cannon_barrel(b, -0.13, 0.02, top + 0.03, 0.48, 0.085)
        cannon_barrel(b, 0.13, 0.02, top + 0.03, 0.48, 0.085)
        b.ring(0, 0, top + 0.06, top + 0.08, r + 0.03, r + 0.06, ['gold'], sides=10)
        for z in (FOOTING + 0.2, top - 0.1):
            b.ring(0, 0, z, z + 0.03, r, r + 0.02, ['iron'], sides=10)
        b.rod((0, 0.3, top + 0.03), (0, 0.3, top + 0.6), 0.016, 'wood_dark')
        b.prism([(0.0, 0.0), (0.0, -0.18), (0.26, -0.09)], (0, 0.3, top + 0.58), (1, 0, 0), (0, 0, 1), 0.01, 'banner_red', back_cap=True)
        b.ball(0, 0.3, top + 0.6, 0.03, 0.05, 'gold', sides=6)
    return b


def crystal(b, x, y, z, h, color='water'):
    b.frustum(x, y, z, z + h * 0.35, h * 0.12, h * 0.22, color, sides=6, rot_deg=0)
    b.pyramid(x, y, z + h * 0.35, h * 0.22, h * 0.22, z + h, color, sides=6, rot_deg=0)
    b.pyramid(x, y, z, h * 0.12, h * 0.12, z - h * 0.25, color, sides=6, rot_deg=0)


def build_mage(level):
    b = Builder()
    r = 0.3 if level < 3 else 0.33
    top = 1.15 + 0.2 * (level - 1)
    d.footing(b, -0.42, 0.42, -0.42, 0.42)
    b.cylinder(0, 0, FOOTING, 0.22, 0.4, 'stone_mid', sides=8)
    b.frustum(0, 0, 0.22, top, r + 0.05, r, 'stone_light', sides=8)
    d.plank_door(Facade(b, '-y', -0.38), 0, w=0.16, h=0.24)
    # windows up the shaft
    for k, z in enumerate((0.55, 0.85) + ((1.15,) if level == 3 else ())):
        for ang in (0, 120, 240):
            a = math.radians(ang - 90)
            x, y = (r + 0.03) * math.cos(a), (r + 0.03) * math.sin(a)
            b.zbox(x, y, z, z + 0.14, 0.035, 0.012, math.degrees(a) + 90, 'window_light' if level >= 2 else 'window')
    if level >= 2:
        b.ring(0, 0, top - 0.04, top, r + 0.02, r + 0.07, ['gold' if level == 3 else 'stone_mid'], sides=8)
    # the cone roof
    eave = r + 0.1
    roof_top = top + (0.62 if level == 3 else 0.55)
    b.pyramid(0, 0, top, eave, eave, roof_top, 'roof_purple' if level < 3 else 'roof_purple_dark', sides=8, rot_deg=22.5)
    if level == 3:
        b.ring(0, 0, top, top + 0.04, eave - 0.02, eave + 0.02, ['gold'], sides=8)
        b.pyramid(0, 0, roof_top - 0.12, 0.05, 0.05, roof_top + 0.04, 'gold', sides=8, rot_deg=22.5)
    # the crystal over it
    crystal(b, 0, 0, roof_top + 0.12, 0.26 if level < 3 else 0.34)
    if level >= 2:
        for ang in range(0, 360, 90 if level == 2 else 60):
            a = math.radians(ang)
            crystal(b, 0.2 * math.cos(a), 0.2 * math.sin(a), roof_top + 0.05, 0.09)
    if level == 3:
        for z in (0.3, top - 0.25):
            b.ring(0, 0, z, z + 0.025, r + 0.03, r + 0.06, ['gold'], sides=8)
    return b


def ballista(b, z, double=False, gold=False):
    trim = 'gold' if gold else 'iron'
    # the stock along -y, a turntable, the bow across the front
    b.cylinder(0, 0, z, z + 0.05, 0.16, 'wood_dark', sides=8)
    b.box(-0.055, 0.055, -0.36, 0.24, z + 0.12, z + 0.2, 'wood_mid')
    b.box(-0.05, 0.05, -0.02, 0.06, z + 0.05, z + 0.14, 'wood_dark')
    for k in ((0,) if not double else (-0.06, 0.06)):
        zz = z + 0.17 + (0.0 if not double else 0.05 + k * 0)
        b.rod((0, -0.3, zz), (-0.34, -0.14, zz + 0.03), 0.035, 'wood_dark')
        b.rod((0, -0.3, zz), (0.34, -0.14, zz + 0.03), 0.035, 'wood_dark')
        b.rod((-0.34, -0.14, zz + 0.03), (0, 0.08, zz), 0.01, 'burlap')
        b.rod((0.34, -0.14, zz + 0.03), (0, 0.08, zz), 0.01, 'burlap')
        if double:
            z += 0.07
    b.rod((0, -0.5, z + 0.22), (0, 0.06, z + 0.22), 0.028, 'wood_light')
    b.pyramid(0, -0.48, z + 0.18, 0.03, 0.03, z + 0.22, trim, sides=4)
    b.box(-0.05, 0.05, -0.36, -0.3, z + 0.1, z + 0.2, trim)


def build_ballista(level):
    b = Builder()
    d.footing(b, -0.46, 0.46, -0.46, 0.46)
    if level == 1:
        top = 0.62
        b.box(-0.38, 0.38, -0.38, 0.38, FOOTING, 0.2, 'stone_mid', bevel=0.01)
        for px in (-0.32, 0.32):
            for py in (-0.32, 0.32):
                b.box(px - 0.04, px + 0.04, py - 0.04, py + 0.04, 0.2, top, 'wood_dark')
        b.rod((-0.32, -0.32, 0.3), (0.32, 0.32, top - 0.05), 0.02, 'wood_mid')
        b.rod((0.32, -0.32, 0.3), (-0.32, 0.32, top - 0.05), 0.02, 'wood_mid')
        b.box(-0.42, 0.42, -0.42, 0.42, top, top + 0.06, 'wood_mid')
    else:
        top = 0.7 if level == 2 else 0.86
        b.box(-0.4, 0.4, -0.4, 0.4, FOOTING, top, 'stone_light', bevel=0.01)
        for z in (0.3, 0.5) + ((0.7,) if level == 3 else ()):
            b.box(-0.405, 0.405, -0.405, 0.405, z, z + 0.015, 'stone_mid')
        d.plank_door(Facade(b, '-y', -0.4), 0, w=0.16, h=0.26)
        b.box(-0.44, 0.44, -0.44, 0.44, top, top + 0.06, 'stone_mid')
        d.merlons(b, 'x', -0.44, 0.44, 0.38, 0.44, top + 0.06, 'stone_light')
        d.merlons(b, 'y', -0.44, 0.44, 0.38, 0.44, top + 0.06, 'stone_light')
        d.merlons(b, 'y', -0.44, 0.44, -0.44, -0.38, top + 0.06, 'stone_light')
    ballista(b, top + 0.06, double=level == 3, gold=level == 3)
    if level == 3:
        b.rod((0.36, 0.36, top + 0.06), (0.36, 0.36, top + 0.62), 0.016, 'wood_dark')
        b.prism([(0.0, 0.0), (0.0, -0.16), (0.22, -0.08)], (0.36, 0.36, top + 0.6), (1, 0, 0), (0, 0, 1), 0.01, 'banner_blue', back_cap=True)
    return b


KIND = os.environ.get('TD_KIND', 'cannon')
BUILD = {'cannon': build_cannon, 'mage': build_mage, 'ballista': build_ballista}[KIND]
LEVELS = [lambda n=n: BUILD(n) for n in range(1, 4)]
