"""Icons of the two Play Games leaderboards (the user, 2026-11-28: «сделай два значка»), 512 x 512 PNG for Play Console
(Сервисы Play Games → Рейтинги игроков → Значок). The «Доска славы» medallion of the Invasion hall redrawn large: gold
rim, purple field, laurel, trophy; a sun badge for «Invasion: Day», a calendar «7» for «Invasion: Week» -- no words,
so one picture serves every language.

    python Tools/store/leaderboard_icons.py  ->  Design/store/Leaderboard_Day.png, Leaderboard_Week.png
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
OUT = R + 'Design/store/'
FONT = R + 'Assets/_Project/Resources/Fonts/Rubik-ExtraBold.ttf'

S = 4                      # drawn at 4x, scaled down
N = 512 * S
INK = (59, 36, 20)
GOLD = (236, 178, 64)
GOLD_L = (255, 222, 120)
GOLD_D = (160, 104, 30)
PURPLE = (104, 40, 150)
PURPLE_D = (44, 12, 70)
LEAF = (236, 186, 70)
LEAF_D = (150, 100, 30)


def px(v):
    return int(v * S)


def background():
    img = Image.new('RGBA', (N, N), (0, 0, 0, 255))
    d = ImageDraw.Draw(img)
    # a deep purple-to-wood gradient, like the hall behind the medallion
    for y in range(N):
        t = y / N
        c = tuple(int(a + (b - a) * t) for a, b in zip((70, 26, 96), (34, 14, 44)))
        d.line((0, y, N, y), fill=c + (255,))
    # rays behind the medallion
    rays = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rays)
    cx = cy = N / 2
    for k in range(16):
        t0, t1 = math.radians(k * 22.5 - 5), math.radians(k * 22.5 + 5)
        rd.polygon([(cx, cy), (cx + math.cos(t0) * N, cy + math.sin(t0) * N), (cx + math.cos(t1) * N, cy + math.sin(t1) * N)],
                   fill=(255, 220, 120, 60 if k % 2 else 30))
    img.alpha_composite(rays.filter(ImageFilter.GaussianBlur(px(3))))
    glow = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((cx - px(230), cy - px(230), cx + px(230), cy + px(230)), fill=(255, 210, 110, 110))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(px(50))))
    return img


def trophy(d, cx, cy, s):
    """A cup: bowl, two handles, stem, base."""
    w = px(s)
    d.ellipse((cx - w * 0.62, cy - w * 0.62, cx - w * 0.18, cy - w * 0.12), outline=GOLD_D, width=px(9))   # handles
    d.ellipse((cx + w * 0.18, cy - w * 0.62, cx + w * 0.62, cy - w * 0.12), outline=GOLD_D, width=px(9))
    d.chord((cx - w * 0.42, cy - w * 0.95, cx + w * 0.42, cy + w * 0.05), 0, 180, fill=GOLD, outline=INK, width=px(4))
    d.rectangle((cx - w * 0.42, cy - w * 0.72, cx + w * 0.42, cy - w * 0.45), fill=GOLD, outline=None)
    d.line((cx - w * 0.42, cy - w * 0.72, cx + w * 0.42, cy - w * 0.72), fill=INK, width=px(4))
    d.line((cx - w * 0.42, cy - w * 0.72, cx - w * 0.42, cy - w * 0.45), fill=INK, width=px(4))
    d.line((cx + w * 0.42, cy - w * 0.72, cx + w * 0.42, cy - w * 0.45), fill=INK, width=px(4))
    d.polygon([(cx - w * 0.08, cy + w * 0.02), (cx + w * 0.08, cy + w * 0.02), (cx + w * 0.12, cy + w * 0.32), (cx - w * 0.12, cy + w * 0.32)],
              fill=GOLD_D, outline=INK)
    d.rounded_rectangle((cx - w * 0.34, cy + w * 0.3, cx + w * 0.34, cy + w * 0.48), px(6), fill=GOLD, outline=INK, width=px(4))
    d.rounded_rectangle((cx - w * 0.44, cy + w * 0.46, cx + w * 0.44, cy + w * 0.62), px(6), fill=GOLD_D, outline=INK, width=px(4))
    # a shine on the bowl
    d.arc((cx - w * 0.32, cy - w * 0.85, cx + w * 0.1, cy - w * 0.05), 110, 170, fill=GOLD_L, width=px(8))


def medallion(img):
    d = ImageDraw.Draw(img)
    cx, cy, r = N / 2, N / 2 - px(10), px(200)
    d.ellipse((cx - r + px(8), cy - r + px(14), cx + r + px(8), cy + r + px(14)), fill=(0, 0, 0, 120))
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=GOLD_D, outline=INK, width=px(8))
    d.ellipse((cx - r + px(16), cy - r + px(16), cx + r - px(16), cy + r - px(16)), fill=GOLD)
    d.ellipse((cx - r + px(34), cy - r + px(34), cx + r - px(34), cy + r - px(34)), fill=PURPLE, outline=INK, width=px(5))
    # the laurel: two arcs of leaves round the bottom and the sides
    for side in (-1, 1):
        for k in range(8):
            t = math.radians(250 - k * 20)
            lr = r - px(64)
            x = cx + side * abs(math.cos(t) * lr)
            y = cy - math.sin(t) * lr
            ang = math.degrees(t) + (90 if side < 0 else -90)
            leaf = Image.new('RGBA', (px(44), px(24)), (0, 0, 0, 0))
            ImageDraw.Draw(leaf).ellipse((0, 0, px(44) - 1, px(24) - 1), fill=LEAF, outline=LEAF_D, width=px(3))
            leaf = leaf.rotate(-ang * side, expand=True, resample=Image.BICUBIC)
            img.alpha_composite(leaf, (int(x - leaf.width / 2), int(y - leaf.height / 2)))
    trophy(ImageDraw.Draw(img), cx, cy + px(10), 150)
    # the glint on the rim
    gl = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    ImageDraw.Draw(gl).arc((cx - r + px(6), cy - r + px(6), cx + r - px(6), cy + r - px(6)), 200, 250, fill=(255, 252, 230, 255), width=px(9))
    img.alpha_composite(gl.filter(ImageFilter.GaussianBlur(px(2))))
    return cx, cy, r


def badge(img, cx, cy, kind):
    """The period: a sun for the day, a calendar page «7» for the week, on a round gold seal at the lower right."""
    d = ImageDraw.Draw(img)
    br = px(78)
    d.ellipse((cx - br + px(6), cy - br + px(10), cx + br + px(6), cy + br + px(10)), fill=(0, 0, 0, 120))
    d.ellipse((cx - br, cy - br, cx + br, cy + br), fill=GOLD_D, outline=INK, width=px(7))
    d.ellipse((cx - br + px(10), cy - br + px(10), cx + br - px(10), cy + br - px(10)), fill=(250, 236, 200))
    if kind == 'day':
        sun = (238, 150, 30)
        for k in range(12):
            a = math.radians(k * 30)
            d.line((cx + math.cos(a) * px(30), cy + math.sin(a) * px(30), cx + math.cos(a) * px(52), cy + math.sin(a) * px(52)),
                   fill=sun, width=px(9))
        d.ellipse((cx - px(28), cy - px(28), cx + px(28), cy + px(28)), fill=(250, 190, 50), outline=sun, width=px(5))
    else:
        w, h = px(82), px(86)
        x0, y0 = cx - w / 2, cy - h / 2 + px(4)
        d.rounded_rectangle((x0, y0, x0 + w, y0 + h), px(10), fill=(255, 252, 240), outline=INK, width=px(5))
        d.rounded_rectangle((x0, y0, x0 + w, y0 + px(24)), px(10), fill=(196, 56, 40), outline=INK, width=px(5), corners=(True, True, False, False))
        for rx in (x0 + w * 0.3, x0 + w * 0.7):
            d.rounded_rectangle((rx - px(5), y0 - px(12), rx + px(5), y0 + px(8)), px(4), fill=(120, 120, 120), outline=INK, width=px(2))
        d.text((cx, y0 + px(57)), '7', font=ImageFont.truetype(FONT, px(52)), fill=INK, anchor='mm')


def make(kind, name):
    img = background()
    cx, cy, r = medallion(img)
    badge(img, cx + r * 0.72, cy + r * 0.72, kind)
    img = img.resize((512, 512), Image.LANCZOS).convert('RGB')
    path = OUT + name
    img.save(path)
    print(path)
    return img


def main():
    os.makedirs(OUT, exist_ok=True)
    a = make('day', 'Leaderboard_Day.png')
    b = make('week', 'Leaderboard_Week.png')
    sheet = Image.new('RGB', (1024, 512))
    sheet.paste(a, (0, 0))
    sheet.paste(b, (512, 0))
    sheet.save(os.environ.get('TEMP', '.') + '/leaderboard_icons.jpg', quality=85)


if __name__ == '__main__':
    main()
