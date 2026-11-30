"""Concepts for the squad windows «Создание отрядов» / «Управление отрядами» (the user, 2026-11-30: «предложи улучшенные
окна»), drawn over the user's own game screen with the game's pieces:

    python Tools/ui/squad_window_concepts.py      -> Design/ui/SquadWindow_A.png, _B1.png, _B2.png

A  «Штаб»: one window instead of two tabs -- squads down the left, the chosen one on the right: makeup by soldier type
   with -/+ steppers against the Garrison, strength line, behaviour and formation as big captioned cards.
B  two tabs kept, made readable: «Состав» moves soldiers by TYPE (stacks with counts, «1» / «все» arrows between the
   Garrison and the chosen squad); «Приказы» = crest, name, behaviour and formation cards with a picture of the order.
Numbers on the pictures are made up.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import invasion_signin_concepts as k  # noqa: E402

W, H = k.W, k.H
R = k.R
SHOT = R + 'playtest_shots/army_5_squad_row.png'
INK = (64, 40, 18)
SOFT = (126, 90, 52)
PARCH = (247, 232, 196)
CARD = (255, 246, 220)
LINE = (199, 154, 90)
GOLD = (232, 172, 52)
GREEN = (82, 168, 52)

TYPES = [('Militia', 'Ополчение'), ('Spearman', 'Копейщик'), ('Archer', 'Лучник'), ('ManAtArms', 'Латник'),
         ('Knight', 'Рыцарь')]


def portrait(name, size):
    p = k.piece(k.ICONS + 'Portrait%s.png' % name)
    side = min(p.size)
    p = p.crop(((p.width - side) // 2, 0, (p.width - side) // 2 + side, side)).resize((size, size), Image.LANCZOS)
    m = Image.new('L', (size, size), 0)
    ImageDraw.Draw(m).ellipse((0, 0, size - 1, size - 1), fill=255)
    out = Image.new('RGBA', (size, size), (170, 226, 190, 255))
    out.alpha_composite(p)
    out.putalpha(m)
    return out


def glyph(name, h, colour=None, folder=None):
    a = k.piece((folder or k.GLYPHS) + name, h=h)
    return k.tinted(a, colour) if colour else a


def crest(i, h):
    return k.piece(k.GLYPHS + 'Crest_%d.png' % i, h=h)


def backdrop():
    img = Image.open(SHOT).convert('RGBA').resize((W, H), Image.LANCZOS)
    return Image.alpha_composite(img.filter(ImageFilter.GaussianBlur(5)), Image.new('RGBA', (W, H), (16, 8, 4, 150)))


def frame(img, box, title):
    """A wood frame with a parchment field and the gold ribbon title, like the game's big windows."""
    x0, y0, x1, y1 = box
    sh = k.layer()
    ImageDraw.Draw(sh).rounded_rectangle((x0 + 8, y0 + 24, x1 + 8, y1 + 24), 50, fill=(0, 0, 0, 170))
    img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(22)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(box, 50, fill=(92, 54, 26), outline=(44, 24, 8), width=7)
    d.rounded_rectangle((x0 + 14, y0 + 14, x1 - 14, y1 - 14), 42, fill=(126, 77, 37))
    for y in range(y0 + 30, y1 - 20, 26):
        d.line((x0 + 26, y, x1 - 26, y + 3), fill=(113, 68, 32), width=2)
    img = k.parchment(img, (x0 + 30, y0 + 30, x1 - 30, y1 - 30))
    # the ribbon, scaled to the window's top
    rib = k.ribbon(k.layer(), title, k.GOLD_RIB, size=60)
    rib = rib.crop((300, 0, 1620, 340))
    rib = rib.resize((round(rib.width * 0.55), round(rib.height * 0.55)), Image.LANCZOS)
    img.alpha_composite(rib, (round((x0 + x1) / 2 - rib.width / 2), y0 - 100))
    # the red close cross
    cx, cy = x1 - 18, y0 + 18
    d = ImageDraw.Draw(img)
    d.ellipse((cx - 44, cy - 40, cx + 44, cy + 48), fill=(70, 14, 8))
    d.ellipse((cx - 44, cy - 46, cx + 44, cy + 42), fill=(196, 56, 40), outline=(90, 20, 10), width=5)
    d.line((cx - 18, cy - 20, cx + 18, cy + 16), fill='white', width=10)
    d.line((cx + 18, cy - 20, cx - 18, cy + 16), fill='white', width=10)
    return img


def card(d, box, fill=CARD, outline=LINE, width=3, r=18):
    d.rounded_rectangle((box[0], box[1] + 5, box[2], box[3] + 5), r, fill=(180, 140, 90))
    d.rounded_rectangle(box, r, fill=fill, outline=outline, width=width)


def round_btn(img, cx, cy, r, label, fill=(236, 218, 176), out=(130, 92, 50), tc=INK, size=40):
    d = ImageDraw.Draw(img)
    d.ellipse((cx - r, cy - r + 6, cx + r, cy + r + 6), fill=out)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=fill, outline=out, width=4)
    d.text((cx, cy), label, font=k.font(size), fill=tc, anchor='mm')


def text(d, xy, s, size, fill=INK, anchor='la', bold=False):
    d.text(xy, s, font=k.font(size, 'Rubik-ExtraBold.ttf' if bold else 'Rubik-Bold.ttf'), fill=fill, anchor=anchor)


def toggle(img, x, y, on, label):
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((x, y, x + 96, y + 52), 26, fill=GREEN if on else (190, 170, 140), outline=(40, 90, 24) if on else SOFT, width=3)
    cx = x + (70 if on else 26)
    d.ellipse((cx - 22, y + 4, cx + 22, y + 48), fill='white', outline=(120, 100, 70), width=2)
    text(d, (x + 116, y + 26), label, 30, anchor='lm')


def formation_pic(d, cx, cy, kind, s=10, col=INK):
    pts = []
    if kind == 0:
        pts = [(i, j) for i in range(-1, 2) for j in range(-1, 2)]
    elif kind == 1:
        pts = [(0, -1), (-0.6, 0), (0.6, 0), (-1.2, 1), (0, 1), (1.2, 1)]
    else:
        pts = [(-1.2, -0.9), (0.4, -1.1), (1.1, 0.1), (-0.3, 0.2), (-1.1, 1.0), (0.6, 1.1)]
    for px, py in pts:
        x, y = cx + px * s * 2.6, cy + py * s * 2.6
        d.ellipse((x - s, y - s, x + s, y + s), fill=col)


BEHAVIOURS = [('Hud_Shield.png', 'Стоять', 'держат место'), ('Hud_Home.png', 'Защищать', 'идут к атаке на город'),
              ('Swords.png', 'Наступать', 'сами ищут врага'), ('Hud_Flag', 'Патруль', 'ходят по маршруту')]
FORMATIONS = [('Квадрат', 'плотно'), ('Клин', 'пробивает'), ('Россыпь', 'от стрел')]


def behaviour_icon(name, h):
    if name == 'Hud_Flag':
        # patrol has no glyph of its own (the game shows the King's portrait): a path of footprints
        a = k.layer().crop((0, 0, h, h))
        dd = ImageDraw.Draw(a)
        for i, (x, y) in enumerate(((0.2, 0.8), (0.4, 0.55), (0.6, 0.62), (0.8, 0.3))):
            dd.ellipse((x * h - 7, y * h - 9, x * h + 7, y * h + 9), fill=INK)
        dd.line((0.78 * h, 0.32 * h, 0.78 * h, 0.02 * h), fill=INK, width=5)
        dd.polygon([(0.78 * h, 0.02 * h), (h, 0.1 * h), (0.78 * h, 0.18 * h)], fill=(200, 50, 40))
        return a
    return glyph(name, h, INK)


def orders(img, x0, y0, x1, chosen_b=2, chosen_f=1, big=True, bh=150, fh=120):
    """Behaviour (4) and formation (3) as captioned cards in one band from x0 to x1."""
    d = ImageDraw.Draw(img)
    text(d, (x0, y0), 'Поведение', 32, SOFT, bold=True)
    gap = 14
    bw = (x1 - x0 - gap * 3) / 4 if big else 0
    for i, (ic, name, sub) in enumerate(BEHAVIOURS):
        bx = x0 + i * (bw + gap)
        on = i == chosen_b
        card(d, (bx, y0 + 46, bx + bw, y0 + 46 + bh), fill=(255, 232, 160) if on else CARD,
             outline=GOLD if on else LINE, width=6 if on else 3)
        img.alpha_composite(behaviour_icon(ic, 56), (round(bx + 20), round(y0 + 46 + bh * 0.33 - 28)))
        d = ImageDraw.Draw(img)
        text(d, (bx + 92, y0 + 46 + bh * 0.33), name, 34, bold=True, anchor='lm')
        text(d, (bx + 20, y0 + 46 + bh * 0.75), sub, 25, SOFT, anchor='lm')
    fy = y0 + 46 + bh + 22
    text(d, (x0, fy), 'Построение', 32, SOFT, bold=True)
    fw = (x1 - x0 - gap * 2) / 3
    for i, (name, sub) in enumerate(FORMATIONS):
        bx = x0 + i * (fw + gap)
        on = i == chosen_f
        card(d, (bx, fy + 46, bx + fw, fy + 46 + fh), fill=(255, 232, 160) if on else CARD,
             outline=GOLD if on else LINE, width=6 if on else 3)
        formation_pic(d, bx + 70, fy + 46 + fh / 2, i, 7 if fh < 110 else 8)
        text(d, (bx + 140, fy + 46 + fh * 0.36), name, 34, bold=True, anchor='lm')
        text(d, (bx + 140, fy + 46 + fh * 0.72), sub, 25, SOFT, anchor='lm')
    return img


def squad_strip_entry(img, d, box, icon, name, count, on):
    card(d, box, fill=(255, 232, 160) if on else CARD, outline=GOLD if on else LINE, width=6 if on else 3)
    img.alpha_composite(icon, (round(box[0] + 18), round((box[1] + box[3]) / 2 - icon.height / 2)))
    d = ImageDraw.Draw(img)
    text(d, (box[0] + 110, (box[1] + box[3]) / 2 - 18), name, 32, bold=True, anchor='lm')
    text(d, (box[0] + 110, (box[1] + box[3]) / 2 + 20), count, 26, SOFT, anchor='lm')
    return d


def concept_a():
    img = backdrop()
    box = (90, 175, 1830, 1062)
    img = frame(img, box, 'Штаб армии')
    d = ImageDraw.Draw(img)
    # left: the squads
    lx0, lx1, ly = 140, 560, 270
    text(d, (lx0, ly), 'Отряды  2 / 5', 32, SOFT, bold=True)
    rows = [(glyph('Hud_Home.png', 64, INK), 'Гарнизон', '8 бойцов · охраняет', False),
            (crest(0, 76), 'Отряд 1', '5 бойцов · наступает', True),
            (crest(1, 76), 'Стража моста', '4 бойца · стоит', False)]
    for i, (ic, name, sub, on) in enumerate(rows):
        y = ly + 50 + i * 118
        d = squad_strip_entry(img, d, (lx0, y, lx1, y + 104), ic, name, sub, on)
    y = ly + 50 + 3 * 118
    d.rounded_rectangle((lx0, y, lx1, y + 92), 18, outline=SOFT, width=4)
    text(d, ((lx0 + lx1) / 2, y + 46), '+  Новый отряд', 34, SOFT, anchor='mm', bold=True)
    text(d, (lx0, y + 128), 'Машины: Таран ×1', 28, SOFT)
    # right: the chosen squad
    rx0, rx1 = 600, 1780
    img.alpha_composite(crest(0, 96), (rx0, 268))
    d = ImageDraw.Draw(img)
    text(d, (rx0 + 110, 270), 'Отряд 1', 50, bold=True)
    round_btn(img, rx0 + 420, 298, 30, 'Aa', size=28)
    d = ImageDraw.Draw(img)
    text(d, (rx0 + 110, 332), 'Сила 820  ·  Здоровье 1 240', 28, SOFT)
    toggle(img, rx1 - 520, 290, True, 'Пополнять из Гарнизона')
    d = ImageDraw.Draw(img)
    # makeup by type
    text(d, (rx0, 384), 'Состав', 32, SOFT, bold=True)
    counts = [(0, 6), (2, 2), (2, 0), (1, 0), (0, 1)]
    for i, ((pid, name), (inq, ing)) in enumerate(zip(TYPES, counts)):
        col, row = i % 2, i // 2
        bx = rx0 + col * 595
        by = 426 + row * 88
        card(d, (bx, by, bx + 575, by + 80), r=16)
        img.alpha_composite(portrait(pid, 64), (bx + 10, by + 8))
        d = ImageDraw.Draw(img)
        text(d, (bx + 86, by + 26), name, 30, bold=True, anchor='lm')
        text(d, (bx + 86, by + 58), 'в гарнизоне: %d' % ing, 23, SOFT, anchor='lm')
        round_btn(img, bx + 380, by + 40, 28, '–', size=40)
        d = ImageDraw.Draw(img)
        text(d, (bx + 440, by + 40), str(inq), 40, bold=True, anchor='mm')
        round_btn(img, bx + 500, by + 40, 28, '+', fill=(150, 214, 110) if ing else (220, 210, 190),
                  out=(50, 110, 30) if ing else (170, 150, 120), size=40)
        d = ImageDraw.Draw(img)
    img = orders(img, rx0, 690, rx1, bh=108, fh=90)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((rx1 - 250, 230 + 0, rx1 - 250, 230), 1)
    k.caption(img, 'Концепт A «Штаб»: одно окно вместо двух вкладок; слева отряды, справа выбранный: состав по видам '
                   'с −/+ из Гарнизона, сила, приказы крупными карточками')
    img.convert('RGB').save(R + 'Design/ui/SquadWindow_A.png')


def tabs(img, x0, y, names, active):
    d = ImageDraw.Draw(img)
    x = x0
    for i, n in enumerate(names):
        w = 330
        on = i == active
        d.rounded_rectangle((x, y, x + w, y + 76), 22, fill=(232, 172, 52) if on else (214, 192, 150),
                            outline=(110, 70, 20) if on else SOFT, width=5 if on else 3)
        text(d, (x + w / 2, y + 38), n, 36, (70, 36, 6) if on else SOFT, anchor='mm', bold=True)
        x += w + 18


def stack(img, d, box, pid, name, count, level='ур. 3'):
    card(d, box, r=16)
    p = portrait(pid, 78)
    for j in range(2, 0, -1):
        img.alpha_composite(portrait(pid, 78), (box[0] + 14 + j * 10, box[1] + 10 - j * 4))
    img.alpha_composite(p, (box[0] + 14, box[1] + 10))
    d = ImageDraw.Draw(img)
    text(d, (box[0] + 130, box[1] + 32), name, 30, bold=True, anchor='lm')
    text(d, (box[0] + 130, box[1] + 68), level, 24, SOFT, anchor='lm')
    d.ellipse((box[2] - 86, box[1] + 18, box[2] - 16, box[1] + 82), fill=(92, 54, 26))
    text(d, (box[2] - 51, box[1] + 50), '×%d' % count, 30, (255, 236, 180), anchor='mm', bold=True)
    return d


def concept_b1():
    img = backdrop()
    box = (90, 175, 1830, 1062)
    img = frame(img, box, 'Отряды')
    tabs(img, 140, 262, ['Состав', 'Приказы'], 0)
    d = ImageDraw.Draw(img)
    # the squads as crest chips across the top
    x = 860
    for i, (ic, name, on) in enumerate(((crest(0, 60), 'Отряд 1', True), (crest(1, 60), 'Стража моста', False))):
        w = 300
        card(d, (x, 264, x + w, 338), fill=(255, 232, 160) if on else CARD, outline=GOLD if on else LINE, width=6 if on else 3)
        img.alpha_composite(ic, (x + 12, 271))
        d = ImageDraw.Draw(img)
        text(d, (x + 82, 301), name, 30, bold=True, anchor='lm')
        x += w + 14
    d.rounded_rectangle((x, 264, x + 76, 338), 18, outline=SOFT, width=4)
    text(d, (x + 38, 301), '+', 50, SOFT, anchor='mm', bold=True)
    # two camps
    lx0, lx1, rx0, rx1 = 140, 820, 1100, 1780
    for x0, x1, ic, title, sub in ((lx0, lx1, glyph('Hud_Home.png', 50, INK), 'Гарнизон', '8 бойцов · всегда дома'),
                                   (rx0, rx1, crest(0, 56), 'Отряд 1', '5 бойцов · сила 820')):
        img.alpha_composite(ic, (x0, 362))
        d = ImageDraw.Draw(img)
        text(d, (x0 + 70, 362), title, 40, bold=True)
        text(d, (x0 + 70, 408), sub, 26, SOFT)
        d.rounded_rectangle((x0, 450, x1, 930), 20, fill=(240, 220, 176), outline=LINE, width=3)
    left = [('Militia', 'Ополчение', 6), ('Spearman', 'Копейщик', 2)]
    right = [('Spearman', 'Копейщик', 2), ('Archer', 'Лучник', 2), ('Knight', 'Рыцарь', 1)]
    for i, (pid, name, n) in enumerate(left):
        d = stack(img, d, (lx0 + 16, 466 + i * 112, lx1 - 16, 566 + i * 112), pid, name, n)
    for i, (pid, name, n) in enumerate(right):
        d = stack(img, d, (rx0 + 16, 466 + i * 112, rx1 - 16, 566 + i * 112), pid, name, n)
    # the selected stack and the arrows between the camps
    d.rounded_rectangle((lx0 + 12, 462, lx1 - 12, 570), 18, outline=GOLD, width=7)
    cx = (lx1 + rx0) / 2
    for i, (label, y) in enumerate((('1  »', 520), ('все  »', 620), ('«  1', 760), ('«  все', 860))):
        button(img, cx, y, 230, label)
    d = ImageDraw.Draw(img)
    text(d, (W / 2, 975), 'Нажмите на вид бойцов, затем стрелку: перейдёт один или все этого вида', 28, SOFT, anchor='mm')
    k.caption(img, 'Концепт B, вкладка «Состав»: бойцы собраны по видам (×6), переводятся по одному или все сразу; '
                   'отряды гербами сверху, сила отряда')
    img.convert('RGB').save(R + 'Design/ui/SquadWindow_B1.png')


def button(img, cx, cy, w, label):
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = cx - w / 2, cy - 38, cx + w / 2, cy + 38
    d.rounded_rectangle((x0, y0 + 8, x1, y1 + 8), 30, fill=(130, 92, 50))
    d.rounded_rectangle((x0, y0, x1, y1), 30, fill=(236, 218, 176), outline=(130, 92, 50), width=5)
    d.rounded_rectangle((x0 + 9, y0 + 8, x1 - 9, cy), 22, fill=(250, 240, 214))
    text(d, (cx, cy + 2), label, 34, INK, anchor='mm', bold=True)


def concept_b2():
    img = backdrop()
    box = (90, 175, 1830, 1062)
    img = frame(img, box, 'Отряды')
    tabs(img, 140, 262, ['Состав', 'Приказы'], 1)
    d = ImageDraw.Draw(img)
    # the squad's banner: crest to pick from a row, name, refill
    img.alpha_composite(crest(0, 110), (150, 360))
    d = ImageDraw.Draw(img)
    text(d, (290, 370), 'Отряд 1', 54, bold=True)
    round_btn(img, 590, 402, 32, 'Aa', size=30)
    d = ImageDraw.Draw(img)
    text(d, (290, 436), '5 бойцов · сила 820', 28, SOFT)
    for i in range(10):
        c = crest(i, 58)
        x = 820 + i * 92
        if i == 0:
            d.rounded_rectangle((x - 8, 352, x + 70, 428), 14, outline=GOLD, width=6)
        img.alpha_composite(c, (x, 360))
    d = ImageDraw.Draw(img)
    text(d, (820, 444), 'Герб отряда', 24, SOFT)
    toggle(img, 1270, 432, True, 'Пополнять из Гарнизона')
    img = orders(img, 150, 500, 1770, bh=130, fh=104)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((150, 950, 1770, 1012), 16, fill=(255, 238, 190), outline=LINE, width=2)
    text(d, (W / 2, 981), 'Наступать: отряд сам идёт на врага в пределах досягаемости и возвращается на свою точку',
         28, INK, anchor='mm')
    k.caption(img, 'Концепт B, вкладка «Приказы»: герб выбирается из ряда, поведение и построение крупными карточками '
                   'с подписью, внизу что делает выбранный приказ')
    img.convert('RGB').save(R + 'Design/ui/SquadWindow_B2.png')


if __name__ == '__main__':
    concept_a()
    concept_b1()
    concept_b2()
    print('done')
