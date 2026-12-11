"""Concepts (2026-12-11): the mini-games' first-run tutorials -- the game waits for the action, a hand shows the gesture,
a short line on a parchment plaque (the user's picks). One screen per game, over the real game screens:
  TD -- tap a ruin to build; match-3 -- swipe two pieces into a row; sea run -- swipe to change lanes (the user: the sea
  run needs only this one step).

    python Tools/ui/minigame_tutorial_concepts.py
writes Design/concepts/minigame-tutorials/Tut_<TD|Match3|SeaRun>.png and Tut_All.png."""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_td_concept.py')}
exec(compile(open(os.path.join(HERE, 'minigame_td_concept.py'), encoding='utf-8').read(), 'minigame_td_concept.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})

OUT_T = R + 'Design/concepts/minigame-tutorials/'
HAND_FILL = (255, 232, 204)
GOLD = (255, 214, 90)


def spotlight(img, holes, dim=0.55):
    """Darkens the screen except soft holes: ('c', x, y, r) circles or ('r', x0, y0, x1, y1, radius) boxes."""
    mask = Image.new('L', img.size, int(255 * dim))
    d = ImageDraw.Draw(mask)
    for h in holes:
        if h[0] == 'c':
            _, x, y, r = h
            d.ellipse((x - r, y - r, x + r, y + r), fill=0)
        else:
            _, x0, y0, x1, y1, rr = h
            d.rounded_rectangle((x0, y0, x1, y1), rr, fill=0)
    mask = mask.filter(ImageFilter.GaussianBlur(14))
    black = Image.new('RGBA', img.size, (10, 6, 2, 255))
    black.putalpha(mask)
    img.alpha_composite(black)
    # a gold rim round each hole
    d = ImageDraw.Draw(img)
    for h in holes:
        if h[0] == 'c':
            _, x, y, r = h
            d.ellipse((x - r, y - r, x + r, y + r), outline=GOLD, width=5)
        else:
            _, x0, y0, x1, y1, rr = h
            d.rounded_rectangle((x0, y0, x1, y1), rr, outline=GOLD, width=5)


def hand(scale=1.0, angle=-18):
    """A cartoon pointing hand, cream with an ink outline; returns (image, fingertip offset from its centre)."""
    S = 4
    w, h = 300 * S, 330 * S
    m = Image.new('L', (w, h), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle((122 * S, 20 * S, 176 * S, 190 * S), 27 * S, fill=255)        # index finger
    d.rounded_rectangle((70 * S, 140 * S, 238 * S, 300 * S), 50 * S, fill=255)        # palm
    d.rounded_rectangle((176 * S, 120 * S, 222 * S, 200 * S), 23 * S, fill=255)       # folded middle finger
    d.rounded_rectangle((212 * S, 140 * S, 250 * S, 214 * S), 19 * S, fill=255)       # ring finger
    d.rounded_rectangle((28 * S, 168 * S, 120 * S, 222 * S), 27 * S, fill=255)        # thumb
    out = m.filter(ImageFilter.MaxFilter(29))
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    img.paste((60, 36, 16, 255), (0, 0), out)
    img.paste(HAND_FILL + (255,), (0, 0), m)
    d = ImageDraw.Draw(img)
    for x0, y0, x1, y1 in ((176, 120, 222, 200), (212, 140, 250, 214)):
        d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), 22 * S, outline=(60, 36, 16, 255), width=4 * S)
    d.arc((128 * S, 150 * S, 172 * S, 176 * S), 200, 340, fill=(180, 140, 110, 255), width=3 * S)   # knuckle
    d.ellipse((134 * S, 30 * S, 164 * S, 60 * S), fill=(255, 245, 232, 255))                         # nail shine
    img = img.resize((int(w / S * scale), int(h / S * scale)), Image.LANCZOS)
    tip = (149 * scale - img.width / 2, 22 * scale - img.height / 2)
    img = img.rotate(angle, resample=Image.BICUBIC, expand=True)
    a = math.radians(-angle)
    tip = (tip[0] * math.cos(a) - tip[1] * math.sin(a), tip[0] * math.sin(a) + tip[1] * math.cos(a))
    return img, tip


HAND_PNG = R + 'Design/concepts/minigame-tutorials/Hand_Glove.png'


def put_hand(img, at, scale=1.0, angle=-18):
    """The rendered 3D glove (Tools/blender/tutorial_hand.py), its fingertip on `at`."""
    hd = Image.open(HAND_PNG).convert('RGBA')
    hd = hd.resize((int(hd.width * 0.85 * scale), int(hd.height * 0.85 * scale)), Image.LANCZOS)
    al = hd.split()[3]
    bbox = al.getbbox()
    top = bbox[1]
    xs = [x for x in range(hd.width) if al.getpixel((x, top + 4)) > 40] or [hd.width // 2]
    tip = (sum(xs) / len(xs) - hd.width / 2, top - hd.height / 2)
    hd = hd.rotate(angle, resample=Image.BICUBIC, expand=True)
    a = math.radians(-angle)
    tip = (tip[0] * math.cos(a) - tip[1] * math.sin(a), tip[0] * math.sin(a) + tip[1] * math.cos(a))
    sh = Image.new('RGBA', hd.size, (0, 0, 0, 0))
    sh.putalpha(hd.split()[3].point(lambda v: v * 0.35))
    sh = sh.filter(ImageFilter.GaussianBlur(8))
    cx, cy = at[0] - tip[0], at[1] - tip[1]
    img.alpha_composite(sh, (int(cx - hd.width / 2 + 10), int(cy - hd.height / 2 + 14)))
    img.alpha_composite(hd, (int(cx - hd.width / 2), int(cy - hd.height / 2)))


def tap_rings(img, at):
    d = ImageDraw.Draw(img)
    for r, a in ((34, 255), (56, 170), (80, 90)):
        d.ellipse((at[0] - r, at[1] - r, at[0] + r, at[1] + r), outline=(255, 255, 255, a), width=5)


def swipe_trail(img, a, b):
    """A dotted trail from a to b and an arrow head at b (where the finger ends)."""
    d = ImageDraw.Draw(img)
    n = 9
    for i in range(n):
        t = i / (n - 1)
        x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        r = 6 + 6 * t
        d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 255, 255, int(110 + 140 * t)))
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    tip = (b[0] + math.cos(ang) * 34, b[1] + math.sin(ang) * 34)
    l = (b[0] + math.cos(ang + 2.5) * 30, b[1] + math.sin(ang + 2.5) * 30)
    r = (b[0] + math.cos(ang - 2.5) * 30, b[1] + math.sin(ang - 2.5) * 30)
    d.polygon([tip, l, r], fill=(255, 255, 255, 255))


def plaque(img, text, step, y=1010):
    d = ImageDraw.Draw(img)
    w = int(d.textlength(text, font=font(40))) + 120
    box = (960 - w // 2, y - 52, 960 + w // 2, y + 52)
    parchment(img, box, 30)
    d = ImageDraw.Draw(img)
    d.text((960, y + 4), text, font=font(40), fill=INK, anchor='mm')
    d.text((box[2] - 26, box[1] + 16), step, font=font(20, True), fill=(150, 110, 70), anchor='rm')


def base(path):
    return Image.open(path).convert('RGBA').resize((1920, 1080))


def td():
    img = base(R + 'RunLogs/td_board_1.png')
    ruin = (577, 382)
    spotlight(img, [('c', ruin[0], ruin[1], 92)])
    plaque(img, 'Нажми на руину, чтобы построить башню', 'шаг 1 из 4')
    tap_rings(img, ruin)
    put_hand(img, ruin, 0.9, 0)
    return img


def match3():
    img = base(R + 'RunLogs/match_play.png')
    a, b = (916, 802), (829, 802)
    spotlight(img, [('r', 783, 757, 962, 847, 16), ('r', 610, 757, 700, 847, 16)], dim=0.5)
    # the row it makes: the two oranges at the left lit softly too
    plaque(img, 'Поменяй две фишки местами, чтобы собрать три в ряд', 'шаг 1 из 3')
    swipe_trail(img, (a[0] + 10, a[1] + 10), (b[0] - 6, b[1] + 10))
    put_hand(img, (b[0] + 4, b[1] + 6), 0.8, 165)
    return img


def searun():
    img = base(R + 'Design/concepts/minigame-searun/SeaRun_Unity_2.png')
    ship = (960, 790)
    spotlight(img, [('c', ship[0], ship[1], 210)], dim=0.4)
    plaque(img, 'Свайпни влево или вправо, чтобы сменить полосу', 'обучение')
    swipe_trail(img, (780, 690), (1140, 690))
    put_hand(img, (1140, 696), 0.9, 0)
    return img


if __name__ == '__main__':
    os.makedirs(OUT_T, exist_ok=True)
    shots = [('Tut_TD', td()), ('Tut_Match3', match3()), ('Tut_SeaRun', searun())]
    for name, im in shots:
        im.convert('RGB').save(OUT_T + name + '.png')
    sheet = Image.new('RGB', (1920, 1080), (30, 22, 14))
    for i, (_, im) in enumerate(shots):
        sheet.paste(im.convert('RGB').resize((960, 540)), ((0, 0), (960, 0), (480, 540))[i])
    sheet.save(OUT_T + 'Tut_All.png')
    print('ok')
