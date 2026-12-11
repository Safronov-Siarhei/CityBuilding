"""The ore match-3's crystal scale as a glass tube (the user picked concept «Колба», 2026-12-11; the crystal smaller and
higher, no «+1»). Writes the layers the game stacks into Assets/_Project/UI/MiniGame/, all on one 176x760 canvas so they
line up when stretched over the same rect:
  M3_TubeBack.png   gold frame + dark glass
  M3_TubeLiquid.png the violet potion over the whole glass (the game shows it as a vertical Filled image)
  M3_TubeFront.png  glass highlight, gold notches each quarter, the gold cup on top
  M3_TubeSurface.png the bright potion surface (moved to the level), M3_Bubble.png one rising bubble
and a preview Design/concepts/minigame-match3/Bar_1b_Game.png.

    python Tools/minigame/m3_tube.py"""
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', '_Project', 'UI', 'MiniGame')
CRYSTAL = os.path.join(ROOT, 'Assets', '_Project', 'UI', 'Icons', 'Res_UpgradeCrystal.png')
W, H = 176, 760
CX = 88
HW = 36                      # glass half width
GT, GB = 62, 728             # glass top, bottom
GOLD, GOLD_L, GOLD_D = (232, 184, 72, 255), (255, 226, 140, 255), (130, 84, 24, 255)
# the potion spans these canvas fractions from the bottom (the game maps 0..1 points onto them)
LIQ_BOTTOM = (H - (GB - 6)) / H
LIQ_TOP = (H - (GT + 6)) / H


def back():
    img = Image.new('RGBA', (W, H), 0)
    sh = Image.new('RGBA', (W, H), 0)
    ImageDraw.Draw(sh).rounded_rectangle((CX - HW - 14, GT - 10, CX + HW + 18, GB + 18), HW + 16, fill=(0, 0, 0, 150))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(7)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((CX - HW - 16, GT - 16, CX + HW + 16, GB + 16), HW + 16, fill=GOLD_D)
    d.rounded_rectangle((CX - HW - 12, GT - 12, CX + HW + 12, GB + 12), HW + 12, fill=GOLD)
    d.rounded_rectangle((CX - HW - 6, GT - 6, CX + HW + 6, GB + 6), HW + 6, fill=GOLD_D)
    d.rounded_rectangle((CX - HW, GT, CX + HW, GB), HW, fill=(34, 22, 46, 255))
    return img


def liquid():
    img = Image.new('RGBA', (W, H), 0)
    grad = Image.new('RGBA', (W, H), 0)
    gd = ImageDraw.Draw(grad)
    for y in range(GT, GB):
        t = (y - GT) / (GB - GT)
        gd.line([(0, y), (W, y)], fill=(int(214 - 110 * t), int(156 - 100 * t), int(255 - 60 * t), 255))
    # a lighter band on the left, a darker one on the right: reads as a round tube
    gd.rectangle((CX - HW, GT, CX - HW + 14, GB), fill=None)
    mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((CX - HW + 6, GT + 6, CX + HW - 6, GB - 6), HW - 6, fill=255)
    img.paste(grad, (0, 0), mask)
    shade = Image.new('RGBA', (W, H), 0)
    sd = ImageDraw.Draw(shade)
    sd.rectangle((CX + HW - 22, 0, CX + HW, H), fill=(40, 10, 80, 90))
    sd.rectangle((CX - HW, 0, CX - HW + 16, H), fill=(255, 230, 255, 50))
    img.alpha_composite(Image.composite(shade, Image.new('RGBA', (W, H), 0), mask))
    return img


def front():
    img = Image.new('RGBA', (W, H), 0)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((CX - HW + 10, GT + 24, CX - HW + 22, GB - 30), 6, fill=(255, 255, 255, 80))
    d.rounded_rectangle((CX + HW - 16, GT + 40, CX + HW - 11, GT + 160), 3, fill=(255, 255, 255, 50))
    for q in (1, 2, 3):
        y = GB - (GB - GT) * q / 4
        d.polygon([(CX + HW + 14, y), (CX + HW + 32, y - 10), (CX + HW + 32, y + 10)], fill=GOLD_L, outline=GOLD_D)
    # the cup on top
    d.ellipse((CX - 50, 18, CX + 50, 58), fill=GOLD, outline=GOLD_D, width=4)
    d.ellipse((CX - 38, 24, CX + 38, 44), fill=GOLD_D)
    return img


def surface():
    img = Image.new('RGBA', (72, 20), 0)
    ImageDraw.Draw(img).ellipse((2, 2, 70, 18), fill=(240, 218, 255, 255))
    return img.filter(ImageFilter.GaussianBlur(1))


def bubble():
    img = Image.new('RGBA', (24, 24), 0)
    d = ImageDraw.Draw(img)
    d.ellipse((2, 2, 22, 22), outline=(245, 228, 255, 255), width=3)
    d.ellipse((7, 6, 11, 10), fill=(255, 255, 255, 220))
    return img


def main():
    layers = {'M3_TubeBack': back(), 'M3_TubeLiquid': liquid(), 'M3_TubeFront': front(),
              'M3_TubeSurface': surface(), 'M3_Bubble': bubble()}
    for name, im in layers.items():
        im.save(os.path.join(OUT, name + '.png'), optimize=True)
        print(name, os.path.getsize(os.path.join(OUT, name + '.png')))
    # preview at 62% full, as the game stacks it, with the crystal small and above the cup
    f = 0.62
    pv = Image.new('RGBA', (W + 40, H + 120), (46, 36, 30, 255))
    ox, oy = 20, 100
    pv.alpha_composite(layers['M3_TubeBack'], (ox, oy))
    frac = LIQ_BOTTOM + (LIQ_TOP - LIQ_BOTTOM) * f
    cut = int(H * (1 - frac))
    liq = layers['M3_TubeLiquid'].crop((0, cut, W, H))
    pv.alpha_composite(liq, (ox, oy + cut))
    s = layers['M3_TubeSurface']
    pv.alpha_composite(s, (ox + CX - s.width // 2, oy + cut - s.height // 2))
    for bx, by in ((-12, 120), (10, 220), (-4, 320)):
        pv.alpha_composite(layers['M3_Bubble'], (ox + CX + bx - 12, oy + cut + by))
    pv.alpha_composite(layers['M3_TubeFront'], (ox, oy))
    c = Image.open(CRYSTAL).convert('RGBA')
    c = c.resize((int(c.width * 96 / c.height), 96), Image.LANCZOS)
    pv.alpha_composite(c, (ox + CX - c.width // 2, oy - 62))
    pv.convert('RGB').save(os.path.join(ROOT, 'Design', 'concepts', 'minigame-match3', 'Bar_1b_Game.png'))


main()
