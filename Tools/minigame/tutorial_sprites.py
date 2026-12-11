"""Sprites of the mini-games' tutorial overlay (2026-12-11): the approved 3D glove (Tools/blender/tutorial_hand.py render,
cropped, fingertip at the top), a soft hole for the dim (transparent middle, opaque edges) and the gold ring around it.

    python Tools/minigame/tutorial_sprites.py
writes Assets/_Project/UI/MiniGame/Tut_Hand.png, Tut_Hole.png, Tut_Ring.png."""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(R, 'Assets/_Project/UI/MiniGame')

hand = Image.open(os.path.join(R, 'Design/concepts/minigame-tutorials/Hand_Glove.png')).convert('RGBA')
hand = hand.crop(hand.split()[3].getbbox())
h = 256
hand = hand.resize((round(hand.width * h / hand.height), h), Image.LANCZOS)
hand.save(os.path.join(OUT, 'Tut_Hand.png'))
al = hand.split()[3]
xs = [x for x in range(hand.width) if al.getpixel((x, 4)) > 40]
print('hand', hand.size, 'tip x', sum(xs) / len(xs) / hand.width)

S = 256
hole = Image.new('L', (S, S), 255)
px = hole.load()
for y in range(S):
    for x in range(S):
        d = math.hypot(x + 0.5 - S / 2, y + 0.5 - S / 2) / (S / 2)
        px[x, y] = int(255 * min(1.0, max(0.0, (d - 0.78) / 0.2)))
img = Image.new('RGBA', (S, S), (255, 255, 255, 0))
img.putalpha(hole)
img.save(os.path.join(OUT, 'Tut_Hole.png'))

K = 4
ring = Image.new('RGBA', (S * K, S * K), (0, 0, 0, 0))
d = ImageDraw.Draw(ring)
d.ellipse((10 * K, 10 * K, (S - 10) * K, (S - 10) * K), outline=(255, 214, 90, 255), width=9 * K)
ring = ring.resize((S, S), Image.LANCZOS)
glow = ring.filter(ImageFilter.GaussianBlur(5))
out = Image.alpha_composite(glow, ring)
out.save(os.path.join(OUT, 'Tut_Ring.png'))
print('ok')

# rectangular variants (the user, 2026-12-11: a rectangle round the two match-3 pieces, not an oval), 9-sliced:
# the hole's dim edge and the gold frame, rounded corners, border 40 px
S2, B = 128, 40
K = 4
m = Image.new('L', (S2 * K, S2 * K), 255)
ImageDraw.Draw(m).rounded_rectangle((14 * K, 14 * K, (S2 - 14) * K, (S2 - 14) * K), 18 * K, fill=0)
m = m.resize((S2, S2), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))
img = Image.new('RGBA', (S2, S2), (255, 255, 255, 0))
img.putalpha(m)
img.save(os.path.join(OUT, 'Tut_HoleRect.png'))
fr = Image.new('RGBA', (S2 * K, S2 * K), (0, 0, 0, 0))
ImageDraw.Draw(fr).rounded_rectangle((12 * K, 12 * K, (S2 - 12) * K, (S2 - 12) * K), 20 * K, outline=(255, 214, 90, 255), width=8 * K)
fr = fr.resize((S2, S2), Image.LANCZOS)
Image.alpha_composite(fr.filter(ImageFilter.GaussianBlur(4)), fr).save(os.path.join(OUT, 'Tut_RingRect.png'))
print('rect ok')
