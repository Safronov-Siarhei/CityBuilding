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
