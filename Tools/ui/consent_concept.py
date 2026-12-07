"""The consent window v2, CONCEPT 2026-12-07 (the user picked variant B: one window, two switches -- «Статистика игры»
and «Персональная реклама» -- buttons «Принять всё» / «Сохранить выбор»; crash reports always on, said in the text).
Drawn in the look of the current SimpleDialog (colours sampled from RunLogs/ui/consent_first.png).

    python Tools/ui/consent_concept.py  ->  Design/ui/Consent_v2_first.png, Consent_v2_settings.png
"""
import os

from PIL import Image, ImageDraw, ImageFont

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
F = R + 'Assets/_Project/Resources/Fonts/'
OUT = R + 'Design/ui/'
W, H = 1920, 1080

BG = (42, 57, 39)
PANEL = (232, 200, 132)
CARD = (219, 184, 114)
EDGE = (88, 45, 15)
TITLE = (122, 73, 34)
INK = (58, 38, 20)
SOFT = (104, 78, 46)
BTN = (214, 148, 39)
BTN_GOLD = (246, 190, 58)
BTN_SMALL = (175, 115, 26)
BTN_EDGE = (59, 34, 22)
ON = (92, 148, 58)
OFF = (150, 124, 86)

TEXTS = {
    'title': 'Ваши данные',
    'intro': 'Выберите, что разрешить игре. Изменить выбор можно в любой момент: Настройки → Помощь → Конфиденциальность.',
    'stats': 'Статистика игры',
    'stats_body': 'Как вы играете: какие кнопки нажимаете, сколько длится игра, где она тормозит. Без имени и контактов. '
                  'Собирает Google Firebase; нам это помогает делать игру лучше.',
    'ads': 'Персональная реклама',
    'ads_body': 'Реклама в игре -- только за награду, когда вы сами нажмёте кнопку. С разрешением Unity Ads подбирает её '
                'по интересам по рекламному идентификатору телефона. Без него реклама тоже будет, но обычная.',
    'crash': 'Отчёты о вылетах (Firebase Crashlytics) отправляются всегда: без них мы не узнаем, что игра сломалась.',
    'privacy': 'Политика конфиденциальности',
    'save': 'Сохранить выбор',
    'all': 'Принять всё',
    'on': 'Вкл',
    'off': 'Выкл',
}


def font(size, name='Rubik-Bold.ttf'):
    return ImageFont.truetype(F + name, size)


def wrap(d, text, f, width):
    lines, line = [], ''
    for word in text.replace('--', '—').split(' '):
        test = (line + ' ' + word).strip()
        if d.textlength(test, font=f) <= width:
            line = test
        else:
            lines.append(line)
            line = word
    if line:
        lines.append(line)
    return lines


def text_block(d, xy, text, f, width, fill, gap=8):
    x, y = xy
    arrow = ImageFont.truetype('seguisym.ttf', f.size)   # Rubik has no →; the game takes it from a fallback
    for line in wrap(d, text, f, width):
        cx = x
        for i, part in enumerate(line.split('→')):
            if i:
                d.text((cx, y), '→', font=arrow, fill=fill)
                cx += d.textlength('→', font=arrow)
            d.text((cx, y), part, font=f, fill=fill)
            cx += d.textlength(part, font=f)
        y += f.size + gap
    return y


def button(d, box, label, fill, size=36, edge=BTN_EDGE):
    x0, y0, x1, y1 = box
    d.rounded_rectangle((x0, y0 + 6, x1, y1 + 6), 18, fill=edge)
    d.rounded_rectangle(box, 18, fill=fill, outline=edge, width=4)
    f = font(size)
    d.text(((x0 + x1) / 2, (y0 + y1) / 2), label, font=f, fill=(60, 36, 18), anchor='mm')


def switch(d, x, y, on):
    w, h = 150, 62
    d.rounded_rectangle((x, y, x + w, y + h), h // 2, fill=ON if on else OFF, outline=EDGE, width=4)
    kx = x + w - h // 2 - 2 if on else x + h // 2 + 2
    d.ellipse((kx - 25, y + 6, kx + 25, y + h - 6), fill=(250, 236, 200), outline=EDGE, width=3)
    tx = x + 44 if on else x + w - 44
    d.text((tx, y + h / 2), TEXTS['on'] if on else TEXTS['off'], font=font(22), fill=(250, 240, 214), anchor='mm')


def card(d, top, title, body, on):
    x0, x1 = 360, 1560
    f_body = font(26, 'Rubik-Medium.ttf')
    lines = wrap(d, body, f_body, x1 - x0 - 260)
    h = 30 + 44 + len(lines) * 34 + 26
    d.rounded_rectangle((x0, top, x1, top + h), 20, fill=CARD, outline=(176, 132, 70), width=3)
    d.text((x0 + 32, top + 24), title, font=font(36, 'Rubik-ExtraBold.ttf'), fill=TITLE)
    text_block(d, (x0 + 32, top + 76), body, f_body, x1 - x0 - 260, INK)
    switch(d, x1 - 190, top + h / 2 - 31, on)
    return top + h


def screen(stats_on, ads_on, from_settings, caption, name):
    img = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(img)
    px0, py0, px1, py1 = 320, 60, 1600, 940
    d.rounded_rectangle((px0, py0 + 8, px1, py1 + 8), 26, fill=(28, 36, 26))
    d.rounded_rectangle((px0, py0, px1, py1), 26, fill=PANEL, outline=EDGE, width=6)
    d.text((W / 2, py0 + 58), TEXTS['title'], font=font(48, 'Rubik-ExtraBold.ttf'), fill=TITLE, anchor='mm')
    if from_settings:
        cx, cy = px1 - 8, py0 + 8
        d.ellipse((cx - 38, cy - 38, cx + 38, cy + 38), fill=BTN, outline=BTN_EDGE, width=4)
        d.text((cx, cy - 2), '✕', font=ImageFont.truetype('seguisym.ttf', 40), fill=(60, 36, 18), anchor='mm')
    y = text_block(d, (380, py0 + 104), TEXTS['intro'], font(27, 'Rubik-Medium.ttf'), 1160, INK) + 16
    y = card(d, y, TEXTS['stats'], TEXTS['stats_body'], stats_on) + 18
    y = card(d, y, TEXTS['ads'], TEXTS['ads_body'], ads_on) + 20
    y = text_block(d, (380, y), TEXTS['crash'], font(24, 'Rubik-Medium.ttf'), 1160, SOFT) + 18
    button(d, (W / 2 - 250, y, W / 2 + 250, y + 52), TEXTS['privacy'], BTN_SMALL, 24)
    by = py1 - 110
    button(d, (W / 2 - 470, by, W / 2 - 30, by + 82), TEXTS['save'], BTN)
    button(d, (W / 2 + 30, by, W / 2 + 470, by + 82), TEXTS['all'], BTN_GOLD)
    # the caption strip
    d.rectangle((0, H - 112, W, H), fill=(20, 26, 18))
    for i, line in enumerate(caption):
        text_block(d, (40, H - 100 + i * 34), line.replace('✕', 'крестик'), font(26, 'Rubik-Medium.ttf'), 1900, (236, 226, 196))
    img.save(OUT + name)
    print(OUT + name)


screen(False, False, False,
       ['Первый вход (только ЕС, Великобритания, Швейцария...). Оба переключателя ВЫКЛЮЧЕНЫ: по правилам ЕС заранее',
        'включать нельзя. «Принять всё» -- оба вкл; «Сохранить выбор» -- как выставлено. Закрыть без ответа нельзя.',
        'Вне Европы окно само не появляется: оба разрешения включены, игрок может выключить их в настройках.'],
       'Consent_v2_first.png')
screen(True, False, True,
       ['Из настроек: Настройки → Помощь → «Конфиденциальность» (было «Настройки рекламы»). Переключатели показывают',
        'текущий выбор (здесь: статистика вкл, персональная реклама выкл); ✕ закрывает без изменений.',
        'Работает и вне Европы: выключенная статистика выключает сбор на этом телефоне.'],
       'Consent_v2_settings.png')
