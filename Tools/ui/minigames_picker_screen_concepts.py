"""Concepts (2026-12-12): the mini-games picker SCREEN and the energy shop (the user: the player picks the game himself
and can buy energy -- by ad, packs for money, unlimited for a time; bought energy goes over the max).
    A  the picker: four game cards in a row, «Игра дня» ribbon, energy pill with «+» on top
    B  the energy shop window over it: ad +1, three packs, two unlimited passes
    C  the picker while an unlimited pass runs (∞ instead of the count, «Играть» without the cost)

    python Tools/ui/minigames_picker_screen_concepts.py
writes Design/concepts/minigame-picker/Picker_<A|B|C>.png and Picker_All.png."""
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_td_results_concepts.py'), encoding='utf-8').read()
src = src[:src.index("for name, f in [('TD_End_A'")]
K = {'__name__': 'kit3', '__file__': os.path.join(HERE, 'minigame_td_results_concepts.py')}
exec(compile(src, 'minigame_td_results_concepts.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})

OUTP = R + 'Design/concepts/minigame-picker/'
C = R + 'Design/concepts/'
GAMES = [
    ('Оборона башнями', C + 'minigame-td/TD_A_Play.png', 'Рекорд: 12 волн'),
    ('Три в ряд', C + 'minigame-match3/M3_B_Play_Pieces.png', 'Рекорд: 8 кристаллов'),
    ('Морской забег', C + 'minigame-searun/SeaRun_Unity_1.png', 'Рекорд: 14 кристаллов'),
    ('Найди пару', C + 'minigame-pairs/Bg_A_Tavern.png', 'Рекорд: 6 раундов'),
]
CW, CH, GAP, TOP = 390, 600, 34, 250


def ad_badge(img, c, r=26):
    dd = ImageDraw.Draw(img)
    dd.ellipse((c[0] - r - 4, c[1] - r - 4, c[0] + r + 4, c[1] + r + 4), fill=(255, 246, 222))
    dd.ellipse((c[0] - r, c[1] - r, c[0] + r, c[1] + r), fill=(176, 40, 32))
    dd.polygon([(c[0] - r * 0.35, c[1] - r * 0.5), (c[0] - r * 0.35, c[1] + r * 0.5), (c[0] + r * 0.55, c[1])], fill=(255, 255, 255))


def backdrop():
    img = Image.open(ROW).convert('RGBA').resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(10))
    img.alpha_composite(Image.new('RGBA', img.size, (18, 10, 4, 120)))
    return img


def art(path, w, h):
    a = Image.open(path).convert('RGBA')
    if 'TD_A' in path or 'M3_B' in path:
        a = a.crop((300, 60, 1620, 820))   # skip the concept captions
    s = max(w / a.width, h / a.height)
    a = a.resize((int(a.width * s) + 1, int(a.height * s) + 1), Image.LANCZOS)
    l, t = (a.width - w) // 2, (a.height - h) // 2
    a = a.crop((l, t, l + w, t + h))
    m = Image.new('L', (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, w - 1, h - 1), 22, fill=255)
    a.putalpha(m)
    return a


def ribbon(img, x, y, text):
    d = ImageDraw.Draw(img)
    d.polygon([(x - 150, y - 30), (x + 150, y - 30), (x + 130, y), (x + 150, y + 30), (x - 150, y + 30), (x - 130, y)],
              fill=(196, 40, 36), outline=(110, 20, 16))
    stroked(d, (x, y), text, 30, fill=(255, 236, 150), stroke=(90, 16, 12))


def top_bar(img, energy='3/3', timer='+1 через 42:10', infinite=None):
    d = ImageDraw.Draw(img)
    round_button(img, (70, 66), 44)
    stroked(d, (70, 64), '‹', 64)
    wood_pill(img, (760, 26, 1160, 106), 40)
    bolt(img, (812, 66), 54)
    stroked(d, (930, 66), energy, 44)
    round_button(img, (1110, 66), 34, (60, 150, 40))
    stroked(d, (1110, 63), '+', 50, fill=(255, 255, 255), stroke=(30, 80, 20))
    d.text((960, 124), infinite or timer, font=font(26, True), fill=CREAM, anchor='mm',
           stroke_width=4, stroke_fill=INK)
    wood_pill(img, (1640, 30, 1880, 100), 35)
    put(img, pic(CRYSTAL, height=52), (1690, 65))
    stroked(d, (1790, 65), '125', 40)
    band(img, (960, 200), 560, 'Мини-игры', 48)


def card(img, i, name, path, rec, cost='1', today=False):
    d = ImageDraw.Draw(img)
    x0 = (W - (4 * CW + 3 * GAP)) // 2 + i * (CW + GAP)
    box = (x0, TOP, x0 + CW, TOP + CH)
    shadow_box(img, box, 30)
    d.rounded_rectangle(box, 30, fill=PARCH, outline=WOOD, width=6)
    img.alpha_composite(art(path, CW - 36, 300), (x0 + 18, TOP + 18))
    d.rounded_rectangle((x0 + 18, TOP + 18, x0 + CW - 18, TOP + 318), 22, outline=WOOD_D, width=4)
    d.text((x0 + CW // 2, TOP + 372), name, font=font(36), fill=INK, anchor='mm')
    d.text((x0 + CW // 2, TOP + 418), rec, font=font(26, True), fill=(120, 80, 40), anchor='mm')
    if today:
        mark_today(img, d, x0, TODAY_STYLE)
    bb = (x0 + 40, TOP + CH - 120, x0 + CW - 40, TOP + CH - 30)
    green_button(img, bb, '', 40)
    if cost:
        stroked(d, (bb[0] + 125, bb[1] + 45), 'Играть', 42, fill=(255, 255, 255), stroke=(40, 90, 20))
        bolt(img, (bb[2] - 70, bb[1] + 45), 46)
        stroked(d, (bb[2] - 36, bb[1] + 48), cost, 34, fill=(255, 255, 255), stroke=(40, 90, 20))
    else:
        stroked(d, ((bb[0] + bb[2]) // 2, bb[1] + 45), 'Играть', 42, fill=(255, 255, 255), stroke=(40, 90, 20))


TODAY_STYLE = 'gold'


def mark_today(img, d, x0, style):
    """Where «Игра дня» lives on its card without covering the band above (the user, 2026-12-12)."""
    cx = x0 + CW // 2
    if style == 'gold':
        # 1: the whole card gets a glowing gold frame; a gold plate «Игра дня · ×2» sits inside the picture's bottom
        glow = Image.new('RGBA', img.size, 0)
        ImageDraw.Draw(glow).rounded_rectangle((x0 - 10, TOP - 10, x0 + CW + 10, TOP + CH + 10), 38, outline=(255, 220, 90, 255), width=14)
        img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(8)))
        d.rounded_rectangle((x0, TOP, x0 + CW, TOP + CH), 30, outline=(232, 170, 40), width=8)
        pb = (cx - 130, TOP + 262, cx + 130, TOP + 308)
        d.rounded_rectangle(pb, 20, fill=(250, 210, 80), outline=(150, 96, 20), width=4)
        stroked(d, (cx, TOP + 285), 'Игра дня  ×2', 28, fill=(255, 255, 255), stroke=(120, 70, 10))
    elif style == 'corner':
        # 2: a red sash across the picture's top-right corner, clipped to the picture
        lay = Image.new('RGBA', (CW - 36, 300), 0)
        ld = ImageDraw.Draw(lay)
        w = CW - 36
        ld.polygon([(w - 190, 0), (w - 110, 0), (w, 110), (w, 190)], fill=(196, 40, 36))
        ld.line([(w - 190, 0), (w, 190)], fill=(110, 20, 16), width=4)
        ld.line([(w - 110, 0), (w, 110)], fill=(110, 20, 16), width=4)
        txt = Image.new('RGBA', (240, 50), 0)
        stroked(ImageDraw.Draw(txt), (120, 25), 'Игра дня', 30, fill=(255, 236, 150), stroke=(90, 16, 12))
        txt = txt.rotate(-45, expand=True, resample=Image.BICUBIC)
        lay.alpha_composite(txt, (w - 75 - txt.width // 2, 75 - txt.height // 2))
        m = Image.new('L', lay.size, 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, w - 1, 299), 22, fill=255)
        lay.putalpha(Image.composite(lay.getchannel('A'), Image.new('L', lay.size, 0), m))
        img.alpha_composite(lay, (x0 + 18, TOP + 18))
        d.text((cx, TOP + 458), 'кристаллы ×2', font=font(26), fill=(176, 40, 32), anchor='mm')
    else:
        # 3: a round gold seal «×2» on the picture's corner; «Игра дня» replaces nothing, it is a line under the record
        c = (x0 + CW - 58, TOP + 58)
        d.ellipse((c[0] - 50, c[1] - 50, c[0] + 50, c[1] + 50), fill=(150, 96, 20))
        d.ellipse((c[0] - 44, c[1] - 44, c[0] + 44, c[1] + 44), fill=(250, 200, 60))
        stroked(d, (c[0], c[1] - 12), '×2', 36, fill=(255, 255, 255), stroke=(120, 70, 10))
        put(img, pic(CRYSTAL, height=30), (c[0], c[1] + 22))
        d.rounded_rectangle((cx - 110, TOP + 440, cx + 110, TOP + 478), 18, fill=(196, 40, 36))
        stroked(d, (cx, TOP + 459), 'Игра дня', 26, fill=(255, 236, 150), stroke=(90, 16, 12))


def picker(energy='3/3', infinite=None, cost='1'):
    img = backdrop()
    top_bar(img, energy, infinite=infinite)
    for i, (n, p, r) in enumerate(GAMES):
        card(img, i, n, p, r, cost, today=(i == 2))
    return img


def shop():
    img = picker('0/3')
    img.alpha_composite(Image.new('RGBA', img.size, (12, 8, 4, 170)))
    d = ImageDraw.Draw(img)
    box = (430, 170, 1490, 960)
    parchment(img, box)
    band(img, (960, 190), 760, 'Энергия', 56)
    round_button(img, (1478, 182), 40, (170, 50, 40))
    put(img, pic(UI + 'Glyphs/Hud_Cancel.png', height=40), (1478, 182))
    d.text((960, 268), '0/3   следующая через 42:10', font=font(30, True), fill=INK, anchor='mm')
    # the free one: an ad
    row = (500, 305, 1420, 405)
    d.rounded_rectangle(row, 24, fill=(236, 216, 170), outline=WOOD, width=4)
    bolt(img, (560, 355), 60)
    d.text((610, 338), '+1 энергия', font=font(36), fill=INK, anchor='lm')
    d.text((610, 378), 'за рекламу, ещё 3 сегодня', font=font(24, True), fill=(120, 80, 40), anchor='lm')
    green_button(img, (1180, 320, 1400, 390), '', 36)
    ad_badge(img, (1215, 355), 20)
    stroked(d, (1320, 355), 'Смотреть', 28, fill=(255, 255, 255), stroke=(40, 90, 20))
    # packs
    d.text((960, 445), 'Наборы энергии', font=font(32), fill=INK, anchor='mm')
    for k, (n, price, tag) in enumerate([('5', '0,99 $', ''), ('15', '1,99 $', '+50%'), ('40', '3,99 $', 'выгодно')]):
        x = 640 + k * 320
        b = (x - 140, 475, x + 140, 690)
        d.rounded_rectangle(b, 24, fill=(236, 216, 170), outline=WOOD, width=4)
        for j in range(min(k + 1, 3)):
            bolt(img, (x - 28 * k + 56 * j, 540), 58 + k * 6)
        stroked(d, (x, 598), '×' + n, 38)
        green_button(img, (x - 110, 622, x + 110, 680), price, 30)
        if tag:
            d.rounded_rectangle((x + 30, 462, x + 150, 500), 16, fill=(196, 40, 36))
            stroked(d, (x + 90, 481), tag, 22, fill=(255, 236, 150), stroke=(90, 16, 12))
    # unlimited passes
    d.text((960, 730), 'Безлимит: играй сколько хочешь', font=font(32), fill=INK, anchor='mm')
    for k, (n, price) in enumerate([('1 день', '2,99 $'), ('7 дней', '7,99 $')]):
        x = 720 + k * 480
        b = (x - 220, 760, x + 220, 920)
        d.rounded_rectangle(b, 24, fill=(250, 226, 150), outline=(196, 140, 40), width=5)
        bolt(img, (x - 160, 815), 64)
        stroked(d, (x - 112, 818), '∞', 56, fill=(255, 214, 60))
        d.text((x - 60, 818), n, font=font(40), fill=INK, anchor='lm')
        green_button(img, (x - 110, 852, x + 110, 908), price, 30)
    return img


def unlimited():
    return picker('∞', infinite='Безлимит: ещё 23:41:05', cost=None)


def shop2():
    """The agreed energy window (2026-12-12): unlimited passes on top (big, gold, 7 days «Выгоднее всего», a per-day
    price), packs ⚡25 / ⚡60 below, the ad row (3 a day) at the bottom."""
    global TODAY_STYLE
    TODAY_STYLE = 'gold'
    img = picker('0/3')
    img.alpha_composite(Image.new('RGBA', img.size, (12, 8, 4, 175)))
    d = ImageDraw.Draw(img)
    box = (470, 130, 1450, 1040)
    parchment(img, box)
    band(img, (960, 150), 700, 'Энергия', 56)
    d.text((960, 250), '0/3   следующая через 42:10', font=font(30, True), fill=INK, anchor='mm')
    # passes
    d.text((960, 300), 'Безлимит: играй сколько хочешь', font=font(34), fill=INK, anchor='mm')
    for k, (n, price, per) in enumerate([('1 час', '0,99 $', ''), ('1 день', '2,99 $', ''), ('7 дней', '7,99 $', '')]):
        x = 660 + k * 300
        b = (x - 135, 330, x + 135, 600)
        best = k == 2
        d.rounded_rectangle(b, 26, fill=(252, 228, 150) if not best else (255, 214, 100), outline=(196, 140, 40) if not best else (176, 40, 32), width=6)
        bolt(img, (x - 34, 395), 70)
        stroked(d, (x + 30, 398), '∞', 64, fill=(255, 214, 60))
        d.text((x, 465), n, font=font(40), fill=INK, anchor='mm')
        if per:
            d.text((x, 505), per, font=font(22, True), fill=(150, 40, 30), anchor='mm')
        green_button(img, (x - 105, 525, x + 105, 585), price, 30)
        if best:
            d.rounded_rectangle((x - 115, 314, x + 115, 350), 16, fill=(196, 40, 36))
            stroked(d, (x, 332), 'Выгоднее всего', 24, fill=(255, 236, 150), stroke=(90, 16, 12))
    # packs
    d.text((960, 645), 'Наборы энергии', font=font(30), fill=INK, anchor='mm')
    for k, (n, price, tag) in enumerate([('25', '0,99 $', ''), ('60', '1,99 $', '+20%')]):
        x = 800 + k * 320
        b = (x - 140, 670, x + 140, 830)
        d.rounded_rectangle(b, 22, fill=(236, 216, 170), outline=WOOD, width=4)
        bolt(img, (x - 50, 720), 56)
        stroked(d, (x + 25, 722), '×' + n, 40)
        green_button(img, (x - 100, 762, x + 100, 816), price, 28)
        if tag:
            d.rounded_rectangle((x + 40, 656, x + 140, 690), 14, fill=(196, 40, 36))
            stroked(d, (x + 90, 673), tag, 22, fill=(255, 236, 150), stroke=(90, 16, 12))
    # the ad row
    row = (560, 860, 1360, 950)
    d.rounded_rectangle(row, 22, fill=(236, 216, 170), outline=WOOD, width=4)
    bolt(img, (610, 905), 50)
    d.text((650, 890), '+1 энергия за рекламу', font=font(30), fill=INK, anchor='lm')
    d.text((650, 926), 'ещё 3 сегодня', font=font(22, True), fill=(120, 80, 40), anchor='lm')
    green_button(img, (1130, 873, 1340, 937), '', 30)
    ad_badge(img, (1160, 905), 18)
    stroked(d, (1258, 905), 'Смотреть', 26, fill=(255, 255, 255), stroke=(40, 90, 20))
    # «Закрыть»: underlined text under the window's content, as the «Нет энергии» window's «Подождать»
    w = d.textlength('Закрыть', font=font(30, True))
    d.text((960, 995), 'Закрыть', font=font(30, True), fill=(120, 80, 40), anchor='mm')
    d.line((960 - w / 2, 1015, 960 + w / 2, 1015), fill=(120, 80, 40), width=3)
    return img


if os.environ.get('ENERGY_ONLY'):
    shop2().convert('RGB').save(OUTP + 'Energy_A.png')
    raise SystemExit


CHOICES = [('Today_1_Gold', 'gold', '1. Золотая рамка + плашка'), ('Today_2_Corner', 'corner', '2. Лента в углу картинки'),
           ('Today_3_Seal', 'seal', '3. Печать «×2» + метка')]
shots = []
for name, style, label in CHOICES:
    TODAY_STYLE = style
    im = picker()
    im.convert('RGB').save(OUTP + name + '.png')
    shots.append((im, label))
sheet = Image.new('RGB', (1920, 1620), (30, 22, 14))
sd = ImageDraw.Draw(sheet)
for i, (a, label) in enumerate(shots):
    crop = a.convert('RGB').crop((560, 150, 1360, 950)).resize((640, 640))
    sheet.paste(crop, (i * 640, 0))
    sd.text((i * 640 + 320, 670), label, font=font(34), fill=CREAM, anchor='mm')
sheet.crop((0, 0, 1920, 720)).save(OUTP + 'Today_All.png')
