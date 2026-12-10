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
    for x, path, text in ((700, HEART, f'{hearts}/10'), (920, COIN, str(coins)), (1150, CRYSTAL, str(crystals))):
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


TOWERS = [('Лучник', UI + 'Icons/Tower.png', 50), ('Пушка', UI + 'Icons/FortifiedTower.png', 80),
          ('Маг', UI + 'Icons/Tower_L3.png', 90), ('Баллиста', UI + 'Icons/PortraitBallista.png', 120)]


def wheel(img, c, coins=145):
    d = ImageDraw.Draw(img)
    ring = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(ring).ellipse((c[0] - 175, c[1] - 175, c[0] + 175, c[1] + 175), outline=(255, 240, 200, 170), width=10)
    img.alpha_composite(ring)
    for (name, path, price), (dx, dy) in zip(TOWERS, ((-175, 0), (0, -175), (175, 0), (0, 175))):
        p = (c[0] + dx, c[1] + dy)
        afford = price <= coins
        round_button(img, p, 74, (238, 222, 184) if afford else (150, 140, 120))
        ic = pic(path, height=96)
        if not afford:
            g = ic.convert('LA').convert('RGBA'); g.putalpha(ic.getchannel('A')); ic = g
        put(img, ic, (p[0], p[1] - 10))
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
    crystal_drop(img, (1020, 300))
    wheel(img, pads['pads'][5])
    caption(img, ['Концепт: оборона башнями. Тап по пустой площадке -> колесо из 4 башен с ценами',
                  '(серые -- не хватает монет). Вожак каждую 5-ю волну, из него падает кристалл.',
                  'Модели башен для пушки и мага здесь временные (взяты из игры).'])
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


def main():
    play().convert('RGB').save(OUT + 'TD_A_Play.png')
    defeat().convert('RGB').save(OUT + 'TD_B_Defeat.png')
    print('written to', OUT)


main()
