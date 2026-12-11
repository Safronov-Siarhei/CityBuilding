"""Concepts (2026-12-11): the user wants the SAME vertical crystal scale of «Три в ряд», only prettier. Three dressed
versions of the tall bar left of the board, on the current mine wall. Uses minigame_match3_look_concepts.py's kit.

    python Tools/ui/minigame_match3_bar_concepts.py
writes Design/concepts/minigame-match3/Bar_*.png."""
import os
import random

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
_p = os.path.join(HERE, 'minigame_match3_look_concepts.py')
_src = open(_p, encoding='utf-8').read().replace('\nmain()\n', '\n')
_K = {'__name__': 'lookkit', '__file__': _p}
exec(compile(_src, _p, 'exec'), _K)
globals().update({k: v for k, v in _K.items() if not k.startswith('__')})

SX, TOP, BOT = 458, 230, 790      # the bar's centre x, top and bottom, as in the game
F = 0.62
GOLD, GOLD_L, GOLD_D = (232, 184, 72), (255, 226, 140), (130, 84, 24)


def vgrad(size, top, bottom):
    w, h = size
    g = Image.new('RGBA', size)
    d = ImageDraw.Draw(g)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    return g


def paste_masked(img, layer, mask):
    img.paste(layer, (0, 0), mask)


def crystal_cap(img, y, size=120, glow=True):
    if glow:
        glow_at(img, (SX, y), 90, PURPLE, 110, 26)
    put(img, pic(CRYSTAL, height=size), (SX, y))


def bar_glass(img):
    """1: a glass tube in a gold frame: glowing violet potion, a highlight stripe, bubbles, gold notches each quarter."""
    hw = 40
    d = ImageDraw.Draw(img)
    shadow_box(img, (SX - hw - 18, TOP - 18, SX + hw + 18, BOT + 18), hw + 18, 12, 170)
    d = ImageDraw.Draw(img)
    # gold frame
    d.rounded_rectangle((SX - hw - 16, TOP - 16, SX + hw + 16, BOT + 16), hw + 16, fill=GOLD_D)
    d.rounded_rectangle((SX - hw - 12, TOP - 12, SX + hw + 12, BOT + 12), hw + 12, fill=GOLD)
    # dark glass
    d.rounded_rectangle((SX - hw, TOP, SX + hw, BOT), hw, fill=(34, 22, 46))
    # the potion
    level = BOT - (BOT - TOP) * F
    mask = Image.new('L', img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((SX - hw + 6, level, SX + hw - 6, BOT - 6), hw - 6, fill=255)
    liquid = Image.new('RGBA', img.size, 0)
    liquid.paste(vgrad((2 * hw, int(BOT - level)), (210, 150, 255), (100, 50, 190)), (SX - hw, int(level)))
    glow_at(img, (SX, (level + BOT) / 2), 110, PURPLE, 70, 40)
    paste_masked(img, liquid, mask)
    d = ImageDraw.Draw(img)
    # the bright surface
    d.ellipse((SX - hw + 8, level - 7, SX + hw - 8, level + 9), fill=(236, 210, 255))
    # bubbles
    r = random.Random(4)
    for _ in range(9):
        bx, by, br = SX + r.randint(-hw + 16, hw - 16), r.randint(int(level) + 20, BOT - 20), r.randint(4, 9)
        d.ellipse((bx - br, by - br, bx + br, by + br), outline=(240, 220, 255), width=2)
    # glass highlight
    hl = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(hl).rounded_rectangle((SX - hw + 10, TOP + 24, SX - hw + 22, BOT - 30), 6, fill=(255, 255, 255, 90))
    img.alpha_composite(hl)
    d = ImageDraw.Draw(img)
    # notches each quarter on the frame
    for q in (1, 2, 3):
        y = BOT - (BOT - TOP) * q / 4
        d.polygon([(SX + hw + 14, y), (SX + hw + 30, y - 9), (SX + hw + 30, y + 9)], fill=GOLD_L, outline=GOLD_D)
    # the crystal sits in a gold cup on top
    d.ellipse((SX - 56, TOP - 44, SX + 56, TOP - 4), fill=GOLD, outline=GOLD_D, width=4)
    crystal_cap(img, TOP - 70)
    d = ImageDraw.Draw(img)
    stroked(d, (SX + 70, TOP - 110), '+1', 40, fill=(236, 210, 255))
    points(d, SX, BOT + 56)
    return '1. Колба: стеклянная трубка в золотой оправе, внутри светится фиолетовое зелье с пузырьками, блик по стеклу, золотые метки каждые 25%.'


def bar_gems(img):
    """2: an iron-bound wooden gauge with 10 sockets that light up as cut violet gems."""
    hw = 44
    d = ImageDraw.Draw(img)
    shadow_box(img, (SX - hw - 10, TOP - 10, SX + hw + 10, BOT + 10), 22, 12, 170)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((SX - hw - 10, TOP - 10, SX + hw + 10, BOT + 10), 22, fill=(60, 38, 18))
    d.rounded_rectangle((SX - hw - 4, TOP - 4, SX + hw + 4, BOT + 4), 18, fill=(118, 76, 38))
    for x in (SX - hw + 6, SX + hw - 14):
        d.line([(x, TOP), (x, BOT)], fill=(140, 92, 48), width=4)
    # iron bands with rivets
    for y in (TOP + 6, (TOP + BOT) // 2, BOT - 6):
        d.rectangle((SX - hw - 12, y - 9, SX + hw + 12, y + 9), fill=(110, 110, 118), outline=(40, 40, 46), width=3)
        for x in (SX - hw - 4, SX + hw + 4):
            d.ellipse((x - 5, y - 5, x + 5, y + 5), fill=(200, 200, 210), outline=(40, 40, 46))
    n = 10
    step = (BOT - TOP - 40) / n
    lit = F * n
    for i in range(n):
        cy = BOT - 20 - step * (i + 0.5)
        if abs(cy - (TOP + BOT) // 2) < 14:
            cy += 0
        sw, sh = 30, step * 0.36
        d.ellipse((SX - sw - 4, cy - sh - 4, SX + sw + 4, cy + sh + 4), fill=(40, 24, 12))
        if i + 1 <= lit:
            glow_at(img, (SX, cy), 34, PURPLE, 90, 10)
            d = ImageDraw.Draw(img)
            pts = [(SX - sw, cy), (SX - sw * 0.45, cy - sh), (SX + sw * 0.45, cy - sh), (SX + sw, cy),
                   (SX + sw * 0.45, cy + sh), (SX - sw * 0.45, cy + sh)]
            d.polygon(pts, fill=PURPLE, outline=(50, 20, 80))
            d.polygon([pts[0], pts[1], pts[2], (SX, cy)], fill=PURPLE_L)
        elif i < lit + 1:   # the gem being filled: half lit
            d.ellipse((SX - sw, cy - sh, SX + sw, cy + sh), fill=(90, 60, 130))
            d.pieslice((SX - sw, cy - sh, SX + sw, cy + sh), 90, 90 + 360 * (lit - i), fill=PURPLE)
        else:
            d.ellipse((SX - sw, cy - sh, SX + sw, cy + sh), fill=(62, 44, 36))
    crystal_cap(img, TOP - 60)
    d = ImageDraw.Draw(img)
    stroked(d, (SX + 70, TOP - 100), '+1', 40, fill=(236, 210, 255))
    points(d, SX, BOT + 56)
    return '2. Самоцветы: деревянная шкала в железных обручах, 10 гнёзд; очки зажигают огранённые фиолетовые камни один за другим.'


def bar_shard(img):
    """3: the bar is itself a long crystal: faceted shard, light inside rises with the points, a crown of small crystals on top."""
    hw = 42
    tip = 60
    shape = [(SX - hw, BOT), (SX - hw, TOP + tip), (SX, TOP), (SX + hw, TOP + tip), (SX + hw, BOT - 10), (SX, BOT + 30)]
    shadow = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(shadow).polygon([(x + 8, y + 10) for x, y in shape], fill=(0, 0, 0, 150))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(10)))
    d = ImageDraw.Draw(img)
    mask = Image.new('L', img.size, 0)
    ImageDraw.Draw(mask).polygon(shape, fill=255)
    empty = Image.new('RGBA', img.size, 0)
    ed = ImageDraw.Draw(empty)
    ed.polygon([(SX - hw, BOT), (SX - hw, TOP + tip), (SX, TOP), (SX, BOT + 30)], fill=(52, 38, 72, 240))
    ed.polygon([(SX, TOP), (SX + hw, TOP + tip), (SX + hw, BOT - 10), (SX, BOT + 30)], fill=(36, 26, 52, 240))
    paste_masked(img, empty, mask)
    level = BOT + 30 - (BOT + 30 - TOP) * F
    glow_at(img, (SX, level + 120), 150, PURPLE, 90, 50)
    full = Image.new('RGBA', img.size, 0)
    fd = ImageDraw.Draw(full)
    fd.polygon([(SX - hw, BOT), (SX - hw, TOP + tip), (SX, TOP), (SX, BOT + 30)], fill=PURPLE_L)
    fd.polygon([(SX, TOP), (SX + hw, TOP + tip), (SX + hw, BOT - 10), (SX, BOT + 30)], fill=PURPLE)
    cut = Image.new('L', img.size, 0)
    ImageDraw.Draw(cut).rectangle((0, level, img.width, img.height), fill=255)
    paste_masked(img, full, Image.composite(mask, Image.new('L', img.size, 0), cut))
    d = ImageDraw.Draw(img)
    # glowing surface + facet lines
    d.line([(SX - hw, level + 4), (SX, level - 6), (SX + hw, level + 4)], fill=(250, 235, 255), width=5)
    d.polygon(shape, outline=(30, 16, 46))
    d.line(shape + [shape[0]], fill=(30, 16, 46), width=5)
    d.line([(SX, TOP), (SX, BOT + 30)], fill=(30, 16, 46), width=2)
    for q in (1, 2, 3):
        y = BOT + 30 - (BOT + 30 - TOP) * q / 4
        d.line([(SX - hw + 4, y), (SX - hw + 16, y)], fill=(255, 255, 255), width=3)
    r = random.Random(9)
    for _ in range(6):
        sx, sy = SX + r.randint(-hw + 10, hw - 10), r.randint(int(level) + 30, BOT - 20)
        d.line([(sx - 8, sy), (sx + 8, sy)], fill=(255, 255, 255), width=3)
        d.line([(sx, sy - 8), (sx, sy + 8)], fill=(255, 255, 255), width=3)
    # a rock foot
    d.ellipse((SX - 80, BOT + 6, SX + 80, BOT + 50), fill=(74, 62, 54), outline=(30, 22, 16), width=4)
    # small crystals around the foot
    for dx, h, w in ((-56, 70, 26), (58, 56, 22), (-30, 44, 18)):
        prism(d, SX + dx, BOT + 30, w, h, PURPLE_L, PURPLE)
    stroked(d, (SX, TOP - 34), '+1', 40, fill=(236, 210, 255))
    points(d, SX, BOT + 90)
    return '3. Кристалл-шкала: сама полоска -- длинный гранёный кристалл на камне, свет внутри поднимается с очками.'


def main():
    imgs = []
    base = mine()
    for i, f in enumerate((bar_glass, bar_gems, bar_shard)):
        img = base.copy()
        common(img)
        note = f(img)
        caption(img, ['Та же вертикальная шкала, только красивее:', note])
        img.convert('RGB').save(OUT3 + 'Bar_' + str(i + 1) + '.png')
        imgs.append(img)
    sheet = Image.new('RGB', (1920, 1080), (20, 14, 10))
    for k, im in enumerate(imgs):
        part = im.convert('RGB').crop((230, 70, 690, 930))
        part = part.resize((part.width * 900 // part.height, 900))
        sheet.paste(part, (k * 640 + (640 - part.width) // 2, 40))
        ImageDraw.Draw(sheet).text((k * 640 + 320, 1015), str(k + 1), font=font(60), fill=(255, 226, 140), anchor='mm')
    sheet.save(OUT3 + 'Bar_All.png')
    print('written')


main()
