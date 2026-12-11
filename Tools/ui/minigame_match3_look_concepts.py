"""Concepts (2026-12-11): the user disliked the plain vertical crystal scale of «Три в ряд» and asked for a more
interesting one, and for another background. Three scales on the current mine wall, three backgrounds with the
current board. Draws over the kit of minigame_match3_concept.py.

    python Tools/ui/minigame_match3_look_concepts.py
writes Design/concepts/minigame-match3/Look_*.png."""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
_p = os.path.join(HERE, 'minigame_match3_concept.py')
_src = open(_p, encoding='utf-8').read().replace("play().convert('RGB').save(OUT3 + 'M3_B_Play_Pieces.png')", '')
_K = {'__name__': 'm3kit', '__file__': _p}
exec(compile(_src, _p, 'exec'), _K)
globals().update({k: v for k, v in _K.items() if not k.startswith('__')})

N, CELL = 8, 88
X0, Y0 = (W - N * CELL) // 2, 150
PURPLE, PURPLE_L, PURPLE_D = (150, 90, 230), (205, 170, 255), (70, 36, 120)


def glow_at(img, c, r, colour, alpha=90, blur=40):
    g = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(g).ellipse((c[0] - r, c[1] - r, c[0] + r, c[1] + r), fill=colour + (alpha,))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(blur)))


def prism(d, cx, base, w, h, light, dark, outline=(40, 20, 60)):
    """A six-sided crystal prism standing on `base`, point up: left face light, right face dark."""
    tip = w * 0.55
    top = base - h
    d.polygon([(cx - w / 2, base), (cx - w / 2, top + tip), (cx, top), (cx, base)], fill=light)
    d.polygon([(cx, base), (cx, top), (cx + w / 2, top + tip), (cx + w / 2, base)], fill=dark)
    d.line([(cx - w / 2, base), (cx - w / 2, top + tip), (cx, top), (cx + w / 2, top + tip), (cx + w / 2, base)],
           fill=outline, width=4)


def common(img, kinds=5):
    """The board, time bar, HUD and ore column -- everything but the crystal scale."""
    r = random.Random(11)
    grid = [[r.randrange(kinds) for _ in range(N)] for _ in range(N)]
    board(img, X0, Y0, CELL, N, kinds, grid)
    d = ImageDraw.Draw(img)
    tb = (X0 - 10, 86, X0 + N * CELL + 10, 126)
    shadow_box(img, tb, 20, 8, 140)
    d.rounded_rectangle(tb, 20, fill=(40, 24, 12, 255))
    k = 0.62
    d.rounded_rectangle((tb[0] + 6, tb[1] + 6, tb[0] + 6 + (tb[2] - tb[0] - 12) * k, tb[3] - 6), 14, fill=(120, 200, 70, 255))
    stroked(d, ((tb[0] + tb[2]) // 2, (tb[1] + tb[3]) // 2), 'Время', 26)
    put(img, skin('round_main', (96, 96)), (70, 70))
    put(img, pic(UI + 'Glyphs/Hud_Menu.png', height=50), (70, 72))
    put(img, skin('chip', (190, 66)), (W - 150, 70))
    put(img, pic(CRYSTAL, height=48), (W - 200, 70))
    d.text((W - 160, 72), '3', font=font(38), fill=(60, 36, 16), anchor='lm')
    stroked(d, (W // 2, 44), '12 450', 48)
    rx = X0 + N * CELL + 150
    stroked(d, (rx, 240), 'Руда', 34)
    for i in range(6):
        p = fit(ORES[i], 70)
        if i >= kinds:
            p = p.convert('LA').convert('RGBA')
            p.putalpha(p.getchannel('A').point(lambda v: v // 3))
        put(img, p, (rx, 300 + i * 84))
    stroked(d, (rx, 300 + 5 * 84 + 52), 'скоро', 24, fill=(200, 190, 170))


def points(d, x, y):
    stroked(d, (x, y), '840 / 1200', 30)
    stroked(d, (x, y + 38), 'очков', 24)


# ---------------------------------------------------------------- scales

def scale_crystal(img):
    """A: a big crystal cluster that fills with light from the bottom up; when full it bursts into +1."""
    cx, base = 330, 700
    f = 0.62
    shape = Image.new('L', img.size, 0)
    sd = ImageDraw.Draw(shape)
    parts = [(cx - 70, base + 10, 70, 240), (cx + 70, base + 10, 70, 260), (cx, base, 110, 440)]
    for x, b, w, h in parts:
        tip = w * 0.55
        sd.polygon([(x - w / 2, b), (x - w / 2, b - h + tip), (x, b - h), (x + w / 2, b - h + tip), (x + w / 2, b)], fill=255)
    top = base - 440
    level = base + 10 - (base + 10 - top) * f
    glow_at(img, (cx, level + 60), 230, PURPLE, 70, 60)
    # empty glass
    empty = Image.new('RGBA', img.size, (36, 26, 52, 235))
    img.paste(empty, (0, 0), shape)
    # the filled part, lit from inside
    fill = Image.new('RGBA', img.size, 0)
    fd = ImageDraw.Draw(fill)
    for i, (x, b, w, h) in enumerate(parts):
        prism(fd, x, b, w, h, PURPLE_L, PURPLE, outline=(0, 0, 0, 0))
    cut = Image.new('L', img.size, 0)
    ImageDraw.Draw(cut).rectangle((0, level, W, H), fill=255)
    m = Image.composite(shape, Image.new('L', img.size, 0), cut)
    img.paste(fill, (0, 0), m)
    d = ImageDraw.Draw(img)
    # the light surface: a bright wavy edge
    mask_line = Image.new('RGBA', img.size, 0)
    ld = ImageDraw.Draw(mask_line)
    ld.rectangle((0, level - 5, W, level + 5), fill=(255, 235, 255, 255))
    img.paste(mask_line, (0, 0), Image.composite(shape, Image.new('L', img.size, 0),
                                                 mask_line.getchannel('A')))
    # outlines on top
    for x, b, w, h in parts:
        tip = w * 0.55
        d.line([(x - w / 2, b), (x - w / 2, b - h + tip), (x, b - h), (x + w / 2, b - h + tip), (x + w / 2, b), (x - w / 2, b)],
               fill=(30, 16, 46), width=5)
        d.line([(x, b), (x, b - h)], fill=(30, 16, 46, 120), width=2)
    # stone base and sparkles
    d.ellipse((cx - 170, base - 10, cx + 170, base + 50), fill=(70, 58, 50), outline=(30, 22, 16), width=4)
    rr = random.Random(3)
    for _ in range(7):
        sx, sy = cx + rr.randint(-110, 110), level + rr.randint(10, 200)
        d.line([(sx - 9, sy), (sx + 9, sy)], fill=(255, 255, 255), width=3)
        d.line([(sx, sy - 9), (sx, sy + 9)], fill=(255, 255, 255), width=3)
    stroked(d, (cx, top - 30), '+1', 44, fill=(230, 210, 255))
    points(d, cx, base + 90)
    return 'А. Кристалл растёт: очки наполняют светом большую друзу снизу вверх; полная -- вспышка и +1 в счётчик.'


def scale_cart(img):
    """B: a mine cart rolls up a rail track to the crystal; progress = how far it got."""
    d = ImageDraw.Draw(img)
    corners = [(90, 900), (540, 790), (90, 670), (540, 560), (110, 440)]
    pts = []
    for (ax, ay), (bx, by) in zip(corners, corners[1:]):
        for k in range(10):
            t = k / 10
            pts.append((ax + (bx - ax) * t, ay + (by - ay) * t))
    pts.append(corners[-1])
    for i in range(0, len(pts), 1):
        (x, y) = pts[i]
        d.line([(x - 4, y - 16), (x + 4, y + 16)], fill=(88, 58, 30), width=12)
    for side in (-12, 12):
        d.line([(x, y + side) for x, y in pts], fill=(40, 34, 32), width=8)
        d.line([(x, y + side - 2) for x, y in pts], fill=(170, 170, 176), width=3)
    # filled part of the track glows
    f = 0.62
    lit = pts[:int(40 * f) + 1]
    gl0 = None
    gl = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(gl).line(lit, fill=PURPLE + (200,), width=40)
    img.alpha_composite(gl.filter(ImageFilter.GaussianBlur(10)))
    d = ImageDraw.Draw(img)
    # milestones every quarter
    for q in (10, 20, 30):  # a lamp at each switchback
        x, y = pts[q]
        d.ellipse((x - 10, y - 10, x + 10, y + 10), fill=(255, 220, 120) if q / 40 <= f else (90, 80, 70), outline=(40, 24, 10), width=3)
    # the goal: a crystal on a rock at the end
    ex, ey = pts[-1]
    glow_at(img, (ex + 20, ey - 90), 120, PURPLE, 120, 30)
    put(img, pic(CRYSTAL, height=130), (ex + 20, ey - 90))
    d = ImageDraw.Draw(img)
    stroked(d, (ex + 110, ey - 140), '+1', 40, fill=(230, 210, 255))
    # the cart, tilted along its stretch of rail, facing the way it goes
    i = int(40 * f)
    (ax, ay), (bx, by) = pts[i], pts[i + 1]
    cart = Image.new('RGBA', (200, 170), 0)
    c = ImageDraw.Draw(cart)
    c.polygon([(20, 50), (180, 50), (160, 130), (40, 130)], fill=(110, 74, 40), outline=(40, 24, 10), width=5)
    c.rectangle((20, 44, 180, 58), fill=(150, 150, 160), outline=(40, 24, 10), width=3)
    for k in range(5):
        c.polygon([(40 + k * 28, 50), (54 + k * 28, 14 + (k % 2) * 10), (68 + k * 28, 50)], fill=PURPLE_L if k % 2 else PURPLE,
                  outline=(40, 20, 60), width=3)
    for wx in (60, 140):
        c.ellipse((wx - 20, 120, wx + 20, 160), fill=(60, 60, 66), outline=(20, 20, 20), width=4)
    if bx < ax:
        cart = cart.transpose(Image.FLIP_LEFT_RIGHT)
        ang = math.degrees(math.atan2(ay - by, ax - bx))
    else:
        ang = math.degrees(math.atan2(ay - by, bx - ax))
    cart = cart.rotate(ang if bx >= ax else -ang, resample=Image.BICUBIC, expand=True)
    put(img, cart.resize((cart.width * 3 // 4, cart.height * 3 // 4)), ((ax + bx) / 2, (ay + by) / 2 - 52))
    d = ImageDraw.Draw(img)
    points(d, 360, 330)
    return 'Б. Вагонетка: очки двигают вагонетку с рудой вверх по рельсам к кристаллу; доехала -- +1, новая дорога длиннее.'


def scale_ring(img):
    """C: a round ring around the crystal, filling clockwise; a stack of won crystals under it."""
    cx, cy, r = 330, 430, 160
    f = 0.62
    d = ImageDraw.Draw(img)
    shadow_box(img, (cx - r - 30, cy - r - 30, cx + r + 30, cy + r + 30), r + 30, 12, 160)
    d = ImageDraw.Draw(img)
    d.ellipse((cx - r - 30, cy - r - 30, cx + r + 30, cy + r + 30), fill=(110, 70, 36), outline=(40, 24, 10), width=6)
    d.ellipse((cx - r - 14, cy - r - 14, cx + r + 14, cy + r + 14), fill=(40, 24, 12))
    gl = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(gl).arc((cx - r, cy - r, cx + r, cy + r), -90, -90 + 360 * f, fill=PURPLE + (255,), width=36)
    img.alpha_composite(gl.filter(ImageFilter.GaussianBlur(12)))
    d = ImageDraw.Draw(img)
    d.arc((cx - r, cy - r, cx + r, cy + r), -90, -90 + 360 * f, fill=PURPLE, width=30)
    d.arc((cx - r + 6, cy - r + 6, cx + r - 6, cy + r - 6), -90, -90 + 360 * f, fill=PURPLE_L, width=8)
    # gold studs every quarter
    for q in range(4):
        a = math.radians(-90 + 90 * q)
        sx, sy = cx + (r + 22) * math.cos(a), cy + (r + 22) * math.sin(a)
        d.ellipse((sx - 12, sy - 12, sx + 12, sy + 12), fill=(240, 196, 80), outline=(60, 36, 10), width=3)
    d.ellipse((cx - r + 34, cy - r + 34, cx + r - 34, cy + r - 34), fill=(52, 34, 64))
    glow_at(img, (cx, cy), 90, PURPLE, int(60 + 120 * f), 30)
    put(img, pic(CRYSTAL, height=150), (cx, cy - 6))
    d = ImageDraw.Draw(img)
    stroked(d, (cx, cy + 92), '62%', 30)
    points(d, cx, cy + r + 80)
    # won this run
    stroked(d, (cx, 790), 'За партию', 26)
    for k in range(3):
        put(img, pic(CRYSTAL, height=60), (cx - 70 + k * 70, 850))
    return 'В. Кольцо: круг вокруг кристалла заполняется по часовой; под ним кристаллы, уже добытые за партию.'


# ---------------------------------------------------------------- backgrounds

def bg_cave():
    """1: a crystal cave -- deep blue-violet rock, glowing crystal clusters, stalactites."""
    img = Image.new('RGBA', (W, H), (20, 18, 40, 255))
    d = ImageDraw.Draw(img)
    for y in range(H):
        t = y / H
        d.line([(0, y), (W, y)], fill=(int(22 + 20 * t), int(20 + 10 * t), int(46 + 10 * t), 255))
    r = random.Random(5)
    for _ in range(60):
        x, y, s = r.randint(-100, W), r.randint(-100, H), r.randint(120, 320)
        c = r.randint(30, 48)
        d.ellipse((x, y, x + s, y + s * 0.7), fill=(c, c - 4, c + 20, 255))
    img = img.filter(ImageFilter.GaussianBlur(6))
    d = ImageDraw.Draw(img)
    for x in range(-40, W + 40, 90):
        h = r.randint(60, 200)
        d.polygon([(x, 0), (x + 70, 0), (x + 35 + r.randint(-10, 10), h)], fill=(30, 26, 52, 255))
    for cx, base, sc, col in ((110, 1080, 1.4, (90, 200, 255)), (1810, 1080, 1.5, (190, 120, 255)),
                              (60, 420, 0.8, (190, 120, 255)), (1870, 520, 0.9, (90, 200, 255)),
                              (420, 1080, 0.7, (120, 255, 200)), (1520, 1080, 0.8, (190, 120, 255))):
        glow_at(img, (cx, base - 120 * sc), int(260 * sc), col, 90, 70)
        d = ImageDraw.Draw(img)
        light = tuple(min(255, v + 60) for v in col)
        for dx, hh, ww in ((-60, 220, 60), (0, 330, 80), (55, 200, 56), (110, 140, 44)):
            prism(d, cx + dx * sc, base, ww * sc, hh * sc, light, col)
    img.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, 40)))
    return img, '1. Кристальная пещера: тёмно-синий камень, светящиеся друзы по краям, сталактиты сверху -- холодный волшебный свет.'


def bg_tunnel():
    """2: a mine tunnel going into the depth: timber frames shrinking to the centre, rails, lanterns."""
    img = Image.new('RGBA', (W, H), (30, 22, 18, 255))
    d = ImageDraw.Draw(img)
    vx, vy = W // 2, 470
    glow_at(img, (vx, vy), 260, (255, 170, 80), 120, 80)
    d = ImageDraw.Draw(img)
    for i in range(9, -1, -1):
        s = 0.25 + i * 0.22
        hw, top, bot = 900 * s, vy - 560 * s, vy + 620 * s
        c = int(40 + 70 * (1 - i / 9))
        wood = (c + 40, c + 10, c - 10, 255)
        t = int(28 * s) + 4
        d.rectangle((vx - hw, top, vx - hw + t, bot), fill=wood)
        d.rectangle((vx + hw - t, top, vx + hw, bot), fill=wood)
        d.rectangle((vx - hw - t, top, vx + hw + t, top + t), fill=wood)
        if i in (2, 5, 8):
            lx, ly = vx - hw + t + 30 * s, top + 160 * s
            glow_at(img, (lx, ly), int(200 * s), (255, 170, 60), 110, int(50 * s) + 10)
            d = ImageDraw.Draw(img)
            d.rounded_rectangle((lx - 18 * s, ly - 28 * s, lx + 18 * s, ly + 28 * s), 6, fill=(255, 214, 120), outline=(60, 36, 16), width=3)
    for side in (-1, 1):
        d.line([(vx + side * 30, vy + 60), (vx + side * 520, H)], fill=(160, 160, 170), width=10)
    for k in range(10):
        t = (k / 10) ** 1.6
        y = vy + 60 + (H - vy - 60) * t
        hw = 30 + 490 * t
        d.line([(vx - hw - 40 * t, y), (vx + hw + 40 * t, y)], fill=(90, 60, 32), width=int(4 + 20 * t))
    img.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, 50)))
    return img, '2. Штольня вглубь: деревянные крепи уходят в темноту, рельсы, фонари -- глубина за полем.'


def bg_quarry():
    """3: an open quarry by day -- terraced ochre cliffs, sky, a wooden crane, bright and warm."""
    img = Image.new('RGBA', (W, H), (150, 200, 235, 255))
    d = ImageDraw.Draw(img)
    for y in range(300):
        t = y / 300
        d.line([(0, y), (W, y)], fill=(int(120 + 60 * t), int(180 + 30 * t), int(230 + 10 * t), 255))
    r = random.Random(8)
    tones = [(196, 150, 96), (180, 132, 82), (164, 116, 70), (146, 100, 60), (128, 86, 52)]
    for i, col in enumerate(tones):
        y = 170 + i * 180
        pts = [(0, H)]
        for x in range(0, W + 80, 80):
            pts.append((x, y + r.randint(-24, 24)))
        pts.append((W, H))
        d.polygon(pts, fill=col + (255,))
        lip = [(x, yy) for x, yy in pts[1:-1]]
        d.line(lip, fill=tuple(min(255, v + 40) for v in col), width=10)
        for _ in range(16):
            bx, by = r.randint(0, W), y + r.randint(40, 150)
            d.rounded_rectangle((bx, by, bx + r.randint(60, 140), by + r.randint(30, 60)), 10,
                                fill=tuple(v - 18 for v in col) + (255,))
    for x in range(0, W, 46):
        if r.random() < 0.7:
            h = r.randint(40, 80)
            d.ellipse((x, 150 - h, x + 60, 170), fill=(70, 120, 60, 255))
    # a wooden crane on the right
    d.line([(1850, 900), (1850, 300)], fill=(110, 74, 40), width=26)
    d.line([(1850, 320), (1640, 360)], fill=(110, 74, 40), width=20)
    d.line([(1680, 354), (1680, 560)], fill=(60, 50, 40), width=4)
    d.rectangle((1650, 560, 1710, 610), fill=(120, 120, 128), outline=(50, 40, 30), width=4)
    # a cart on the left terrace
    d.polygon([(120, 840), (300, 840), (280, 910), (140, 910)], fill=(110, 74, 40), outline=(40, 24, 10))
    for wx in (165, 255):
        d.ellipse((wx - 22, 896, wx + 22, 940), fill=(60, 60, 66))
    return img, '3. Открытый карьер днём: ступени охристых скал, небо, деревянный кран, вагонетка -- светло и тепло, в духе карт.'


def frame(bg, scale, caption_extra):
    img = bg.copy()
    common(img)
    note = scale(img)
    caption(img, [caption_extra, note])
    return img


def main():
    out = []
    base = mine()
    for i, s in enumerate((scale_crystal, scale_cart, scale_ring)):
        img = frame(base, s, 'Шкала кристалла: вариант на нынешнем фоне шахты.')
        name = OUT3 + 'Look_Scale_' + 'ABC'[i] + '.png'
        img.convert('RGB').save(name)
        out.append(img)
    bgs = []
    for i, f in enumerate((bg_cave, bg_tunnel, bg_quarry)):
        bg, note = f()
        img = bg.copy()
        common(img)
        scale_crystal(img)
        caption(img, ['Фон (шкала тут -- вариант А для примера):', note])
        img.convert('RGB').save(OUT3 + 'Look_Bg_' + str(i + 1) + '.png')
        bgs.append(img)
    for name, imgs in (('Look_Scales_All.png', out), ('Look_Bgs_All.png', bgs)):
        sheet = Image.new('RGB', (1920, 1620))
        for k, im in enumerate(imgs):
            sheet.paste(im.convert('RGB').resize((960, 540), Image.LANCZOS), ((k % 2) * 960, (k // 2) * 540))
        sheet = sheet.crop((0, 0, 1920, 1080))
        slot = Image.new('RGB', (960, 540), (20, 14, 10))
        for k, im in enumerate(imgs if name.startswith('Look_Scales') else []):
            part = im.convert('RGB').crop((0, 140, 620, 930) if name.startswith('Look_Scales') else (0, 0, 1920, 1080))
            part.thumbnail((320, 540))
            slot.paste(part, (k * 320 + (320 - part.width) // 2, (540 - part.height) // 2))
        sheet.paste(slot, (960, 540))
        sheet.save(OUT3 + name)
    print('written', OUT3)


main()
