"""The tower-defence mini-game's towers (the user, 2026-12-10; card Design/features/daily-minigames.md), three levels
each, on a build pad about one cell across (x/y -0.5..0.5), front (where they shoot) to -y.

Round 2 (the user: «не нравится, возьми за референс визуал из Clash of Clans»): the mobile-strategy LOOK in general, not
any of its buildings -- chunky, toy-like proportions; a wide heavy base of separate rounded stones; the weapon blown up
so it reads from far off; thick logs, iron straps, rich colours; each level visibly richer than the one before.

- Archer:   a log tower on a stone base, a railed platform under a red peaked roof; L2 a taller base, shields on the
            rail; L3 iron-capped logs, a blue-and-gold roof, banners.
- Cannon:   a fat drum of stones with a timber deck and a big black cannon on a wheeled carriage; L2 iron plates, a ball
            pile; L3 a longer gold-banded barrel, a gold rim.
- Mage:     a stone base and a slim shaft, a bulging purple roof, a big glowing orb held by gold claws; L2 taller, lit
            windows, more claws; L3 gold bands, a bigger orb, crystals floating round it.
- Ballista: a square stone keep with a giant crossbow on top; L2 iron-shod, bigger; L3 a double bow, gold fittings.

    blender --background <copy of Buildings-Size1-Models.blend> --python render_levels.py -- td_towers <out_dir>
    (TD_KIND=archer|cannon|mage|ballista picks the kind; LEVELS has three)
"""
import math
import os

from kit import Builder


def stone_drum(b, r, z0, z1, courses, colours=('stone_light', 'stone_mid'), n=10, inset=0.05):
    """A round wall of separate bevelled stones, courses staggered, round a dark core."""
    b.cylinder(0, 0, z0, z1, r - inset, 'stone_dark', sides=n, rot_deg=0)
    h = (z1 - z0) / courses
    for k in range(courses):
        off = (k % 2) * math.pi / n
        for i in range(n):
            a = 2 * math.pi * i / n + off
            hx = r * math.pi / n * 0.92
            b.zbox(r * math.cos(a) * 0.94, r * math.sin(a) * 0.94, z0 + k * h + 0.006, z0 + (k + 1) * h - 0.006,
                   0.07, hx, math.degrees(a), colours[(i + k) % len(colours)], bevel=0.022)


def stone_square(b, h0, z0, z1, courses, colours=('stone_light', 'stone_mid')):
    """A square block of separate bevelled stones, half-width h0."""
    b.box(-h0 + 0.05, h0 - 0.05, -h0 + 0.05, h0 - 0.05, z0, z1, 'stone_dark')
    h = (z1 - z0) / courses
    for k in range(courses):
        za, zb = z0 + k * h + 0.006, z0 + (k + 1) * h - 0.006
        n = 3
        step = 2 * h0 / n
        off = (k % 2) * step / 2
        for side in range(4):
            for i in range(n + 1):
                s0 = -h0 + i * step - off
                s1 = s0 + step - 0.012
                s0, s1 = max(s0, -h0), min(s1, h0)
                if s1 - s0 < 0.04:
                    continue
                c = colours[(i + k + side) % len(colours)]
                if side == 0:
                    b.box(s0, s1, -h0, -h0 + 0.12, za, zb, c, bevel=0.022)
                elif side == 1:
                    b.box(s0, s1, h0 - 0.12, h0, za, zb, c, bevel=0.022)
                elif side == 2:
                    b.box(-h0, -h0 + 0.12, s0, s1, za, zb, c, bevel=0.022)
                else:
                    b.box(h0 - 0.12, h0, s0, s1, za, zb, c, bevel=0.022)


def deck_round(b, r, z, colour='wood_mid'):
    b.cylinder(0, 0, z, z + 0.07, r, 'wood_dark', sides=12, rot_deg=0, bevel=0.01)
    for i in range(-3, 4):
        w = r * math.sqrt(max(0.0, 1 - (i * 0.24) ** 2)) * 0.92
        b.box(i * 0.11 * r / 0.4 - 0.05, i * 0.11 * r / 0.4 + 0.05, -w, w, z + 0.07, z + 0.1, colour, bevel=0.008)


def flag(b, x, y, z, h, colour='banner_red', tip='gold'):
    b.rod((x, y, z), (x, y, z + h), 0.022, 'wood_dark')
    b.prism([(0.0, 0.0), (0.0, -0.2), (0.28, -0.1)], (x, y + 0.008, z + h - 0.02), (1, 0, 0), (0, 0, 1), 0.016, colour, back_cap=True)
    b.ball(x, y, z + h, 0.035, 0.06, tip, sides=6)


# ------------------------------------------------------------------------------------------------- archer

def build_archer(level):
    b = Builder()
    base_top = 0.24 + 0.08 * (level - 1)
    stone_square(b, 0.42, 0, base_top, 2)
    deck = base_top + 0.58
    log = 'wood_dark' if level < 3 else 'wood_mid'
    for px in (-0.3, 0.3):
        for py in (-0.3, 0.3):
            b.rod((px * 1.12, py * 1.12, base_top), (px, py, deck), 0.075, log)
            if level == 3:
                b.cylinder(px, py, deck - 0.06, deck, 0.06, 'iron', sides=8)
    for z in (base_top + 0.18, base_top + 0.42):
        for (x0, y0, x1, y1) in ((-0.32, -0.32, 0.32, 0.32), (0.32, -0.32, -0.32, 0.32)):
            b.rod((x0, y0, z), (x1, y1, z + 0.12), 0.035, 'wood_mid')
    b.box(-0.44, 0.44, -0.44, 0.44, deck, deck + 0.09, 'wood_dark', bevel=0.015)
    for i in range(-3, 4):
        b.box(-0.42, 0.42, i * 0.115 - 0.05, i * 0.115 + 0.05, deck + 0.09, deck + 0.12, 'wood_mid', bevel=0.008)
    rail = deck + 0.12
    for px in (-0.4, 0.4):
        for py in (-0.4, 0.4):
            b.box(px - 0.045, px + 0.045, py - 0.045, py + 0.045, rail, rail + 0.62, log, bevel=0.012)
    for z in (rail + 0.14, rail + 0.26):
        b.box(-0.42, 0.42, -0.43, -0.38, z, z + 0.05, 'wood_mid', bevel=0.01)
        b.box(-0.42, 0.42, 0.38, 0.43, z, z + 0.05, 'wood_mid', bevel=0.01)
        b.box(-0.43, -0.38, -0.42, 0.42, z, z + 0.05, 'wood_mid', bevel=0.01)
        b.box(0.38, 0.43, -0.42, 0.42, z, z + 0.05, 'wood_mid', bevel=0.01)
    if level >= 2:
        for sx in (-0.2, 0.2):
            b.cylinder(sx, -0.44, rail + 0.04, rail + 0.06, 0.1, 'banner_red' if level == 2 else 'banner_blue', sides=8)
            b.box(sx - 0.1, sx + 0.1, -0.47, -0.44, rail + 0.02, rail + 0.26, 'banner_red' if level == 2 else 'banner_blue', bevel=0.02)
            b.box(sx - 0.03, sx + 0.03, -0.48, -0.47, rail + 0.08, rail + 0.2, 'gold')
    roof0 = rail + 0.62
    roof = 'roof_red' if level < 3 else 'roof_blue'
    b.box(-0.46, 0.46, -0.46, 0.46, roof0, roof0 + 0.06, 'wood_dark', bevel=0.012)
    b.pyramid(0, 0, roof0 + 0.06, 0.48, 0.48, roof0 + 0.46, roof, sides=4, rot_deg=45)
    if level == 3:
        b.pyramid(0, 0, roof0 + 0.4, 0.12, 0.12, roof0 + 0.62, 'gold', sides=4, rot_deg=45)
        flag(b, 0, 0, roof0 + 0.55, 0.32, 'banner_blue')
    else:
        flag(b, 0, 0, roof0 + 0.45, 0.28 if level == 2 else 0.2)
    return b


# ------------------------------------------------------------------------------------------------- cannon

def cannon(b, z, length, r, gold=False, plates=False):
    # the carriage: two cheeks, two big wheels, an axle
    for sx in (-0.13, 0.13):
        b.box(sx - 0.035, sx + 0.035, -0.12, 0.2, z, z + 0.2, 'wood_mid', bevel=0.012)
        b.hcylinder('x', (sx * 1.6, -0.02, z + 0.1), 0.03, 0.1, 'wood_dark', sides=10)
        b.hcylinder('x', (sx * 1.6, -0.02, z + 0.1), 0.035, 0.035, 'iron', sides=8)
    # the barrel, raised a little toward the front
    bz = z + 0.24
    b.hcylinder('y', (0, -length * 0.25, bz), length / 2, r, 'window', sides=10)
    b.ball(0, length * 0.28, bz - r * 0.9, r * 0.95, r * 1.8, 'window', sides=10)
    mz = -length * 0.25 - length / 2
    b.hcylinder('y', (0, mz, bz), 0.035, r * 1.32, 'iron' if not gold else 'gold', sides=10)
    for t in ((0.15, 0.5) if not gold else (0.05, 0.3, 0.55)):
        b.hcylinder('y', (0, mz + length * t + 0.04, bz), 0.02, r * 1.1, 'gold' if gold else 'iron', sides=10)
    if plates:
        b.box(-r * 0.7, r * 0.7, -0.05, 0.15, bz + r * 0.7, bz + r * 1.05, 'stone_mid', bevel=0.01)


def build_cannon(level, part='all'):
    """part: 'all' (renders), 'base' (the drum and deck) or 'top' (the turntable and the gun, which turns in the game)."""
    b = Builder()
    t = b if part != 'base' else Builder()
    base = b if part != 'top' else Builder()
    top = 0.44 + 0.1 * (level - 1)
    stone_drum(base, 0.46, 0, top, 2 + (level > 1))
    deck_round(base, 0.47, top)
    z = top + 0.1
    if level == 3:
        base.ring(0, 0, top + 0.07, top + 0.1, 0.46, 0.5, ['gold'], sides=12)
    t.cylinder(0, 0, z, z + 0.05, 0.24, 'stone_mid', sides=10, bevel=0.01)
    cannon(t, z + 0.05, 0.62 + 0.08 * (level - 1), 0.12 + 0.012 * (level - 1), gold=level == 3, plates=level >= 2)
    if level >= 2:
        for bx, by, bz in ((0.3, 0.2, 0), (0.37, 0.12, 0), (0.33, 0.29, 0), (0.33, 0.2, 0.07)):
            base.ball(bx, by, z + bz, 0.05, 0.1, 'window', sides=7)
    if level == 3:
        flag(base, -0.34, 0.26, z, 0.55)
    return b


# ------------------------------------------------------------------------------------------------- mage

def claws(b, z, r, n, colour='gold'):
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = math.cos(a), math.sin(a)
        b.rod((x * 0.1, y * 0.1, z), (x * r, y * r, z + 0.16), 0.03, colour)
        b.rod((x * r, y * r, z + 0.16), (x * r * 0.7, y * r * 0.7, z + 0.3), 0.025, colour)


def build_mage(level):
    b = Builder()
    stone_drum(b, 0.42, 0, 0.3, 2, n=8)
    shaft_top = 0.95 + 0.17 * (level - 1)
    b.frustum(0, 0, 0.3, shaft_top, 0.3, 0.24, 'stone_light', sides=8, rot_deg=0)
    for z in (0.5, 0.75) + ((1.0,) if level >= 2 else ()):
        if z > shaft_top - 0.12:
            continue
        b.ring(0, 0, z, z + 0.03, 0.26, 0.29, ['stone_mid'], sides=8)
    for k, z in enumerate((0.48, 0.78) + ((1.02,) if level == 3 else ())):
        a = math.radians(-90)
        b.box(-0.05, 0.05, -0.3, -0.24, z, z + 0.15, 'window_light' if level >= 2 else 'window', bevel=0.01)
    # a balcony, the bulging roof
    b.cylinder(0, 0, shaft_top, shaft_top + 0.06, 0.34, 'wood_dark', sides=8, rot_deg=0, bevel=0.01)
    roof = 'roof_purple' if level < 3 else 'roof_purple_dark'
    b.frustum(0, 0, shaft_top + 0.06, shaft_top + 0.2, 0.33, 0.4, roof, sides=8, rot_deg=0)
    b.pyramid(0, 0, shaft_top + 0.2, 0.4, 0.4, shaft_top + 0.56, roof, sides=8, rot_deg=0)
    if level == 3:
        b.ring(0, 0, shaft_top + 0.18, shaft_top + 0.22, 0.39, 0.43, ['gold'], sides=8)
        for z in (0.32, shaft_top - 0.05):
            b.ring(0, 0, z, z + 0.035, 0.27, 0.31, ['gold'], sides=8)
    # the orb in its gold claws
    cz = shaft_top + 0.5
    claws(b, cz, 0.14 + 0.02 * level, 3 + level)
    orb = 0.13 + 0.025 * (level - 1)
    b.ball(0, 0, cz + 0.12, orb, orb * 2, 'water', sides=10)
    b.ball(0, 0, cz + 0.12 + orb * 0.5, orb * 0.5, orb, 'window_light', sides=8)
    if level == 3:
        for i in range(5):
            a = 2 * math.pi * i / 5
            x, y, z = 0.36 * math.cos(a), 0.36 * math.sin(a), cz + 0.05 + 0.08 * (i % 2)
            b.pyramid(x, y, z, 0.03, 0.03, z + 0.1, 'water', sides=4, rot_deg=0)
            b.pyramid(x, y, z, 0.03, 0.03, z - 0.06, 'water', sides=4, rot_deg=0)
    return b


# ------------------------------------------------------------------------------------------------- ballista

def crossbow(b, z, scale, double=False, gold=False):
    trim = 'gold' if gold else 'iron'
    s = scale
    b.cylinder(0, 0, z, z + 0.06, 0.2 * s, 'wood_dark', sides=10, rot_deg=0)
    b.box(-0.07 * s, 0.07 * s, -0.5 * s, 0.28 * s, z + 0.1, z + 0.2, 'wood_mid', bevel=0.015)
    b.box(-0.08 * s, 0.08 * s, -0.05, 0.08, z + 0.06, z + 0.1, 'wood_dark')
    for row in ((0.0,) if not double else (0.0, 0.1)):
        zz = z + 0.18 + row
        for sx in (-1, 1):
            p0 = (0, -0.42 * s, zz)
            p1 = (sx * 0.26 * s, -0.36 * s, zz + 0.02)
            p2 = (sx * 0.46 * s, -0.22 * s, zz + 0.04)
            b.rod(p0, p1, 0.06 * s, 'wood_dark')
            b.rod(p1, p2, 0.05 * s, 'wood_dark')
            b.ball(p2[0], p2[1], p2[2] - 0.03, 0.035 * s, 0.07 * s, trim, sides=6)
            b.rod(p2, (0, 0.14 * s, zz), 0.014, 'burlap')
        b.box(-0.06 * s, 0.06 * s, -0.46 * s, -0.38 * s, zz - 0.06, zz + 0.04, trim, bevel=0.01)
    # the bolt
    bz = z + 0.24
    b.rod((0, -0.62 * s, bz), (0, 0.12 * s, bz), 0.035 * s, 'wood_light')
    b.pyramid(0, -0.64 * s, bz - 0.04, 0.045 * s, 0.045 * s, bz + 0.04, trim, sides=4)
    b.zbox(0, -0.72 * s, bz - 0.025, bz + 0.025, 0.012, 0.06 * s, 0, trim)


def build_ballista(level, part='all'):
    """part: 'all' (renders), 'base' (the stone block and deck) or 'top' (the crossbow, which turns in the game)."""
    b = Builder()
    t = b if part != 'base' else Builder()
    base = b if part != 'top' else Builder()
    top = 0.5 + 0.14 * (level - 1)
    stone_square(base, 0.44, 0, top, 2 + (level > 1))
    base.box(-0.46, 0.46, -0.46, 0.46, top, top + 0.07, 'wood_dark', bevel=0.015)
    for i in range(-3, 4):
        base.box(-0.44, 0.44, i * 0.12 - 0.054, i * 0.12 + 0.054, top + 0.07, top + 0.1, 'wood_mid', bevel=0.008)
    if level >= 2:
        for px in (-0.42, 0.42):
            for py in (-0.42, 0.42):
                base.box(px - 0.06, px + 0.06, py - 0.06, py + 0.06, top + 0.1, top + 0.24, 'stone_light', bevel=0.02)
                if level == 3:
                    base.box(px - 0.065, px + 0.065, py - 0.065, py + 0.065, top + 0.24, top + 0.27, 'gold')
    crossbow(t, top + 0.1, 1.0 + 0.1 * (level - 1), double=level == 3, gold=level == 3)
    if level == 3:
        flag(base, 0.4, 0.4, top + 0.27, 0.5, 'banner_blue')
    return b


# ------------------------------------------------------------------------------------------------- ruin

def build_ruin(level=1):
    """A build place: the broken stump of an old tower -- a ring of stones with gaps, fallen blocks, a charred beam,
    moss. `level` picks one of three looks so a row of ruins is not identical."""
    b = Builder()
    v = level - 1
    r, n = 0.42, 10
    b.cylinder(0, 0, 0, 0.04, 0.5, 'cobble', sides=12, rot_deg=0)
    heights = [0.34, 0.22, 0.12, 0.0, 0.08, 0.28, 0.4, 0.18, 0.0, 0.1]
    for i in range(n):
        hh = heights[(i + v * 3) % n]
        if hh <= 0:
            continue
        a = 2 * math.pi * i / n
        hx = r * math.pi / n * 0.92
        z = 0.04
        k = 0
        while z < hh:
            top = min(hh, z + 0.12)
            b.zbox(r * math.cos(a), r * math.sin(a), z, top - 0.006, 0.07, hx, math.degrees(a) + (k % 2) * 4,
                   ('stone_light', 'stone_mid')[(i + k) % 2], bevel=0.022)
            z, k = top, k + 1
        if hh > 0.25:
            b.ball(r * math.cos(a), r * math.sin(a), hh - 0.02, 0.07, 0.06, 'grass', sides=6)
    for (x, y, ang) in ((0.55, -0.2, 30), (-0.52, 0.3, 70), (0.2, 0.55, 10))[: 2 + (v % 2)]:
        b.zbox(x, y, 0.0, 0.09, 0.08, 0.06, ang + v * 20, 'stone_mid', bevel=0.02)
    b.rod((-0.25 + 0.1 * v, -0.15, 0.05), (0.2, 0.2 - 0.1 * v, 0.2), 0.045, 'wood_dark')
    b.cylinder(0, 0, 0.04, 0.06, 0.3, 'stone_dark', sides=10, rot_deg=0)
    for (x, y) in ((-0.1, 0.12), (0.14, -0.08))[: 1 + (v != 1)]:
        b.ball(x, y, 0.05, 0.06, 0.05, 'stone_mid', sides=6)
    return b


KIND = os.environ.get('TD_KIND', 'cannon')
BUILD = {'ruin': build_ruin, 'archer': build_archer, 'cannon': build_cannon, 'mage': build_mage, 'ballista': build_ballista}[KIND]
LEVELS = [lambda n=n: BUILD(n) for n in range(1, 4)]
