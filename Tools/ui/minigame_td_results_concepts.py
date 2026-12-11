"""Concepts (the user, 2026-12-11): the simplest possible end-of-run windows of the tower-defence mini-game, and how the
player gets energy back for an ad when he presses «Играть» on the «Мини-игры» banner with 0 energy.
Reuses the drawing kit of minigame_td_concept.py; draws over a real board shot (RunLogs/td_board_1.png, made by the
batchmode probe) and the modes row concept (Design/ui/MiniGamesMode_Row_A.png).

    python Tools/ui/minigame_td_results_concepts.py
writes Design/concepts/minigame-td/TD_End_<A|B|C|Record>.png and TD_Energy_<A|B>.png."""
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_td_concept.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_td_concept.py')}
exec(compile(src, 'minigame_td_concept.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})
W, H = 1920, 1080
BOARD = R + 'RunLogs/td_board_1.png'
ROW = R + 'Design/ui/MiniGamesMode_Row_A.png'
GOLD = (255, 214, 90)


def game(dim=0.5, blur=4):
    im = Image.open(BOARD).convert('RGBA').resize((W, H), Image.LANCZOS)
    if blur:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    im.alpha_composite(Image.new('RGBA', (W, H), (12, 8, 4, round(255 * dim))))
    return im


def band(img, c, width, text, size=56, gold=False):
    put(img, pic(UI + 'Plague/Band.png', width=width), c)
    stroked(ImageDraw.Draw(img), (c[0], c[1] - 12), text, size,
            fill=GOLD if gold else (255, 240, 200), stroke=(70, 40, 4) if gold else (70, 10, 8))


def ad_double(img, box, crystals):
    green_button(img, box, '', 40)
    cy = (box[1] + box[3]) // 2 - 4
    put(img, pic(UI + 'Shop/Play.png', height=50), (box[0] + 58, cy))
    stroked(ImageDraw.Draw(img), ((box[0] + box[2]) // 2 + 6, cy), f'×2 = {crystals}', 42, fill=(255, 255, 255), stroke=(40, 90, 20))
    put(img, pic(CRYSTAL, height=50), (box[2] - 56, cy))


def end_a(record=False):
    """A: a small card -- the title, the wave, the crystals, two buttons."""
    img = game()
    d = ImageDraw.Draw(img)
    box = (660, 250, 1260, 800)
    parchment(img, box)
    band(img, (960, 270), 700, 'Новый рекорд!' if record else 'Поражение', 56, record)
    d.text((960, 400), 'Волна 12', font=font(72), fill=INK, anchor='mm')
    if record:
        d.text((960, 455), 'прошлый рекорд: 9', font=font(28, True), fill=(120, 80, 40), anchor='mm')
    put(img, pic(CRYSTAL, height=84), (890, 530))
    d.text((950, 530), '+4', font=font(72), fill=INK, anchor='lm')
    ad_double(img, (720, 600, 1200, 700), 8)
    wood_button(img, (810, 715, 1110, 785), 'В меню', 34)
    caption(img, [('Б. Рекорд: та же карточка, золотая лента. ' if record else 'А. Маленькая карточка: ')
                  + 'волна, кристаллы, «×2 за рекламу», «В меню».',
                  'Ничего больше: ни вожаков, ни строк с подписями.'])
    return img


def end_b():
    """B: no window -- a ribbon over the dimmed field, two numbers, two buttons."""
    img = game(0.6, 6)
    d = ImageDraw.Draw(img)
    band(img, (960, 330), 1100, 'Поражение', 72)
    stroked(d, (960, 480), 'Волна 12', 84)
    put(img, pic(CRYSTAL, height=96), (885, 600))
    stroked(d, (950, 600), '+4', 84, anchor='lm')
    ad_double(img, (700, 690, 1220, 800), 8)
    stroked(d, (960, 850), 'В меню', 38)
    caption(img, ['В. Без окна: лента и крупные цифры прямо на поле.',
                  '«В меню» -- просто надпись под кнопкой рекламы.'])
    return img


def end_c():
    """C: one line -- the ribbon says it all, one button takes the crystals, a round one doubles them."""
    img = game()
    d = ImageDraw.Draw(img)
    box = (620, 380, 1300, 700)
    parchment(img, box)
    band(img, (960, 400), 760, 'Поражение · волна 12', 50)
    put(img, pic(CRYSTAL, height=80), (880, 520))
    d.text((935, 520), '+4', font=font(70), fill=INK, anchor='lm')
    wood_button(img, (700, 600, 1060, 676), 'Забрать', 36)
    round_button(img, (1160, 638), 52, (70, 160, 40))
    put(img, pic(UI + 'Shop/Play.png', height=44), (1160, 630))
    stroked(d, (1160, 676), '×2', 26)
    caption(img, ['Г. Самый короткий: одна лента, кристаллы, «Забрать»',
                  'и круглая кнопка «×2» за рекламу рядом.'])
    return img


def row():
    img = Image.open(ROW).convert('RGBA').resize((W, H), Image.LANCZOS)
    d = ImageDraw.Draw(img)
    # the shot's own caption (top left of the row concept) goes; the banner's line reads 0/3
    cloth = img.getpixel((900, 600))
    d.rectangle((860, 505, 1060, 545), fill=cloth)
    stroked(d, (960, 524), 'Энергия: 0/3', 30)
    return img


def caption_top(img, lines):
    d = ImageDraw.Draw(img)
    h = 40 * len(lines) + 30
    wide = max(d.textlength(t, font=font(27, True)) for t in lines)
    box = (14, 892 - h, max(700, 20 + round(wide) + 48), 892)
    bg = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(bg).rounded_rectangle(box, 18, fill=(20, 12, 6, 220))
    img.alpha_composite(bg)
    for i, t in enumerate(lines):
        d.text((box[0] + 24, box[1] + 18 + i * 40), t, font=font(27, True), fill=CREAM)


def energy_a():
    """A: the banner's own «Играть» turns into «Играть за рекламу» -- one tap: the ad, then straight into the game."""
    img = row()
    d = ImageDraw.Draw(img)
    # the energy line on the banner
    wood_pill(img, (740, 846, 1180, 900), 22)
    stroked(d, (960, 873), 'следующая через 42:10', 26)
    box = (712, 902, 1208, 1028)
    green_button(img, box, '', 40)
    put(img, pic(UI + 'Shop/Play.png', height=54), (790, 960))
    stroked(d, (985, 942), 'Играть', 46, fill=(255, 255, 255), stroke=(40, 90, 20))
    stroked(d, (985, 988), 'за рекламу', 26, fill=(255, 255, 255), stroke=(40, 90, 20))
    caption_top(img, ['А. Без окна: при 0 энергии «Играть»',
                      'становится «Играть за рекламу».',
                      'Реклама -> сразу загрузка и игра.'])
    return img


def energy_b():
    """B: a small window over the row: the timer and one big ad button; after the ad the game starts at once."""
    img = row()
    img.alpha_composite(Image.new('RGBA', img.size, (12, 8, 4, 150)))
    d = ImageDraw.Draw(img)
    box = (660, 300, 1260, 760)
    parchment(img, box)
    band(img, (960, 320), 700, 'Нет энергии', 54)
    bolt(img, (960, 460), 120, fill=(200, 190, 170))
    stroked(d, (960, 462), '0/3', 40)
    d.text((960, 565), 'следующая через 42:10', font=font(32, True), fill=INK, anchor='mm')
    box2 = (720, 615, 1200, 715)
    green_button(img, box2, '', 40)
    put(img, pic(UI + 'Shop/Play.png', height=52), (785, 661))
    stroked(d, (985, 661), 'Смотреть и играть', 36, fill=(255, 255, 255), stroke=(40, 90, 20))
    round_button(img, (1250, 312), 40, (170, 50, 40))
    put(img, pic(UI + 'Glyphs/Hud_Cancel.png', height=40), (1250, 312))
    caption_top(img, ['Б. Маленькое окно: таймер и',
                      'одна кнопка «Смотреть и играть».',
                      'После рекламы -- сразу игра.'])
    return img


for name, f in [('TD_End_A', end_a), ('TD_End_Record', lambda: end_a(True)), ('TD_End_B', end_b), ('TD_End_C', end_c),
                ('TD_Energy_A', energy_a), ('TD_Energy_B', energy_b)]:
    f().convert('RGB').save(OUT + name + '.png')
print('written to', OUT)
