"""Concept screens for the tower-defence mini-game (the user, 2026-12-10; card Design/features/daily-minigames.md).
The board is rendered from the game's models by Tools/blender/minigame_td_concept.py (src/board.png + src/pads.json);
the HUD is the game's own pieces (resource icons, HUD glyphs, the gift window's green button, the plague band).

    python Tools/ui/minigame_td_concept.py  ->  Design/concepts/minigame-td/TD_A_Play.png, TD_B_Defeat.png
"""
import json
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..') + '/'
SRC = R + 'Design/concepts/minigame-td/src/'
OUT = R + 'Design/concepts/minigame-td/'
UI = R + 'Assets/_Project/UI/'
FONT = R + 'Assets/_Project/Resources/Fonts/Rubik-ExtraBold.ttf'
FONT_M = R + 'Assets/_Project/Resources/Fonts/Rubik-Medium.ttf'
W, H = 1920, 1080
INK = (60, 36, 16)
CREAM = (255, 246, 222)
PARCH = (246, 232, 196)
PARCH_D = (226, 202, 152)
WOOD = (122, 74, 36)
WOOD_D = (70, 40, 18)


def font(size, medium=False):
    return ImageFont.truetype(FONT_M if medium else FONT, size)


def pic(path, height=None, width=None):
    im = Image.open(path).convert('RGBA')
    im = im.crop(im.getbbox())
    if height:
        im = im.resize((max(1, round(im.width * height / im.height)), height), Image.LANCZOS)
    elif width:
        im = im.resize((width, max(1, round(im.height * width / im.width))), Image.LANCZOS)
    return im


def put(img, p, c):
    img.alpha_composite(p, (round(c[0] - p.width / 2), round(c[1] - p.height / 2)))


def stroked(d, xy, text, size, fill=CREAM, stroke=INK, anchor='mm', medium=False):
    d.text(xy, text, font=font(size, medium), fill=fill, stroke_width=max(2, size // 10), stroke_fill=stroke, anchor=anchor)


def shadow_box(img, box, radius, spread=14, alpha=140):
    sh = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(sh).rounded_rectangle((box[0] + 4, box[1] + 8, box[2] + 4, box[3] + 8), radius, fill=(0, 0, 0, alpha))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(spread)))


def wood_pill(img, box, radius=34):
    shadow_box(img, box, radius, 8, 120)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(box, radius, fill=WOOD_D)
    d.rounded_rectangle((box[0] + 4, box[1] + 4, box[2] - 4, box[3] - 4), radius - 4, fill=WOOD)
    d.rounded_rectangle((box[0] + 12, box[1] + 7, box[2] - 12, box[1] + 15), 4, fill=(150, 98, 52))


def round_button(img, c, r, colour=WOOD):
    shadow_box(img, (c[0] - r, c[1] - r, c[0] + r, c[1] + r), r, 8, 120)
    d = ImageDraw.Draw(img)
    d.ellipse((c[0] - r, c[1] - r, c[0] + r, c[1] + r), fill=WOOD_D)
    d.ellipse((c[0] - r + 5, c[1] - r + 5, c[0] + r - 5, c[1] + r - 5), fill=colour)


def parchment(img, box, radius=34):
    shadow_box(img, box, radius, 16, 150)
    p = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]), 0)
    ImageDraw.Draw(p).rounded_rectangle((0, 0, p.width - 1, p.height - 1), radius, fill=PARCH)
    edge = Image.new('RGBA', p.size, 0)
    ImageDraw.Draw(edge).rounded_rectangle((0, 0, p.width - 1, p.height - 1), radius, outline=PARCH_D + (255,), width=26)
    p.alpha_composite(edge.filter(ImageFilter.GaussianBlur(14)))
    mask = Image.new('L', p.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, p.width - 1, p.height - 1), radius, fill=255)
    p.putalpha(mask)
    img.alpha_composite(p, (box[0], box[1]))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(box, radius, outline=WOOD_D, width=6)


def green_button(img, box, text, size=44, icon=None):
    b = Image.open(UI + 'DevGift/ClaimButton.png').convert('RGBA').resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS)
    img.alpha_composite(b, (box[0], box[1]))
    cx, cy = (box[0] + box[2]) // 2, (box[1] + box[3]) // 2 - 4
    if icon is not None:
        put(img, icon, (box[0] + 62, cy))
        cx += 26
    stroked(ImageDraw.Draw(img), (cx, cy), text, size, fill=(255, 255, 255), stroke=(40, 90, 20))


def wood_button(img, box, text, size=36):
    wood_pill(img, box, 30)
    stroked(ImageDraw.Draw(img), ((box[0] + box[2]) // 2, (box[1] + box[3]) // 2), text, size)


def board(dim=0.0, blur=0):
    im = Image.open(SRC + 'board.png').convert('RGBA').resize((W, H), Image.LANCZOS)
    if blur:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    if dim:
        im.alpha_composite(Image.new('RGBA', (W, H), (12, 8, 4, round(255 * dim))))
    return im


COIN = UI + 'Icons/Res_Coins.png'
CRYSTAL = UI + 'Icons/Res_UpgradeCrystal.png'
HEART = UI + 'Glyphs/Hud_Heart.png'


def hud(img, wave=7, hearts=8, coins=145, crystals=2, to_chief=3):
    d = ImageDraw.Draw(img)
    # top left: the wave and how far the next chief is
    wood_pill(img, (30, 26, 400, 112))
    stroked(d, (215, 58), f'Волна {wave}', 44)
    stroked(d, (215, 96), f'вожак через {to_chief}', 24, medium=True)
    # top centre: lives, coins, the run's crystals
    wood_pill(img, (620, 26, 1300, 112))
    # the Town Hall's health instead of hearts
    put(img, pic(UI + 'Icons/Castle.png', height=70), (672, 66))
    d.rounded_rectangle((712, 50, 900, 90), 12, fill=INK)
    d.rounded_rectangle((717, 55, 717 + round(178 * hearts / 10), 85), 9, fill=(90, 190, 60) if hearts > 4 else (220, 60, 40))
    stroked(d, (806, 70), f'{hearts * 50}/500', 26)
    for x, path, text in ((960, COIN, str(coins)), (1160, CRYSTAL, str(crystals))):
        put(img, pic(path, height=58), (x, 69))
        stroked(d, (x + 44, 70), text, 42, anchor='lm')
    # top right: pause, speed x2
    round_button(img, (1740, 70), 46)
    d.rounded_rectangle((1725, 50, 1735, 90), 3, fill=CREAM)
    d.rounded_rectangle((1745, 50, 1755, 90), 3, fill=CREAM)
    round_button(img, (1850, 70), 46, (60, 130, 40))
    stroked(d, (1850, 72), '×2', 38)
    # bottom right: call the next wave early
    green_button(img, (1450, 960, 1890, 1050), '', 34, None)
    stroked(d, (1610, 1001), 'Волну сейчас', 34, fill=(255, 255, 255), stroke=(40, 90, 20))
    put(img, pic(COIN, height=38), (1800, 1005))
    stroked(d, (1846, 1005), '+15', 30, fill=(255, 255, 255), stroke=(40, 90, 20))


TOWERS = [('Лучник', SRC + 'icons/archer.png', 50), ('Пушка', SRC + 'icons/cannon.png', 80),
          ('Маг', SRC + 'icons/mage.png', 90), ('Баллиста', SRC + 'icons/ballista.png', 120)]


def wheel(img, c, coins=145):
    d = ImageDraw.Draw(img)
    ring = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(ring).ellipse((c[0] - 175, c[1] - 175, c[0] + 175, c[1] + 175), outline=(255, 240, 200, 170), width=10)
    img.alpha_composite(ring)
    for (name, path, price), (dx, dy) in zip(TOWERS, ((-175, 0), (0, -175), (175, 0), (0, 175))):
        p = (c[0] + dx, c[1] + dy)
        afford = price <= coins
        round_button(img, p, 74, (238, 222, 184) if afford else (150, 140, 120))
        ic = Image.open(path).convert('RGBA').resize((132, 132), Image.LANCZOS) if 'icons/' in path else pic(path, height=96)
        if not afford:
            g = ic.convert('LA').convert('RGBA'); g.putalpha(ic.getchannel('A')); ic = g
        put(img, ic, (p[0], p[1] - (0 if 'icons/' in path else 10)))
        wood_pill(img, (p[0] - 64, p[1] + 44, p[0] + 64, p[1] + 90), 22)
        put(img, pic(COIN, height=30), (p[0] - 34, p[1] + 67))
        stroked(d, (p[0] + 14, p[1] + 68), str(price), 30, fill=CREAM if afford else (255, 150, 140))
        stroked(d, (p[0], p[1] - 92), name, 28)


def crystal_drop(img, at):
    glow = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(glow).ellipse((at[0] - 70, at[1] - 70, at[0] + 70, at[1] + 70), fill=(150, 220, 255, 150))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(26)))
    put(img, pic(CRYSTAL, height=74), at)
    stroked(ImageDraw.Draw(img), (at[0] + 64, at[1] - 6), '+1', 46, fill=(200, 240, 255), stroke=(20, 40, 90))


def caption(img, lines):
    d = ImageDraw.Draw(img)
    h = 40 * len(lines) + 30
    wide = max(d.textlength(t, font=font(27, True)) for t in lines)
    box = (30, H - h - 24, 30 + round(wide) + 48, H - 24)
    bg = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(bg).rounded_rectangle(box, 18, fill=(20, 12, 6, 190))
    img.alpha_composite(bg)
    for i, t in enumerate(lines):
        d.text((box[0] + 24, box[1] + 18 + i * 40), t, font=font(27, True), fill=CREAM)


def play():
    pads = json.load(open(SRC + 'pads.json'))
    img = board()
    hud(img)
    ch = pads['chief']
    crystal_drop(img, (ch[0] + 20, ch[1] - 60))
    wheel(img, pads['pads'][5])
    caption(img, ['Концепт: оборона башнями. Тап по руине -> колесо из 4 башен с ценами',
                  '(серые -- не хватает монет). Вожак каждую 5-ю волну, из него падает кристалл.',
                  'Орк, дошедший до ратуши, бьёт её: полоска жизней ратуши сверху.'])
    return img


def defeat():
    img = board(0.55, 5)
    d = ImageDraw.Draw(img)
    box = (560, 150, 1360, 940)
    parchment(img, box)
    band = pic(UI + 'Plague/Band.png', width=900)
    put(img, band, (960, 170))
    stroked(d, (960, 158), 'Деревня пала!', 60, fill=(255, 240, 200), stroke=(70, 10, 8))
    rows = [('Волн продержались', '23', None), ('Вожаков побеждено', '4', None), ('Кристаллы за партию', '4', CRYSTAL)]
    for i, (k, v, ic) in enumerate(rows):
        y = 330 + i * 92
        d.text((640, y), k, font=font(40, True), fill=INK, anchor='lm')
        if ic:
            put(img, pic(ic, height=60), (1200, y))
        d.text((1290, y), v, font=font(52), fill=INK, anchor='rm')
        if i < 2:
            d.line((640, y + 46, 1290, y + 46), fill=PARCH_D, width=3)
    d.text((960, 620), 'Рекорд: 31 волна', font=font(32, True), fill=(120, 80, 40), anchor='mm')
    green_button(img, (650, 680, 1270, 790), 'Удвоить: 8', 46, pic(UI + 'Shop/Play.png', height=56))
    put(img, pic(CRYSTAL, height=56), (1180, 731))
    wood_button(img, (760, 815, 1160, 895), 'Забрать 4', 36)
    # the energy under the window
    wood_pill(img, (1380, 26, 1890, 106))
    stroked(d, (1635, 66), 'Энергия 3/5 · +1 через 42:10', 30)
    caption(img, ['Концепт: после поражения -- итог и кристаллы; за рекламу удваиваются.',
                  'Партия стоит 1 энергию, энергия +1 в час.'])
    return img


MENU = R + 'Design/ui/lang/MainMenu_lang_C_under_piggy.png'
LOCK = UI + 'Glyphs/Hud_Lock.png'
DAYS = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс']


def bolt(img, c, h, fill=(255, 214, 60)):
    k = h / 100
    pts = [(10, -50), (-24, 6), (-2, 6), (-12, 50), (24, -8), (2, -8), (14, -50)]
    pts = [(c[0] + x * k, c[1] + y * k) for x, y in pts]
    d = ImageDraw.Draw(img)
    d.polygon(pts, fill=fill, outline=INK, width=max(2, round(5 * k)))


def energy_pill(img, box, now=4, top=5, timer='52:10', size=34):
    wood_pill(img, box, (box[3] - box[1]) // 2)
    cy = (box[1] + box[3]) // 2
    bolt(img, (box[0] + 44, cy), (box[3] - box[1]) * 0.8)
    stroked(ImageDraw.Draw(img), (box[0] + 80, cy), f'{now}/{top}' + (f'   +1 через {timer}' if timer else ''), size, anchor='lm')


def menu_entry():
    img = Image.open(MENU).convert('RGBA')
    d = ImageDraw.Draw(img)
    # the daily mini-game button: left side under the settings cog
    box = (36, 210, 336, 520)
    shadow_box(img, box, 30, 12, 150)
    card = Image.open(UI + 'DailyBonus/Card_big_today.png').convert('RGBA').resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS)
    img.alpha_composite(card, box[:2])
    put(img, pic(SRC + 'icons/mage.png', height=150), (186, 345))
    stroked(d, (186, 246), 'Игра дня', 40)
    stroked(d, (186, 440), 'Оборона башнями', 26)
    put(img, pic(CRYSTAL, height=44), (150, 484))
    stroked(d, (200, 486), '+?', 30)
    energy_pill(img, (46, 540, 326, 608), timer='', size=34)
    # a red dot: energy is full
    d.ellipse((300, 196, 346, 242), fill=(220, 40, 30), outline=(255, 255, 255), width=4)
    stroked(d, (323, 219), '!', 30)
    caption(img, ['Вход в главном меню: кнопка «Игра дня» слева, под ней энергия.',
                  'Красная точка -- энергия полная, пора играть.'])
    return img


def start_window():
    img = board(0.55, 5)
    d = ImageDraw.Draw(img)
    box = (430, 110, 1490, 980)
    parchment(img, box)
    put(img, pic(UI + 'Plague/Band.png', width=1000), (960, 132))
    stroked(d, (960, 120), 'Оборона башнями', 58, fill=(255, 240, 200), stroke=(70, 10, 8))
    # the week strip: today open, the rest locked with their day
    for i, day in enumerate(DAYS):
        x = 560 + i * 133
        today = i == 0
        ph = UI + 'DailyBonus/' + ('Card_today.png' if today else 'Card_ahead.png')
        c = Image.open(ph).convert('RGBA').resize((116, 140), Image.LANCZOS)
        img.alpha_composite(c, (x - 58, 214))
        put(img, pic(SRC + 'icons/archer.png' if today else LOCK, height=80 if today else 52), (x, 290))
        d.text((x, 376), day, font=font(30), fill=INK, anchor='mm')
    d.text((960, 420), 'Каждый день недели -- своя мини-игра', font=font(30, True), fill=(120, 80, 40), anchor='mm')
    rules = [('Не пускай орков к ратуше: восстанавливай руины в башни.', None),
             ('Каждый вожак (каждая 5-я волна) приносит', CRYSTAL),
             ('Волны бесконечные. После поражения -- x2 за рекламу.', None)]
    for i, (t, ic) in enumerate(rules):
        y = 480 + i * 56
        d.text((520, y), '•  ' + t, font=font(30, True), fill=INK, anchor='lm')
        if ic:
            w = d.textlength('•  ' + t, font=font(30, True))
            put(img, pic(ic, height=44), (520 + w + 34, y))
            d.text((520 + w + 62, y), '1', font=font(34), fill=INK, anchor='lm')
    d.line((520, 660, 1400, 660), fill=PARCH_D, width=3)
    put(img, pic(UI + 'Glyphs/Hud_Trophy.png', height=56), (560, 712))
    d.text((600, 712), 'Рекорд: 31 волна', font=font(36), fill=INK, anchor='lm')
    put(img, pic(CRYSTAL, height=52), (1080, 712))
    d.text((1116, 712), 'всего: 46', font=font(36), fill=INK, anchor='lm')
    green_button(img, (620, 780, 1300, 900), '', 50)
    stroked(d, (900, 836), 'Играть', 54, fill=(255, 255, 255), stroke=(40, 90, 20))
    bolt(img, (1080, 836), 64)
    stroked(d, (1130, 838), '1', 50, fill=(255, 255, 255), stroke=(40, 90, 20))
    round_button(img, (1470, 130), 40, (170, 50, 40))
    put(img, pic(UI + 'Glyphs/Hud_Cancel.png', height=40), (1470, 130))
    energy_pill(img, (1380, 26, 1890, 100), size=32)
    caption(img, ['Окно перед партией: неделя игр, правила, рекорд, «Играть» за 1 энергию.'])
    return img


def upgrade_wheel(img, c, coins=145):
    d = ImageDraw.Draw(img)
    ring = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(ring).ellipse((c[0] - 300, c[1] - 200, c[0] + 300, c[1] + 200), fill=(255, 255, 255, 40), outline=(255, 255, 255, 190), width=6)
    img.alpha_composite(ring)
    # the tower's card above it
    wood_pill(img, (c[0] - 150, c[1] - 330, c[0] + 150, c[1] - 262), 30)
    stroked(d, (c[0], c[1] - 296), 'Лучник · ур. 2', 32)
    for (dx, dy), (icon, title, price, col) in zip(((-150, 20), (150, 20)),
            ((UI + 'Glyphs/Upgrade.png', 'Улучшить', '-110', (238, 222, 184)), (UI + 'Glyphs/Hud_Trash.png', 'Продать', '+40', (238, 222, 184)))):
        p = (c[0] + dx, c[1] + dy)
        round_button(img, p, 70, col)
        put(img, pic(icon, height=74), (p[0], p[1] - 6))
        stroked(d, (p[0], p[1] - 92), title, 28)
        wood_pill(img, (p[0] - 64, p[1] + 44, p[0] + 64, p[1] + 90), 22)
        put(img, pic(COIN, height=30), (p[0] - 34, p[1] + 67))
        stroked(d, (p[0] + 14, p[1] + 68), price, 30)


def tower_tap():
    pads = json.load(open(SRC + 'pads.json'))
    img = board()
    hud(img, wave=9, coins=180, to_chief=1)
    upgrade_wheel(img, pads['pads'][4])
    caption(img, ['Тап по построенной башне: круг дальности, «Улучшить» (до 3 уровня) и',
                  '«Продать» (вернёт половину потраченного).'])
    return img


def chief_wave():
    img = board()
    hud(img, wave=10, coins=210, to_chief=0)
    d = ImageDraw.Draw(img)
    tint = Image.new('RGBA', img.size, (120, 0, 0, 60))
    img.alpha_composite(tint)
    put(img, pic(UI + 'Plague/Band.png', width=980), (960, 230))
    stroked(d, (960, 218), 'Идёт вожак!', 64, fill=(255, 240, 200), stroke=(70, 10, 8))
    d.text((960, 300), 'Победи его -- получишь кристалл', font=font(34, True), fill=CREAM, anchor='mm',
           stroke_width=3, stroke_fill=INK)
    # the chief at the portal: a crown marker and a big hp bar
    at = tuple(json.load(open(SRC + 'pads.json'))['chief'])
    glow = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(glow).ellipse((at[0] - 90, at[1] - 60, at[0] + 90, at[1] + 80), outline=(255, 200, 60, 230), width=8)
    img.alpha_composite(glow)
    d.rounded_rectangle((at[0] - 90, at[1] - 110, at[0] + 90, at[1] - 88), 8, fill=INK)
    d.rounded_rectangle((at[0] - 86, at[1] - 106, at[0] + 86, at[1] - 92), 6, fill=(220, 40, 30))
    put(img, pic(CRYSTAL, height=50), (at[0], at[1] - 140))
    caption(img, ['Волна вожака: красный экран на 2 с, баннер, у вожака полоска жизней и кристалл над головой.'])
    return img


def no_energy():
    img = Image.open(MENU).convert('RGBA')
    img.alpha_composite(Image.new('RGBA', img.size, (12, 8, 4, 150)))
    d = ImageDraw.Draw(img)
    box = (620, 250, 1300, 830)
    parchment(img, box)
    put(img, pic(UI + 'Plague/Band.png', width=760), (960, 272))
    stroked(d, (960, 260), 'Нет энергии', 56, fill=(255, 240, 200), stroke=(70, 10, 8))
    bolt(img, (960, 450), 160, fill=(200, 190, 170))
    stroked(d, (960, 450), '0/5', 46)
    d.text((960, 580), 'Следующая энергия через', font=font(34, True), fill=INK, anchor='mm')
    d.text((960, 630), '42:10', font=font(56), fill=INK, anchor='mm')
    green_button(img, (690, 690, 1230, 790), '', 44)
    put(img, pic(UI + 'Shop/Play.png', height=54), (760, 736))
    stroked(d, (960, 738), '+1 за рекламу', 42, fill=(255, 255, 255), stroke=(40, 90, 20))
    bolt(img, (1150, 738), 56)
    round_button(img, (1290, 262), 40, (170, 50, 40))
    put(img, pic(UI + 'Glyphs/Hud_Cancel.png', height=40), (1290, 262))
    caption(img, ['Нет энергии: таймер до следующей. Кнопка «+1 за рекламу» -- ВОПРОС:',
                  'давать ли энергию за рекламу (пока не решено).'])
    return img


def pause():
    img = board(0.5, 4)
    hud(img)
    d = ImageDraw.Draw(img)
    box = (700, 230, 1220, 830)
    parchment(img, box)
    put(img, pic(UI + 'Plague/Band.png', width=600), (960, 252))
    stroked(d, (960, 240), 'Пауза', 56, fill=(255, 240, 200), stroke=(70, 10, 8))
    d.text((960, 380), 'Волна 7 · кристаллов: 2', font=font(34, True), fill=INK, anchor='mm')
    green_button(img, (760, 450, 1160, 550), 'Продолжить', 44)
    wood_button(img, (780, 580, 1140, 660), 'Сдаться', 36)
    d.text((960, 720), 'Сдаться -- забрать кристаллы', font=font(28, True), fill=(120, 80, 40), anchor='mm')
    d.text((960, 760), 'и закончить партию', font=font(28, True), fill=(120, 80, 40), anchor='mm')
    caption(img, ['Пауза: продолжить или сдаться (как поражение: итог, удвоение за рекламу).'])
    return img


def main():
    play().convert('RGB').save(OUT + 'TD_A_Play.png')
    defeat().convert('RGB').save(OUT + 'TD_B_Defeat.png')
    menu_entry().convert('RGB').save(OUT + 'TD_C_MenuEntry.png')
    start_window().convert('RGB').save(OUT + 'TD_D_Start.png')
    tower_tap().convert('RGB').save(OUT + 'TD_E_TowerTap.png')
    chief_wave().convert('RGB').save(OUT + 'TD_F_ChiefWave.png')
    no_energy().convert('RGB').save(OUT + 'TD_G_NoEnergy.png')
    pause().convert('RGB').save(OUT + 'TD_H_Pause.png')
    print('written to', OUT)


main()
