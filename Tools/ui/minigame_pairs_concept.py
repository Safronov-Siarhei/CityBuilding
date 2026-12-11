"""Concept for mini-game 4, memory pairs «Найди пару» with sandbox buildings (the user, 2026-12-11): rounds that grow
(3x4, 4x4, 4x5, 5x6...), a cleared round = +1 crystal and +1 heart (cap 5); 5 hearts, a heart lost only for a forgetful
miss; every card face up for 2-3 s at each round start. Cards: a building's level icon on a colour by kind, a parchment
back with a crest. Reuses the drawing kit of minigame_td_concept.py.

    python Tools/ui/minigame_pairs_concept.py
writes Design/concepts/minigame-pairs/Pairs_A_Play.png, Pairs_B_Peek.png, Pairs_All.png."""
import os
import random

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, 'minigame_td_concept.py'), encoding='utf-8').read().replace('\nmain()\n', '\n')
K = {'__name__': 'kit', '__file__': os.path.join(HERE, 'minigame_td_concept.py')}
exec(compile(src, 'minigame_td_concept.py', 'exec'), K)
globals().update({k: v for k, v in K.items() if not k.startswith('__')})
W, H = 1920, 1080
OUT = R + 'Design/concepts/minigame-pairs/'
os.makedirs(OUT, exist_ok=True)
SKIN = R + 'Assets/_Project/Resources/HudSkins/Classic/'
ICONS = UI + 'Icons/'
rnd = random.Random(11)
# building -> kind colour (homes red, food green, crafts ochre, army steel, faith/culture purple, storage brown)
KINDS = {
    'Cottage': (200, 84, 62), 'Manor': (200, 84, 62), 'Farm': (104, 168, 70), 'Windmill': (104, 168, 70),
    'Baker': (104, 168, 70), 'Sawmill': (214, 160, 60), 'Smelter': (214, 160, 60), 'Quarry': (214, 160, 60),
    'Barracks': (86, 124, 178), 'Tower': (86, 124, 178), 'Church': (146, 96, 196), 'Tavern': (146, 96, 196),
    'Warehouse': (150, 104, 66), 'Lighthouse': (60, 160, 170), 'Castle': (86, 124, 178),
}
NAMES = list(KINDS)


def table():
    """A town planner's oak table, a big map scroll on it, warm light from above."""
    img = Image.new('RGBA', (W, H), (96, 60, 34, 255))
    d = ImageDraw.Draw(img)
    for y in range(0, H, 90):
        c = rnd.randint(-10, 10)
        d.rectangle((0, y, W, y + 86), fill=(104 + c, 66 + c, 36 + c, 255))
        d.line((0, y + 87, W, y + 87), fill=(60, 36, 18, 255), width=4)
        for _ in range(10):
            gx = rnd.randint(0, W)
            d.line((gx, y + rnd.randint(10, 76), gx + rnd.randint(80, 260), y + rnd.randint(10, 76)), fill=(88 + c, 54 + c, 28 + c, 255), width=2)
    img = img.filter(ImageFilter.GaussianBlur(1.2))
    # map scroll under the board
    m = Image.new('RGBA', (W, H), 0)
    md = ImageDraw.Draw(m)
    md.rounded_rectangle((430, 120, 1490, 1020), 30, fill=(226, 204, 160, 255))
    for _ in range(14):
        x, y = rnd.randint(470, 1450), rnd.randint(160, 980)
        md.ellipse((x - 60, y - 30, x + 60, y + 30), outline=(170, 140, 100, 255), width=3)
    md.line((470, 700, 800, 560, 1100, 640, 1450, 420), fill=(150, 176, 190, 255), width=10)
    img.alpha_composite(m.filter(ImageFilter.GaussianBlur(1)))
    d = ImageDraw.Draw(img)
    for x in (430, 1490):
        d.rounded_rectangle((x - 26, 100, x + 26, 1040), 26, fill=(176, 140, 92, 255), outline=(90, 60, 30, 255), width=4)
    # light pool + vignette
    vig = Image.new('RGBA', (W, H), (0, 0, 0, 150))
    ImageDraw.Draw(vig).ellipse((260, -120, 1660, 1200), fill=(0, 0, 0, 0))
    img.alpha_composite(vig.filter(ImageFilter.GaussianBlur(120)))
    return img


def skin(name, size):
    return Image.open(SKIN + name + '.png').convert('RGBA').resize(size, Image.LANCZOS)


def card_face(name, w, h):
    c = Image.new('RGBA', (w, h), 0)
    d = ImageDraw.Draw(c)
    col = KINDS[name]
    d.rounded_rectangle((0, 0, w - 1, h - 1), 18, fill=(250, 238, 210, 255), outline=(70, 42, 20, 255), width=5)
    inner = (10, 10, w - 11, h - 11)
    d.rounded_rectangle(inner, 12, fill=col + (255,))
    # soft light in the middle
    glow = Image.new('RGBA', (w, h), 0)
    ImageDraw.Draw(glow).ellipse((w * 0.1, h * 0.12, w * 0.9, h * 0.8), fill=(255, 255, 255, 90))
    c.alpha_composite(glow.filter(ImageFilter.GaussianBlur(18)))
    ic = Image.open(ICONS + name + '.png').convert('RGBA')
    s = int(min(w, h) * 0.86)
    ic = ic.resize((s, s), Image.LANCZOS)
    c.alpha_composite(ic, ((w - s) // 2, (h - s) // 2))
    return c


def card_back(w, h):
    c = Image.new('RGBA', (w, h), 0)
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((0, 0, w - 1, h - 1), 18, fill=(236, 214, 168, 255), outline=(70, 42, 20, 255), width=5)
    d.rounded_rectangle((12, 12, w - 13, h - 13), 12, outline=(176, 130, 60, 255), width=4)
    # crest: a shield with a tower
    cx, cy = w // 2, h // 2
    sw, sh = w * 0.42, h * 0.46
    d.polygon([(cx - sw / 2, cy - sh / 2), (cx + sw / 2, cy - sh / 2), (cx + sw / 2, cy), (cx, cy + sh / 2), (cx - sw / 2, cy)],
              fill=(150, 40, 40, 255), outline=(214, 170, 70, 255), width=5)
    tw = sw * 0.36
    d.rectangle((cx - tw / 2, cy - sh * 0.2, cx + tw / 2, cy + sh * 0.18), fill=(240, 214, 140, 255))
    for i in range(3):
        bx = cx - tw / 2 + i * tw / 2.5
        d.rectangle((bx, cy - sh * 0.3, bx + tw / 5, cy - sh * 0.2), fill=(240, 214, 140, 255))
    return c


def place(img, card, c, scale=1.0, glow=None, alpha=255, squeeze=1.0):
    w, h = card.size
    if squeeze != 1.0:
        card = card.resize((max(2, int(w * squeeze)), h), Image.LANCZOS)
        w = card.size[0]
    sh = Image.new('RGBA', (W, H), 0)
    ImageDraw.Draw(sh).rounded_rectangle((c[0] - w / 2 + 6, c[1] - h / 2 + 10, c[0] + w / 2 + 6, c[1] + h / 2 + 10), 18, fill=(0, 0, 0, 120))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(8)))
    if glow:
        g = Image.new('RGBA', (W, H), 0)
        ImageDraw.Draw(g).rounded_rectangle((c[0] - w / 2 - 16, c[1] - h / 2 - 16, c[0] + w / 2 + 16, c[1] + h / 2 + 16), 28, fill=glow)
        img.alpha_composite(g.filter(ImageFilter.GaussianBlur(14)))
    if alpha < 255:
        a = card.getchannel('A').point(lambda v: v * alpha // 255)
        card = card.copy()
        card.putalpha(a)
    img.alpha_composite(card, (int(c[0] - w / 2), int(c[1] - h / 2)))


def hud(img, hearts=4, crystals=1, rnd_no=2):
    d = ImageDraw.Draw(img)
    menu = skin('round_main', (96, 96))
    put(img, menu, (70, 70))
    put(img, pic(UI + 'Glyphs/Hud_Menu.png', height=50), (70, 72))
    chip = skin('chip', (190, 66))
    put(img, chip, (W // 2, 62))
    put(img, pic(CRYSTAL, height=48), (W // 2 - 44, 62))
    d.text((W // 2 + 4, 64), str(crystals), font=font(38), fill=(60, 36, 16), anchor='lm')
    stroked(d, (W // 2, 132), f'Раунд {rnd_no}', 40)
    hp = pic(HEART, height=54)
    red = Image.new('RGBA', hp.size, (226, 58, 48, 255))
    red.putalpha(hp.getchannel('A'))
    hp = red
    for i in range(5):
        h = hp if i < hearts else grey(hp)
        put(img, h, (W - 330 + i * 64, 66))


def grey(p):
    g = p.convert('LA').convert('RGBA')
    g.putalpha(p.getchannel('A').point(lambda v: v * 160 // 255))
    return g


def layout(cols, rows, cw, ch, gap, top=190):
    x0 = (W - cols * cw - (cols - 1) * gap) / 2 + cw / 2
    return [(x0 + c * (cw + gap), top + ch / 2 + r * (ch + gap)) for r in range(rows) for c in range(cols)]


def play():
    img = table()
    cols, rows, cw, ch, gap = 4, 4, 164, 184, 22
    pos = layout(cols, rows, cw, ch, gap)
    deal = NAMES[:8] * 2
    rnd.shuffle(deal)
    back = card_back(cw, ch)
    found = {deal[0]}                       # one pair already found: faded, glowing gold edge
    open_now = [5]                          # one card just opened
    i_found = [i for i, n in enumerate(deal) if n in found]
    twin = [i for i, n in enumerate(deal) if n == deal[5] and i != 5][0]
    for i, c in enumerate(pos):
        if i in i_found:
            place(img, card_face(deal[i], cw, ch), c, alpha=150)
        elif i in open_now:
            place(img, card_face(deal[i], cw, ch), c, glow=(255, 236, 150, 170))
        elif i == twin:
            place(img, card_face(deal[i], cw, ch), c, squeeze=0.35)      # flipping over right now
        else:
            place(img, back, c)
    d = ImageDraw.Draw(img)
    # matched pair: a little check over the faded pair
    for i in i_found:
        x, y = pos[i]
        d.ellipse((x + cw / 2 - 46, y - ch / 2 - 10, x + cw / 2 + 4, y - ch / 2 + 40), fill=(90, 170, 60, 255), outline=(40, 70, 20, 255), width=4)
        d.line((x + cw / 2 - 32, y - ch / 2 + 15, x + cw / 2 - 22, y - ch / 2 + 26, x + cw / 2 - 6, y - ch / 2 + 2), fill=(255, 255, 255, 255), width=6)
    hud(img)
    # a heart just lost flies up
    stroked(d, (W - 74, 130), '−1', 40, fill=(255, 120, 100))
    return img


def peek():
    img = table()
    cols, rows, cw, ch, gap = 4, 4, 164, 184, 22
    pos = layout(cols, rows, cw, ch, gap)
    deal = NAMES[:8] * 2
    rnd.shuffle(deal)
    back = card_back(cw, ch)
    for i, c in enumerate(pos):
        if i >= 13:                                           # the wave flipping them down starts at the end
            place(img, back, c) if i > 13 else place(img, card_face(deal[i], cw, ch), c, squeeze=0.3)
        else:
            place(img, card_face(deal[i], cw, ch), c)
    hud(img, hearts=5, crystals=1)
    d = ImageDraw.Draw(img)
    # the peek countdown: a thin bar under the round label
    bx0, bx1, by = W // 2 - 160, W // 2 + 160, 172
    d.rounded_rectangle((bx0, by - 9, bx1, by + 9), 9, fill=(40, 24, 12, 255))
    d.rounded_rectangle((bx0 + 4, by - 5, bx0 + 4 + (bx1 - bx0 - 8) * 0.25, by + 5), 5, fill=(255, 214, 90, 255))
    return img


def main():
    a, b = play(), peek()
    a.convert('RGB').save(OUT + 'Pairs_A_Play.png')
    b.convert('RGB').save(OUT + 'Pairs_B_Peek.png')
    s = Image.new('RGB', (1920, 540))
    s.paste(b.convert('RGB').resize((960, 540)), (0, 0))
    s.paste(a.convert('RGB').resize((960, 540)), (960, 0))
    ImageDraw.Draw(s).rectangle((958, 0, 961, 540), fill=(20, 12, 6))
    s.save(OUT + 'Pairs_All.png')


main()
