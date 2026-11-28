"""«Итоги» window of the Invasion rating, CONCEPTS 2026-11-28 (the user: «отдельное окно итогов ... должно быть интересным
как окно входа в аккаунт для режима»). When a day (or a week) of the rating ends, the next visit to the menu shows the
player's last known place, their share of the board, the period's points and the prize, with ONE green «Забрать».
Same kit as the sign-in banner (Tools/ui/invasion_signin_concepts.py): wood window, bright field, ribbon, parchment.

  A «Медаль места»   -- the place as a big gold medal with laurel in the middle, the King beside, the share badge.
  B «Пьедестал»      -- the rating's podium; the player's crest stands on the step of their tier; numbers on a board.
  C «Сундук»         -- an open chest spilling crystals, a wax seal with the share, the King and the Queen.

    python Tools/ui/invasion_results_concepts.py  ->  Design/ui/InvasionResults_A.png, _B.png, _C.png
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

import invasion_signin_concepts as k

W, H, R = k.W, k.H, k.R
INK = k.INK
OUT = R + 'Design/ui/'
CRYSTAL_BIG = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=64)


def field_icons():
    return [k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=200), k.tinted(k.piece(k.GLYPHS + 'Hud_Trophy.png', h=200), (255, 210, 90)),
            k.tinted(k.piece(k.GLYPHS + 'Star.png', h=200), (255, 230, 140))]


def reward_plaque(img, cx, cy, amount, label='Награда:'):
    d = ImageDraw.Draw(img)
    f_lab, f_num = k.font(30, 'Rubik-Bold.ttf'), k.font(56)
    nw = d.textlength(str(amount), font=f_num)
    lw = d.textlength(label, font=f_lab)
    w = lw + 24 + nw + 12 + CRYSTAL_BIG.width + 70
    d.rounded_rectangle((cx - w / 2, cy - 48, cx + w / 2, cy + 48), 26, fill=(232, 212, 166), outline=(176, 140, 80), width=4)
    x = cx - w / 2 + 35
    d.text((x, cy), label, font=f_lab, fill=(60, 110, 25), anchor='lm')
    x += lw + 24
    d.text((x, cy + 2), str(amount), font=f_num, fill=(70, 48, 22), anchor='lm')
    x += nw + 12
    img.alpha_composite(CRYSTAL_BIG, (round(x), round(cy - CRYSTAL_BIG.height / 2)))


def claim(img, cx, cy):
    k.button(img, cx, cy, 440, 'Забрать', 'green')


def place_medal(img, cx, cy, r, place, crown=False):
    """A gold medal with a laurel and the place number."""
    glow = k.layer()
    ImageDraw.Draw(glow).ellipse((cx - r * 1.5, cy - r * 1.5, cx + r * 1.5, cy + r * 1.5), fill=(255, 220, 120, 150))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(40)))
    rays = k.piece(k.ART + 'InvHall_MedalRays.png', h=round(r * 3.4))
    img.alpha_composite(rays, (round(cx - rays.width / 2), round(cy - rays.height / 2)))
    d = ImageDraw.Draw(img)
    # ribbons under the medal
    for side in (-1, 1):
        d.polygon([(cx + side * r * 0.25, cy + r * 0.6), (cx + side * r * 0.75, cy + r * 0.45), (cx + side * r * 0.9, cy + r * 1.55),
                   (cx + side * r * 0.62, cy + r * 1.35), (cx + side * r * 0.45, cy + r * 1.6)], fill=(128, 56, 170), outline=(44, 12, 64))
    d.ellipse((cx - r + 8, cy - r + 14, cx + r + 8, cy + r + 14), fill=(0, 0, 0, 110))
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(160, 104, 30), outline=(59, 36, 20), width=8)
    d.ellipse((cx - r + 16, cy - r + 16, cx + r - 16, cy + r - 16), fill=(236, 178, 64))
    d.ellipse((cx - r + 34, cy - r + 34, cx + r - 34, cy + r - 34), fill=(255, 222, 120), outline=(160, 104, 30), width=5)
    for side in (-1, 1):
        for j in range(7):
            t = math.radians(240 - j * 22)
            lr = r - 52
            x = cx + side * abs(math.cos(t) * lr)
            y = cy - math.sin(t) * lr
            leaf = Image.new('RGBA', (40, 22), 0)
            ImageDraw.Draw(leaf).ellipse((0, 0, 39, 21), fill=(150, 100, 30), outline=(110, 70, 20), width=2)
            leaf = leaf.rotate(-(math.degrees(t) + (90 if side < 0 else -90)) * side, expand=True, resample=Image.BICUBIC)
            img.alpha_composite(leaf, (int(x - leaf.width / 2), int(y - leaf.height / 2)))
    d = ImageDraw.Draw(img)
    size = 120 if len(str(place)) <= 2 else 96 if len(str(place)) == 3 else 76
    d.text((cx, cy - 18), str(place), font=k.font(size), fill=(92, 52, 8), anchor='mm', stroke_width=3, stroke_fill=(255, 240, 190))
    d.text((cx, cy + 58), 'место', font=k.font(30, 'Rubik-Bold.ttf'), fill=(92, 52, 8), anchor='mm')
    if crown:
        crown_im = crown_shape(150)
        img.alpha_composite(crown_im, (round(cx - crown_im.width / 2), round(cy - r - crown_im.height + 30)))
    arc = k.layer()
    ImageDraw.Draw(arc).arc((cx - r + 6, cy - r + 6, cx + r - 6, cy + r - 6), 200, 250, fill=(255, 252, 230, 255), width=9)
    img.alpha_composite(arc.filter(ImageFilter.GaussianBlur(2)))


def crown_shape(w):
    h = round(w * 0.7)
    im = Image.new('RGBA', (w, h), 0)
    d = ImageDraw.Draw(im)
    pts = [(0, h * 0.35), (w * 0.25, h * 0.6), (w * 0.5, 0), (w * 0.75, h * 0.6), (w, h * 0.35), (w * 0.88, h), (w * 0.12, h)]
    d.polygon(pts, fill=(250, 196, 50), outline=(120, 70, 10))
    d.rectangle((w * 0.12, h * 0.82, w * 0.88, h), fill=(220, 150, 30), outline=(120, 70, 10))
    for x, y in ((0, h * 0.35), (w * 0.5, 0), (w, h * 0.35)):
        d.ellipse((x - 10, y - 10, x + 10, y + 10), fill=(255, 240, 160), outline=(120, 70, 10), width=2)
    d.ellipse((w * 0.5 - 12, h * 0.6, w * 0.5 + 12, h * 0.6 + 24), fill=(200, 40, 60), outline=(100, 20, 30), width=2)
    return im


def share_badge(img, cx, cy, text, colour=(128, 56, 170)):
    """A purple banner-badge «Лучшие 5%»."""
    d = ImageDraw.Draw(img)
    f = k.font(34)
    w = d.textlength(text, font=f) + 80
    dark = tuple(round(c * 0.5) for c in colour)
    for side in (-1, 1):
        bx = cx + side * w / 2
        d.polygon([(bx - side * 10, cy - 24), (bx + side * 44, cy - 24), (bx + side * 24, cy + 4), (bx + side * 44, cy + 32),
                   (bx - side * 10, cy + 32)], fill=dark)
    d.rounded_rectangle((cx - w / 2, cy - 34, cx + w / 2, cy + 26), 14, fill=colour, outline=dark, width=4)
    d.text((cx, cy - 4), text, font=f, fill=(255, 246, 214), anchor='mm', stroke_width=3, stroke_fill=dark)


def stat_rows(img, x0, x1, y, rows, gap=56):
    d = ImageDraw.Draw(img)
    for i, (a, b) in enumerate(rows):
        yy = y + i * gap
        d.text((x0, yy), a, font=k.font(30, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='lm')
        d.text((x1, yy), b, font=k.font(34), fill=INK, anchor='rm')
        if i < len(rows) - 1:
            d.line((x0, yy + gap / 2, x1, yy + gap / 2), fill=(214, 186, 132), width=2)


# ================================================================ A «Медаль места»
def concept_a():
    img = k.backdrop()
    img = Image.alpha_composite(img, k.window(k.field(k.IX1 - k.IX0, k.IY1 - k.IY0, (120, 60, 170), (52, 18, 80), field_icons(), 21)))
    img = k.figure(img, 'King', 700, 330)
    img = k.parchment(img, (640, k.IY0 + 60, 1280, k.IY1 - 40))
    img = k.ribbon(img, 'Итоги дня', k.PURPLE_RIB)
    place_medal(img, W / 2, 470, 120, 37)
    share_badge(img, W / 2, 650, 'Лучшие 5%')
    d = ImageDraw.Draw(img)
    d.text((W / 2, 715), 'из 2 140 защитников · 12 450 очков', font=k.font(28, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='mm')
    reward_plaque(img, W / 2, 790, 30)
    claim(img, W / 2, 905)
    # the next tier, right of the window: what was close
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((1380, 520, 1780, 760), 26, fill=(60, 24, 90, 220), outline=(236, 186, 70), width=4)
    d.text((1580, 565), 'До «Лучших 1%»', font=k.font(30, 'Rubik-Bold.ttf'), fill=(255, 230, 160), anchor='mm')
    d.text((1580, 625), 'не хватило', font=k.font(28, 'Rubik-Medium.ttf'), fill=(230, 210, 255), anchor='mm')
    d.text((1580, 690), '1 380 очков', font=k.font(44), fill=(255, 246, 214), anchor='mm', stroke_width=3, stroke_fill=(44, 12, 64))
    return k.caption(img, 'A «Медаль места»: место на золотой медали, ленточка «Лучшие 5%», награда, сбоку «до следующей ступени не хватило»')


# ================================================================ B «Пьедестал»
def concept_b():
    img = k.backdrop()
    img = Image.alpha_composite(img, k.window(k.field(k.IX1 - k.IX0, k.IY1 - k.IY0, (70, 130, 200), (30, 50, 110), field_icons(), 33, cy=0.25)))
    pod = k.piece(k.ART + 'InvHall_RatePodium.png', w=660)
    px, py = 110, k.IY1 - pod.height - 10
    g = k.layer()
    ImageDraw.Draw(g).ellipse((px - 40, py - 300, px + pod.width + 40, py + pod.height), fill=(255, 230, 150, 120))
    img = Image.alpha_composite(img, g.filter(ImageFilter.GaussianBlur(60)))
    img.alpha_composite(pod, (px, py))
    # the player's crest on a step in front of the podium (their tier), crystals raining
    d = ImageDraw.Draw(img)
    cx, cy = px + pod.width * 0.5, py - 170
    crest = k.tinted(k.piece(k.GLYPHS + 'Hud_Shield.png', h=170), (236, 178, 64))
    img.alpha_composite(crest, (round(cx - crest.width / 2), round(cy - crest.height / 2)))
    d = ImageDraw.Draw(img)
    d.text((cx, cy - 6), '37', font=k.font(62), fill=(92, 52, 8), anchor='mm', stroke_width=3, stroke_fill=(255, 240, 190))
    rnd = random.Random(8)
    for _ in range(8):
        c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(44, 70)).rotate(rnd.uniform(-30, 30), Image.BICUBIC, expand=True)
        img.alpha_composite(c, (round(px + rnd.uniform(0, pod.width) - c.width / 2), round(rnd.uniform(k.IY0 + 40, py - 60))))
    img = k.parchment(img, (860, k.IY0 + 60, 1780, k.IY1 - 40))
    img = k.ribbon(img, 'Итоги недели', k.GOLD_RIB)
    x0, x1, cx2 = 940, 1700, 1320
    share_badge(img, cx2, 395, 'Лучшие 10%', (60, 120, 190))
    stat_rows(img, x0, x1, 480, [('Место в рейтинге', '37 из 2 140'), ('Очки за неделю', '48 900'), ('Лучший забег', '15 волн')])
    reward_plaque(img, cx2, 690, 60, 'Награда недели:')
    d = ImageDraw.Draw(img)
    d.text((cx2, 770), 'Новая неделя уже началась — вперёд за «Лучшими 5%»!', font=k.font(26, 'Rubik-Medium.ttf'),
           fill=(110, 80, 40), anchor='mm')
    claim(img, cx2, 880)
    return k.caption(img, 'B «Пьедестал»: щит игрока с местом над пьедесталом, дождь кристаллов, табличка итогов справа')


# ================================================================ C «Сундук»
def chest(img, cx, base, w):
    """An open wooden chest with gold bands, crystals heaped in and spilling out, light from inside."""
    h = w * 0.55
    g = k.layer()
    ImageDraw.Draw(g).ellipse((cx - w, base - h * 2.6, cx + w, base - h * 0.2), fill=(255, 220, 140, 170))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(70)))
    rays = k.layer()
    rd = ImageDraw.Draw(rays)
    for i in range(9):
        a = math.radians(-90 + (i - 4) * 14)
        rd.polygon([(cx, base - h), (cx + math.cos(a - 0.05) * 900, base - h + math.sin(a - 0.05) * 900),
                    (cx + math.cos(a + 0.05) * 900, base - h + math.sin(a + 0.05) * 900)], fill=(255, 245, 200, 70))
    img.alpha_composite(rays.filter(ImageFilter.GaussianBlur(8)))
    d = ImageDraw.Draw(img)
    x0, x1 = cx - w / 2, cx + w / 2
    # the lid, open, behind
    d.polygon([(x0 + 10, base - h), (x1 - 10, base - h), (x1 + 20, base - h * 1.9), (x0 - 20, base - h * 1.9)], fill=(120, 70, 30),
              outline=(59, 36, 20))
    d.polygon([(x0 + 40, base - h * 1.05), (x1 - 40, base - h * 1.05), (x1 - 10, base - h * 1.75), (x0 + 10, base - h * 1.75)], fill=(70, 36, 14))
    # crystals heaped in
    rnd = random.Random(4)
    for i in range(22):
        c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(60, 96)).rotate(rnd.uniform(-25, 25), Image.BICUBIC, expand=True)
        img.alpha_composite(c, (round(rnd.uniform(x0 + 20, x1 - 20) - c.width / 2), round(base - h - c.height * 0.8 + rnd.uniform(-30, 25))))
    d = ImageDraw.Draw(img)
    # the box
    d.rounded_rectangle((x0, base - h, x1, base), 18, fill=(146, 88, 38), outline=(59, 36, 20), width=6)
    for y in (base - h * 0.66, base - h * 0.33):
        d.line((x0 + 8, y, x1 - 8, y), fill=(110, 64, 26), width=3)
    for bx in (x0 + w * 0.14, x1 - w * 0.14):
        d.rectangle((bx - 16, base - h, bx + 16, base), fill=(236, 178, 64), outline=(120, 70, 10), width=3)
    d.rectangle((x0, base - h, x1, base - h + 22), fill=(236, 178, 64), outline=(120, 70, 10), width=3)
    d.rounded_rectangle((cx - 30, base - h + 14, cx + 30, base - h + 80), 8, fill=(250, 210, 90), outline=(120, 70, 10), width=3)
    d.ellipse((cx - 8, base - h + 36, cx + 8, base - h + 52), fill=(80, 50, 10))
    # spilled crystals in front
    for i in range(6):
        c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(46, 66)).rotate(rnd.uniform(-40, 40), Image.BICUBIC, expand=True)
        img.alpha_composite(c, (round(cx + rnd.uniform(-w * 0.7, w * 0.7) - c.width / 2), round(base - c.height * 0.6 + rnd.uniform(0, 20))))


def seal(img, cx, cy, top, big):
    d = ImageDraw.Draw(img)
    r = 92
    pts = []
    for i in range(24):
        a = math.pi * 2 * i / 24
        rr = r + (8 if i % 2 else 0)
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    d.polygon([(x + 5, y + 8) for x, y in pts], fill=(0, 0, 0, 90))
    d.polygon(pts, fill=(176, 36, 40), outline=(90, 14, 16))
    d.ellipse((cx - r + 18, cy - r + 18, cx + r - 18, cy + r - 18), outline=(230, 120, 110), width=3)
    if top is None:
        return
    d.text((cx, cy - 26), top, font=k.font(26, 'Rubik-Bold.ttf'), fill=(255, 230, 210), anchor='mm')
    d.text((cx, cy + 16), big, font=k.font(52), fill=(255, 246, 230), anchor='mm', stroke_width=2, stroke_fill=(90, 14, 16))


def concept_c():
    img = k.backdrop()
    img = Image.alpha_composite(img, k.window(k.field(k.IX1 - k.IX0, k.IY1 - k.IY0, (236, 150, 60), (130, 50, 20), field_icons(), 41)))
    img = k.figure(img, 'King', 640, 300)
    img = k.figure(img, 'Queen', 600, 1630)
    chest(img, W / 2, 700, 360)
    img = k.ribbon(img, 'Награда дня!', k.RED_RIB)
    seal(img, W / 2 + 250, 500, 'лучшие', '5%')
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((W / 2 - 360, 715, W / 2 + 360, 800), 26, fill=(247, 232, 196), outline=(150, 96, 52), width=4)
    d.text((W / 2, 743), 'Ты 37-й из 2 140 защитников', font=k.font(34), fill=INK, anchor='mm')
    d.text((W / 2, 779), '12 450 очков за день', font=k.font(26, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='mm')
    reward_plaque(img, W / 2, 855, 30, '+')
    claim(img, W / 2, 950)
    return k.caption(img, 'C «Сундук»: открытый сундук с кристаллами и светом, сургучная печать «лучшие 5%», Король и Королева')


# ================================================================ C v2 «Сундук» (the user, 2026-11-28: «улучши вариант С»)
WOOD, WOOD_D, WOOD_L, IRON, IRON_D = (150, 90, 40), (96, 54, 22), (186, 120, 60), (120, 124, 132), (60, 62, 70)
GOLD, GOLD_D, GOLD_L = (236, 178, 64), (150, 96, 24), (255, 226, 130)


def coin(size):
    im = Image.new('RGBA', (size, size), 0)
    d = ImageDraw.Draw(im)
    d.ellipse((0, 0, size - 1, size - 1), fill=GOLD, outline=GOLD_D, width=max(2, size // 12))
    d.ellipse((size * 0.22, size * 0.22, size * 0.78, size * 0.78), outline=GOLD_D, width=max(1, size // 18))
    d.arc((size * 0.12, size * 0.12, size * 0.6, size * 0.6), 180, 260, fill=GOLD_L, width=max(2, size // 12))
    return im


def sparkle(d, x, y, r, colour=(255, 250, 220, 235)):
    d.polygon([(x, y - r * 2), (x + r * 0.4, y), (x, y + r * 2), (x - r * 0.4, y)], fill=colour)
    d.polygon([(x - r * 2, y), (x, y + r * 0.4), (x + r * 2, y), (x, y - r * 0.4)], fill=colour)


def chest2(img, cx, base, w, glow=(255, 226, 140), crown=False):
    """A treasure chest in three-quarter view: planks with grain, iron corners with rivets, a gold lock, the lid thrown
    back with its gold-trimmed inside, a mound of crystals and coins glowing from within."""
    h = w * 0.5
    depth = w * 0.16
    top = base - h
    x0, x1 = cx - w / 2, cx + w / 2
    g = k.layer()
    ImageDraw.Draw(g).ellipse((cx - w * 1.1, top - w * 0.95, cx + w * 1.1, top + w * 0.35), fill=glow + (190,))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(80)))
    rays = k.layer()
    rd = ImageDraw.Draw(rays)
    for i in range(13):
        a = math.radians(-90 + (i - 6) * 11)
        wid = 0.035 if i % 2 else 0.055
        rd.polygon([(cx, top), (cx + math.cos(a - wid) * 1000, top + math.sin(a - wid) * 1000),
                    (cx + math.cos(a + wid) * 1000, top + math.sin(a + wid) * 1000)], fill=(255, 248, 210, 85 if i % 2 else 55))
    rays = rays.filter(ImageFilter.GaussianBlur(6))
    k.clip_to_field(rays)
    img.alpha_composite(rays)
    d = ImageDraw.Draw(img)
    lid_h = h * 0.95
    lid = [(x0 - 6, top + 4), (x1 + 6, top + 4), (x1 + depth + 18, top - lid_h * 0.55), (x1 + 30, top - lid_h), (x0 - 30, top - lid_h)]
    d.polygon(lid, fill=WOOD_D, outline=(50, 28, 10))
    inner = [(x0 + 18, top), (x1 - 18, top), (x1 + 10, top - lid_h * 0.86), (x0 - 10, top - lid_h * 0.86)]
    d.polygon(inner, fill=(64, 32, 12))
    d.line(inner + [inner[0]], fill=GOLD, width=7)
    for t in (0.33, 0.66):
        ya = top - lid_h * 0.86 * t
        d.line((x0 + 18 - 28 * t, ya, x1 - 18 + 28 * t, ya), fill=(84, 44, 16), width=3)
    ig = k.layer()
    ImageDraw.Draw(ig).ellipse((x0 + 20, top - h * 0.35, x1 - 20, top + h * 0.35), fill=glow + (230,))
    img.alpha_composite(ig.filter(ImageFilter.GaussianBlur(24)))
    rnd = random.Random(12)
    items = []
    for i in range(30):
        x = rnd.uniform(x0 + 30, x1 - 30)
        mound = 1 - ((x - cx) / (w / 2)) ** 2
        y = top + 10 - mound * h * 0.55 + rnd.uniform(-14, 14)
        items.append((y, x, 'c' if rnd.random() < 0.72 else 'o'))
    for y, x, kind in sorted(items):
        if kind == 'c':
            c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(64, 104)).rotate(rnd.uniform(-28, 28), Image.BICUBIC, expand=True)
        else:
            c = coin(48).resize((54, 30)) if rnd.random() < 0.5 else coin(rnd.randint(40, 54))
        img.alpha_composite(c, (round(x - c.width / 2), round(y - c.height * 0.75)))
    d = ImageDraw.Draw(img)
    side = [(x1, top), (x1 + depth, top - depth * 0.45), (x1 + depth, base - depth * 0.45), (x1, base)]
    d.polygon(side, fill=WOOD_D, outline=(50, 28, 10))
    d.rectangle((x0, top, x1, base), fill=WOOD, outline=(50, 28, 10), width=5)
    plank = h / 3
    for j in range(3):
        y0 = top + plank * j
        d.line((x0 + 4, y0 + plank - 1, x1 - 4, y0 + plank - 1), fill=WOOD_D, width=4)
        d.line((x0 + 8, y0 + 8, x1 - 8, y0 + 8), fill=WOOD_L, width=3)
        for q in range(3):
            gy = y0 + plank * (0.35 + 0.2 * q)
            gx = rnd.uniform(x0 + 30, x1 - 160)
            d.arc((gx, gy - 8, gx + rnd.uniform(80, 150), gy + 8), 200, 340, fill=(126, 74, 30), width=2)
    for bx in (x0 + w * 0.17, x1 - w * 0.17):
        d.rectangle((bx - 20, top, bx + 20, base), fill=GOLD, outline=GOLD_D, width=3)
        d.line((bx - 12, top + 4, bx - 12, base - 4), fill=GOLD_L, width=3)
    for (ax, ay), (sx, sy) in (((x0, top), (1, 1)), ((x1, top), (-1, 1)), ((x0, base), (1, -1)), ((x1, base), (-1, -1))):
        d.polygon([(ax, ay), (ax + sx * 56, ay), (ax, ay + sy * 56)], fill=IRON, outline=IRON_D)
        d.ellipse((ax + sx * 14 - 5, ay + sy * 14 - 5, ax + sx * 14 + 5, ay + sy * 14 + 5), fill=(200, 204, 210), outline=IRON_D)
    d.rectangle((x0, top - 4, x1, top + 20), fill=GOLD, outline=GOLD_D, width=3)
    d.line((x0 + 6, top + 4, x1 - 6, top + 4), fill=GOLD_L, width=3)
    d.rounded_rectangle((cx - 40, top + 6, cx + 40, top + 100), 12, fill=GOLD, outline=GOLD_D, width=4)
    d.rounded_rectangle((cx - 28, top + 18, cx + 28, top + 88), 8, outline=GOLD_L, width=3)
    d.ellipse((cx - 10, top + 38, cx + 10, top + 58), fill=(70, 40, 10))
    d.polygon([(cx - 6, top + 52), (cx + 6, top + 52), (cx + 9, top + 76), (cx - 9, top + 76)], fill=(70, 40, 10))
    for i in range(9):
        x = cx + rnd.uniform(-w * 0.75, w * 0.75)
        if abs(x - cx) < w * 0.2:
            continue
        if rnd.random() < 0.55:
            c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(44, 62)).rotate(rnd.uniform(-50, 50), Image.BICUBIC, expand=True)
        else:
            c = coin(44).resize((52, 26))
        img.alpha_composite(c, (round(x - c.width / 2), round(base - c.height * 0.55 + rnd.uniform(0, 14))))
    if crown:
        cr = crown_shape(170)
        img.alpha_composite(cr, (round(cx - cr.width / 2), round(top - h * 0.55 - cr.height - 10)))
    d = ImageDraw.Draw(img)
    for _ in range(18):
        a = rnd.uniform(math.pi * 1.05, math.pi * 1.95)
        rr = rnd.uniform(w * 0.45, w * 0.95)
        sparkle(d, cx + math.cos(a) * rr, top - h * 0.2 + math.sin(a) * rr * 0.7, rnd.randint(4, 9))


def flying_crystals(img, start, end, n=4, lift=160):
    """Crystals flying from the chest to the reward along an arc, each with a fading trail."""
    (sx, sy), (ex, ey) = start, end
    for j in range(n):
        t = 0.25 + j * 0.18
        mx = sx + (ex - sx) * t
        my = sy + (ey - sy) * t - math.sin(math.pi * t) * lift
        trail = k.layer()
        td = ImageDraw.Draw(trail)
        for q in range(8):
            tt = t - q * 0.02
            if tt < 0:
                break
            qx = sx + (ex - sx) * tt
            qy = sy + (ey - sy) * tt - math.sin(math.pi * tt) * lift
            r = 12 - q
            td.ellipse((qx - r, qy - r, qx + r, qy + r), fill=(255, 236, 255, 150 - q * 17))
        img.alpha_composite(trail.filter(ImageFilter.GaussianBlur(3)))
        c = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=48 + j * 4).rotate(-20 + j * 12, Image.BICUBIC, expand=True)
        img.alpha_composite(c, (round(mx - c.width / 2), round(my - c.height / 2)))


def wax_seal(img, cx, cy, top, big, wax=(176, 36, 40)):
    """A wax seal on two ribbon tails."""
    d = ImageDraw.Draw(img)
    dark = tuple(round(c * 0.5) for c in wax)
    for side in (-1, 1):
        d.polygon([(cx + side * 20, cy + 40), (cx + side * 62, cy + 40), (cx + side * 74, cy + 150), (cx + side * 50, cy + 132),
                   (cx + side * 30, cy + 156)], fill=(236, 178, 64), outline=(150, 96, 24))
    r = 96
    pts = []
    rnd = random.Random(3)
    for i in range(30):
        a = math.pi * 2 * i / 30
        rr = r + rnd.uniform(-4, 10)
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    d.polygon([(x + 6, y + 10) for x, y in pts], fill=(0, 0, 0, 100))
    d.polygon(pts, fill=wax, outline=dark)
    d.ellipse((cx - r + 16, cy - r + 16, cx + r - 16, cy + r - 16), fill=tuple(min(255, round(c * 1.12)) for c in wax), outline=dark, width=4)
    d.arc((cx - r + 24, cy - r + 24, cx + r - 24, cy + r - 24), 200, 260, fill=(255, 190, 180), width=5)
    d.text((cx, cy - 28), top, font=k.font(26, 'Rubik-Bold.ttf'), fill=(255, 232, 214), anchor='mm')
    d.text((cx, cy + 16), big, font=k.font(56), fill=(255, 248, 236), anchor='mm', stroke_width=3, stroke_fill=dark)


def scroll(img, cx, cy, w, line1, line2):
    """A parchment scroll with rolled ends: the place, big, and the board under it."""
    d = ImageDraw.Draw(img)
    h = 120
    d.rounded_rectangle((cx - w / 2 + 6, cy - h / 2 + 12, cx + w / 2 + 6, cy + h / 2 + 12), 18, fill=(0, 0, 0, 90))
    d.rectangle((cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2), fill=(247, 232, 196), outline=(150, 96, 52), width=4)
    for side in (-1, 1):
        ex = cx + side * w / 2
        d.ellipse((ex - 26, cy - h / 2 - 10, ex + 26, cy + h / 2 + 10), fill=(226, 200, 150), outline=(150, 96, 52), width=4)
        d.ellipse((ex - 10, cy - h / 2 + 6, ex + 10, cy + h / 2 - 6), fill=(200, 168, 112))
    d.text((cx, cy - 22), line1, font=k.font(46), fill=INK, anchor='mm')
    d.text((cx, cy + 32), line2, font=k.font(27, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='mm')


def big_reward(img, cx, cy, amount):
    """«+30» with a crystal: a gold plaque."""
    d = ImageDraw.Draw(img)
    f = k.font(68)
    ic = k.piece(k.ICONS + 'Res_UpgradeCrystal.png', h=84)
    text = '+%d' % amount
    tw = d.textlength(text, font=f)
    w = tw + ic.width + 90
    d.rounded_rectangle((cx - w / 2, cy - 54 + 8, cx + w / 2, cy + 54 + 8), 34, fill=(150, 96, 24))
    d.rounded_rectangle((cx - w / 2, cy - 54, cx + w / 2, cy + 54), 34, fill=(255, 222, 130), outline=(150, 96, 24), width=5)
    d.rounded_rectangle((cx - w / 2 + 10, cy - 46, cx + w / 2 - 10, cy - 4), 26, fill=(255, 238, 180))
    x = cx - w / 2 + 34
    d.text((x, cy + 4), text, font=f, fill=(92, 52, 8), anchor='lm', stroke_width=3, stroke_fill=(255, 246, 214))
    img.alpha_composite(ic, (round(x + tw + 16), round(cy - ic.height / 2)))


def concept_c2(week=False):
    if week:
        top, bottom, rib, glow = (120, 60, 170), (52, 18, 80), k.PURPLE_RIB, (255, 214, 150)
    else:
        top, bottom, rib, glow = (240, 150, 60), (130, 46, 20), k.RED_RIB, (255, 226, 140)
    img = k.backdrop()
    img = Image.alpha_composite(img, k.window(k.field(k.IX1 - k.IX0, k.IY1 - k.IY0, top, bottom, field_icons(), 43 if week else 41)))
    img = k.figure(img, 'King', 640, 290)
    chest_x = 830
    chest2(img, chest_x, 890, 480, glow, crown=week)
    # the results on a parchment at the right
    px0, px1 = 1170, 1790
    img = k.parchment(img, (px0, 350, px1, 990))
    img = k.ribbon(img, 'Итоги недели' if week else 'Итоги дня', rib)
    # the period's badge at the ribbon's left end: the leaderboard icon (sun / calendar «7»)
    icon = k.piece(R + 'Design/store/' + ('Leaderboard_Week.png' if week else 'Leaderboard_Day.png'), h=150)
    mask = Image.new('L', icon.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, icon.width - 1, icon.height - 1), 34, fill=255)
    icon.putalpha(mask)
    img.alpha_composite(icon, (395, 150))
    pcx = (px0 + px1) / 2
    if week:
        wax_seal(img, pcx, 490, 'место', '2', wax=(200, 150, 30))
        place, sub, amount = '2-е место!', '61 300 очков за неделю', 400
    else:
        wax_seal(img, pcx, 490, 'лучшие', '5%')
        place, sub, amount = '37-е место', '12 450 очков за день', 30
    d = ImageDraw.Draw(img)
    d.text((pcx, 650), place, font=k.font(58), fill=INK, anchor='mm')
    d.text((pcx, 702), 'из 2 140 защитников', font=k.font(30, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='mm')
    d.text((pcx, 742), sub, font=k.font(30, 'Rubik-Medium.ttf'), fill=(110, 80, 40), anchor='mm')
    big_reward(img, pcx, 830, amount)
    k.button(img, pcx, 930, 380, 'Забрать', 'green')
    flying_crystals(img, (chest_x + 250, 770), (pcx - 150, 850), lift=40)
    return k.caption(img, 'C v2 «Сундук»: ' + ('неделя, 2-е место: корона над сундуком, золотая печать «место 2»' if week else
                                                 'день, 37-е место: сундук с кристаллами и монетами, печать «лучшие 5%», кристаллы летят к награде'))

# ================================================================ the game's pieces of the APPROVED first C (2026-11-28)
GAME = R + 'Assets/_Project/UI/InvasionResults/'
C_SEAL = (W / 2 + 250, 500)
C_PLAQUE = (W / 2 - 360, 715, W / 2 + 360, 800)
C_REWARD = (W / 2 - 150, 807, W / 2 + 150, 903)
C_CLAIM = (W / 2, 950, 440)


def game_pieces_c():
    """Window (frame, field, King, Queen, chest), Band, Seal, Plaque, RewardPlaque, ClaimButton + layout.json for
    SetupProject.BuildInvasionResultsWindow; every word and number is the game's."""
    import json
    win = k.window(k.field(k.IX1 - k.IX0, k.IY1 - k.IY0, (236, 150, 60), (130, 50, 20), field_icons(), 41))
    win = k.figure(win, 'King', 640, 300)
    win = k.figure(win, 'Queen', 600, 1630)
    chest(win, W / 2, 700, 360)
    band = k.ribbon(k.layer(), None, k.RED_RIB)
    sl = k.layer()
    seal(sl, C_SEAL[0], C_SEAL[1], None, None)
    plaque = k.layer()
    ImageDraw.Draw(plaque).rounded_rectangle(C_PLAQUE, 26, fill=(247, 232, 196), outline=(150, 96, 52), width=4)
    reward = k.layer()
    ImageDraw.Draw(reward).rounded_rectangle(C_REWARD, 26, fill=(232, 212, 166), outline=(176, 140, 80), width=4)
    btn = k.layer()
    k.button(btn, C_CLAIM[0], C_CLAIM[1], C_CLAIM[2], None, 'green')
    rx0, rx1, ry0, ry1 = 455, 1465, k.Y0 - 82, k.IY0 + 66
    sx, sy = C_SEAL
    cx = W / 2
    texts = {
        'Title': (rx0 + 40, ry0 + 24, rx1 - 40, ry1 - 10),
        'SealTop': (sx - 70, sy - 46, sx + 70, sy - 8),
        'SealBig': (sx - 76, sy - 14, sx + 76, sy + 46),
        'Line1': (C_PLAQUE[0] + 20, 722, C_PLAQUE[2] - 20, 764),
        'Line2': (C_PLAQUE[0] + 20, 764, C_PLAQUE[2] - 20, 794),
        'Reward': (C_REWARD[0] + 20, C_REWARD[1] + 6, cx + 40, C_REWARD[3] - 6),
        'RewardIcon': (cx + 50, C_REWARD[1] + 16, cx + 120, C_REWARD[3] - 16),
        'ClaimLabel': (cx - C_CLAIM[2] / 2 + 24, C_CLAIM[1] - 46, cx + C_CLAIM[2] / 2 - 24, C_CLAIM[1] + 50),
    }
    os.makedirs(GAME, exist_ok=True)
    layout = {'reference': [W, H], 'frame': [k.X0, k.Y0, k.X1, k.Y1], 'pieces': [], 'texts': []}
    for name, lay in (('Window', win), ('Band', band), ('Seal', sl), ('Plaque', plaque), ('RewardPlaque', reward), ('ClaimButton', btn)):
        bb = lay.getbbox()
        lay.crop(bb).save(GAME + name + '.png', optimize=True)
        layout['pieces'].append({'name': name, 'rect': list(bb)})
    for name, rect in texts.items():
        layout['texts'].append({'name': name, 'rect': [round(v) for v in rect]})
    with open(GAME + 'layout.json', 'w', encoding='utf-8') as f:
        json.dump(layout, f, indent=1)
    print(GAME + 'layout.json')


if __name__ == '__main__':
    shots = []
    import sys
    if 'game' in sys.argv:
        game_pieces_c()
        sys.exit(0)
    if 'c2' in sys.argv:
        for name, week in (('C2_Day', False), ('C2_Week', True)):
            img = concept_c2(week).convert('RGB')
            img.save(OUT + 'InvasionResults_%s.png' % name, optimize=True)
            img.resize((960, 540)).save(os.environ.get('TEMP', '.') + '/results_%s.jpg' % name, quality=80)
            print(OUT + 'InvasionResults_%s.png' % name)
        sys.exit(0)
    for name, make in (('A', concept_a), ('B', concept_b), ('C', concept_c)):
        img = make().convert('RGB')
        path = OUT + 'InvasionResults_%s.png' % name
        img.save(path, optimize=True)
        shots.append(img)
        print(path)
    sheet = Image.new('RGB', (W, H * 3 // 2))
    for i, s in enumerate(shots):
        sheet.paste(s.resize((W // 2, H // 2)), ((i % 2) * W // 2, (i // 2) * H // 2))
    sheet.resize((W // 2, H * 3 // 4)).save(os.environ.get('TEMP', '.') + '/invasion_results_sheet.jpg', quality=80)
