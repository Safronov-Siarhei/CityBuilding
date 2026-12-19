"""Mock-up: a tutorial clip in a small parchment window over the game (concept for the user, 2026-12-19).
python Tools/ui/tutorial_clip_mock.py <clip name> <background png> <caption> <out png>"""
import sys, glob, os
from PIL import Image, ImageDraw, ImageFont

name, bg, caption, out = sys.argv[1:5]
skin = 'Assets/_Project/Resources/HudSkins/Classic/'
def nine(img, w, h, b):
    l, t, r, bt = b
    W, H = img.size
    o = Image.new('RGBA', (w, h))
    parts = [((0, 0, l, t), (0, 0, l, t)), ((W - r, 0, W, t), (w - r, 0, w, t)), ((0, H - bt, l, H), (0, h - bt, l, h)), ((W - r, H - bt, W, H), (w - r, h - bt, w, h)),
             ((l, 0, W - r, t), (l, 0, w - r, t)), ((l, H - bt, W - r, H), (l, h - bt, w - r, h)), ((0, t, l, H - bt), (0, t, l, h - bt)), ((W - r, t, W, H - bt), (w - r, t, w, h - bt)),
             ((l, t, W - r, H - bt), (l, t, w - r, h - bt))]
    for src, dst in parts:
        piece = img.crop(src).resize((dst[2] - dst[0], dst[3] - dst[1]), Image.LANCZOS)
        o.paste(piece, dst[:2])
    return o
base = Image.open(bg).convert('RGBA').resize((1920, 1080))
frame = Image.open(sorted(glob.glob(f'playtest_shots/clips/{name}/f*.png'))[44]).convert('RGBA')
cw, ch = 440, 275
panel = nine(Image.open(skin + 'panel.png').convert('RGBA'), cw + 60, ch + 120, (46, 56, 46, 46))
panel.paste(frame.resize((cw, ch), Image.LANCZOS), (30, 30))
d = ImageDraw.Draw(panel)
font = ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf', 28)
d.text(((cw + 60) // 2, ch + 70), caption, font=font, fill=(70, 45, 25), anchor='mm')
base.alpha_composite(panel, (130, 430))
base.convert('RGB').save(out, quality=90)
print(out)
