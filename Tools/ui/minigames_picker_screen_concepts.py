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
        d.text((x0 + CW // 2, TOP + 458), 'сегодня кристаллы ×2', font=font(26), fill=(176, 40, 32), anchor='mm')
        ribbon(img, x0 + CW // 2, TOP + 6, 'Игра дня')
    bb = (x0 + 40, TOP + CH - 120, x0 + CW - 40, TOP + CH - 30)
    green_button(img, bb, '', 40)
    if cost:
        stroked(d, (bb[0] + 125, bb[1] + 45), 'Играть', 42, fill=(255, 255, 255), stroke=(40, 90, 20))
        bolt(img, (bb[2] - 70, bb[1] + 45), 46)
        stroked(d, (bb[2] - 36, bb[1] + 48), cost, 34, fill=(255, 255, 255), stroke=(40, 90, 20))
    else:
        stroked(d, ((bb[0] + bb[2]) // 2, bb[1] + 45), 'Играть', 42, fill=(255, 255, 255), stroke=(40, 90, 20))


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


imgs = []
for name, f in [('Picker_A', picker), ('Picker_B', shop), ('Picker_C', unlimited)]:
    im = f()
    im.convert('RGB').save(OUTP + name + '.png')
    imgs.append(im)
sheet = Image.new('RGB', (1920, 1080), (30, 22, 14))
for i, a in enumerate(imgs):
    sheet.paste(a.convert('RGB').resize((960, 540)), ((i % 2) * 960 if i < 2 else 480, (i // 2) * 540))
sheet.save(OUTP + 'Picker_All.png')
