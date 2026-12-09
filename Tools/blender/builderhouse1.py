"""The Builder's House (Дом строителя; the user, 2026-12-09, card builders-house.md), levels 1-5, from concept C
«Каменщик» (the user's pick): a stone ground floor under a timber gable, a hanging sign with a crossed hammer and
trowel, a mortar trough, dressed stone. Footprint 1x1 (x/y -0.5..0.5), front to -y, City (orange roofs).

  1  the concept as approved;
  2  a lantern by the door, a ladder on the side wall, a crate of tools, more dressed stone;
  3  a tool shed lean-to on the right (shed roof), a finial on the ridge, a pennant on the chimney;
  4  the roofs glazed (gold diamonds, the level-4 rule), a hammer weathervane;
  5  the roofs gilded (level 5, like the Cottage).
"""
import details as d
from details import FOOTING, G_TOP
from kit import Builder, Facade
from builderhouse_concepts import cottage, sign_tools, stone_blocks

X0, X1, Y0, Y1 = -0.36, 0.22, -0.08, 0.38


def build(level):
    b = Builder()
    zr = cottage(b, X0, X1, Y0, Y1, upper='plaster', ground='stone_light', ridge='y')
    xc, yc, hs = (X0 + X1) / 2, (Y0 + Y1) / 2, (X1 - X0) / 2
    f = Facade(b, '-y', Y0)
    d.quoins(b, X0, Y0, -1, -1, FOOTING, G_TOP)
    d.quoins(b, X1, Y0, 1, -1, FOOTING, G_TOP)
    d.arch_door(f, xc)
    d.gable_frame(f, xc, hs, G_TOP, zr)
    d.plain_window(Facade(b, '+x', X1), yc, FOOTING, sill='stone_mid')
    d.chimney(b, X0 + 0.1, Y1 - 0.08, G_TOP, zr + 0.16)
    # the hanging sign on its bracket
    bx = X1 + 0.02
    b.rod((bx, Y0 - 0.02, G_TOP - 0.02), (bx + 0.24, Y0 - 0.02, G_TOP - 0.02), 0.022, 'iron')
    for dx in (0.07, 0.2):
        b.rod((bx + dx, Y0 - 0.02, G_TOP - 0.02), (bx + dx, Y0 - 0.02, G_TOP - 0.08), 0.004, 'iron')
    sign_tools(Facade(b, '-y', Y0 - 0.035), bx + 0.135, G_TOP - 0.26, w=0.2, h=0.18)
    # the yard: mortar trough, dressed stone, lime barrel, trowel
    b.box(-0.3, -0.06, -0.42, -0.28, 0.0, 0.08, 'wood_mid')
    b.box(-0.28, -0.08, -0.4, -0.3, 0.06, 0.085, 'plaster_white')
    b.rod((-0.12, -0.35, 0.08), (-0.02, -0.3, 0.18), 0.01, 'wood_dark')
    b.box(0.0, 0.06, -0.3, -0.26, 0.085, 0.09, 'iron')
    stone_blocks(b, 0.12, -0.38)
    d.stone_pile(b, 0.38, -0.2, size=0.12)
    d.barrel(b, 0.38, 0.12, r=0.07, h=0.18, top='plaster_white')

    if level >= 2:
        d.wall_lantern(f, xc - 0.16, G_TOP - 0.18)
        # a ladder against the left wall, a crate of tools by the trough
        for dy in (-0.045, 0.045):
            b.rod((X0 - 0.16, yc + dy, 0.0), (X0 - 0.01, yc + dy, G_TOP + 0.08), 0.012, 'wood_light')
        for k in range(1, 6):
            t = k / 6
            b.rod((X0 - 0.16 + 0.15 * t, yc - 0.045, (G_TOP + 0.08) * t), (X0 - 0.16 + 0.15 * t, yc + 0.045, (G_TOP + 0.08) * t),
                  0.008, 'wood_mid')
        d.crate(b, -0.42, -0.2, size=0.12, angle=10)
        b.rod((-0.44, -0.2, 0.12), (-0.38, -0.17, 0.2), 0.008, 'wood_light')          # handles out of the crate
        b.rod((-0.41, -0.23, 0.12), (-0.43, -0.25, 0.19), 0.008, 'wood_light')
        stone_blocks(b, 0.3, -0.42)
    if level >= 3:
        # a tool shed against the back of the right wall, under a lean-to roof
        sx0, sx1, sy0, sy1 = X1, 0.46, Y1 - 0.2, Y1
        b.box(sx0, sx1, sy0, sy1, 0.0, 0.4, 'wood_mid', bevel=0.01)
        sf = Facade(b, '-y', sy0)
        sf.rect(sx0 + 0.06, sx1 - 0.06, 0.02, 0.32, 0.015, 'door')
        sf.rect(sx0 + 0.04, sx1 - 0.04, 0.32, 0.35, 0.02, 'wood_dark')
        d.shed_roof(b, 'y', sy0 - 0.04, sy1 + 0.04, X1, sx1 + 0.03, 0.52, 0.38, color='roof_orange', dark='roof_orange_dark')
        if level >= 4:
            d.glazed_shed(b, 'y', sy0 - 0.04, sy1 + 0.04, X1, sx1 + 0.03, 0.52, 0.38, 'roof_orange_dark')
        d.finial(b, xc, Y0 - 0.03, zr + 0.04, h=0.12)
        d.pennant(b, X0 + 0.1, Y1 - 0.08, zr + 0.16, h=0.28, color='banner_red', length=0.15)
    if level >= 4:
        d.glazed(b, xc, yc, 'y', (Y1 - Y0) / 2 + 0.06, hs, G_TOP, 'roof_orange_dark')
        # a hammer weathervane on the back end of the ridge
        vy = Y1 + 0.02
        b.rod((xc, vy, zr), (xc, vy, zr + 0.22), 0.012, 'iron')
        b.box(xc - 0.07, xc + 0.03, vy - 0.01, vy + 0.01, zr + 0.17, zr + 0.19, 'gold')
        b.box(xc + 0.03, xc + 0.07, vy - 0.025, vy + 0.025, zr + 0.15, zr + 0.21, 'gold')
    if level == 5:
        d.gild_roofs(b)
    return b


LEVELS = [lambda n=n: build(n) for n in range(1, 6)]
