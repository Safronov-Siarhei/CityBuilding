"""Concepts (2026-12-11): with two mini-games (tower defence, ore match-3), how the «Мини-игры» banner picks one.
А «Игра дня» -- the banner plays today's game, they take turns by day; Б a small window with two game cards after
«Играть»; В two round game icons under the banner, the picked one lit, «Играть» plays it (no window).
Draws on the modes row concept (Design/ui/MiniGamesMode_Row_A.png) with the TD / match-3 kits.

    python Tools/ui/minigames_picker_concepts.py
writes Design/concepts/minigame-match3/Picker_<A|B|C>.png and Picker_All.png."""
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_td_results_concepts.py'), encoding='utf-8').read()
src = src[:src.index("for name, f in [('TD_End_A'")]
K = {'__name__': 'kit2', '__file__': os.path.join(HERE, 'minigame_td_results_concepts.py')}
exec(compile(src, 'minigame_td_results_concepts.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})


def caption_top(img, lines):
    d = ImageDraw.Draw(img)
    h = 40 * len(lines) + 30
    box = (10, 896 - h, 740, 896)
    bg = Image.new('RGBA', img.size, 0)
    ImageDraw.Draw(bg).rounded_rectangle(box, 18, fill=(20, 12, 6, 255))
    img.alpha_composite(bg)
    for i, t in enumerate(lines):
        d.text((box[0] + 24, box[1] + 18 + i * 40), t, font=font(27, True), fill=CREAM)
OUTP = R + 'Design/concepts/minigame-match3/'
TOWER = R + 'Design/concepts/minigame-td/src/icons/cannon.png'
GEM = R + 'Design/concepts/minigame-match3/pieces/M3_Crystal.png'


def base():
    img = Image.open(ROW).convert('RGBA').resize((W, H), Image.LANCZOS)
    d = ImageDraw.Draw(img)
    cloth = img.getpixel((900, 600))
    d.rectangle((860, 505, 1060, 545), fill=cloth)
    stroked(d, (960, 524), 'Энергия: 3/3', 30)
    return img, d


def game_disc(img, c, r, icon, lit):
    round_button(img, c, r, (232, 170, 50) if lit else (120, 92, 60))
    p = pic(icon, height=int(r * 1.25))
    if not lit:
        p = p.convert('LA').convert('RGBA')
        p.putalpha(p.getchannel('A').point(lambda v: v * 2 // 3))
    put(img, p, c)
    if lit:
        ImageDraw.Draw(img).ellipse((c[0] - r - 8, c[1] - r - 8, c[0] + r + 8, c[1] + r + 8), outline=(255, 236, 150), width=6)


def pick_a():
    img, d = base()
    # the motto line becomes «Сегодня: Три в ряд», a small «завтра» hint
    wood_pill(img, (700, 846, 1220, 900), 22)
    stroked(d, (960, 873), 'Сегодня: Три в ряд', 28)
    caption_top(img, ['А. «Игра дня»: знамя всегда', 'запускает игру сегодняшнего дня,',
                      'игры сменяются каждый день.'])
    return img


def pick_b():
    img, d = base()
    img.alpha_composite(Image.new('RGBA', img.size, (12, 8, 4, 150)))
    box = (560, 230, 1360, 800)
    parchment(img, box)
    band(img, (960, 250), 900, 'Мини-игры', 54)
    for i, (name, icon, rec) in enumerate([('Оборона башнями', TOWER, 'Рекорд: 12 волн'), ('Три в ряд', GEM, 'Рекорд: 8 кристаллов')]):
        x = 760 + i * 400
        d.rounded_rectangle((x - 170, 330, x + 170, 740), 26, fill=(236, 216, 170), outline=(122, 74, 36), width=5)
        put(img, pic(icon, height=170), (x, 450))
        d.text((x, 570), name, font=font(32), fill=INK, anchor='mm')
        d.text((x, 612), rec, font=font(24, True), fill=(120, 80, 40), anchor='mm')
        green_button(img, (x - 130, 645, x + 130, 725), 'Играть', 36)
    caption_top(img, ['Б. После «Играть» маленькое окно', 'с двумя играми: у каждой свой', 'рекорд и кнопка «Играть».'])
    return img


def pick_c():
    img, d = base()
    # two round game icons over the motto, the picked one lit; «Играть» plays it
    wood_pill(img, (700, 846, 1220, 904), 26)
    game_disc(img, (870, 780), 54, TOWER, False)
    game_disc(img, (1050, 780), 54, GEM, True)
    stroked(d, (960, 875), 'Три в ряд', 28)
    caption_top(img, ['В. Над «Играть» две круглые иконки', 'игр, выбранная горит, под ними её', 'имя. Окон нет, «Играть» сразу в игру.'])
    return img


imgs = []
for name, f in [('Picker_A', pick_a), ('Picker_B', pick_b), ('Picker_C', pick_c)]:
    im = f()
    im.convert('RGB').save(OUTP + name + '.png')
    imgs.append(im)
sheet = Image.new('RGB', (1920, 1080), (30, 22, 14))
for i, a in enumerate(imgs):
    sheet.paste(a.convert('RGB').resize((960, 540)), ((i % 2) * 960 if i < 2 else 480, (i // 2) * 540))
sheet.save(OUTP + 'Picker_All.png')
print('written', OUTP)
