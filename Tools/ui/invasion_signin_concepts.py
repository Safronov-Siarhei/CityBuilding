"""«Войдите в аккаунт» banner in front of the Invasion, CONCEPTS 2026-11-28 (the user: «полноценный игровой баннер как у
нас уже есть в песочнице, чтобы игроку хотелось войти через гугл»; buttons «Войти» / «Позже» -- «Позже» back to the
choice of mode). Built like the dev-gift / fire / plague banners: wood window, a bright field, figures cut by the frame,
a ribbon on the top edge, a parchment in the middle, a green button. Three takes:

  A «Доска славы»    -- the hall's medallion with its rays on a purple field, the King beside it; perks list.
  B «Пьедестал»      -- the rating's podium with crystals heaped on it, an empty «?» on the first place.
  C «Зов короля»     -- the King and the Queen, a field of trophies/swords/crystals, the King's own words.

    python Tools/ui/invasion_signin_concepts.py  ->  Design/ui/InvasionSignIn_A.png, _B.png, _C.png
"""
import json
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
F = R + 'Assets/_Project/Resources/Fonts/'
ICONS = R + 'Assets/_Project/UI/Icons/'
GLYPHS = R + 'Assets/_Project/UI/Glyphs/'
ART = R + 'Assets/_Project/UI/MenuArt/'
OUT = R + 'Design/ui/'
W, H = 1920, 1080
X0, Y0, X1, Y1 = 60, 230, 1860, 1050
IX0, IY0, IX1, IY1 = X0 + 34, Y0 + 34, X1 - 34, Y1 - 34
FLOOR = IY1 + 70
INK = (60, 52, 24)


def layer():
    return Image.new('RGBA', (W, H), 0)


def font(size, name='Rubik-ExtraBold.ttf'):
    return ImageFont.truetype(F + name, size)


def piece(path, h=None, w=None):
    a = Image.open(path).convert('RGBA')
    a = a.crop(a.getbbox())
    if h:
        a = a.resize((round(a.width * h / a.height), h), Image.LANCZOS)
    elif w:
        a = a.resize((w, round(a.height * w / a.width)), Image.LANCZOS)
    return a


def tinted(a, colour):
    """A white glyph coloured."""
    c = Image.new('RGBA', a.size, colour + (255,))
    c.putalpha(a.split()[3])
    return c


# ---------------------------------------------------------------- the fields
def field(w, h, top, bottom, icons, seed, ray_alpha=40, cy=0.38):
    img = Image.new('RGBA', (w, h), 0)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / h
        d.line((0, y, w, y), fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    rays = Image.new('RGBA', (w, h), 0)
    rd = ImageDraw.Draw(rays)
    cx, cyy = w / 2, h * cy
    for i in range(18):
        a = math.pi * 2 * i / 18
        rd.polygon([(cx, cyy), (cx + math.cos(a - 0.07) * w, cyy + math.sin(a - 0.07) * w),
                    (cx + math.cos(a + 0.07) * w, cyy + math.sin(a + 0.07) * w)], fill=(255, 240, 200, ray_alpha))
    img = Image.alpha_composite(img, rays.filter(ImageFilter.GaussianBlur(10)))
    rnd = random.Random(seed)
    for count, lo, hi, blur, fade in ((40, 56, 90, 3.0, 0.4), (22, 100, 150, 1.2, 0.7), (10, 160, 220, 0.0, 1.0)):
        lay = Image.new('RGBA', (w, h), 0)
        for _ in range(count):
            ic = rnd.choice(icons)
            k = rnd.randint(lo, hi) / max(ic.size)
            im = ic.resize((max(1, round(ic.width * k)), max(1, round(ic.height * k))), Image.LANCZOS)
            im = im.rotate(rnd.uniform(-28, 28), Image.BICUBIC, expand=True)
            if fade < 1:
                al = im.split()[3].point(lambda v, f=fade: round(v * f))
                im = Image.blend(im, Image.new('RGBA', im.size, bottom + (255,)), 1 - fade)
                im.putalpha(al)
            lay.alpha_composite(im, (rnd.randint(-60, w - 40), rnd.randint(-60, h - 40)))
        if blur:
            lay = lay.filter(ImageFilter.GaussianBlur(blur))
        img = Image.alpha_composite(img, lay)
    d = ImageDraw.Draw(img)
    for _ in range(70):
        x, y, r = rnd.randrange(w), rnd.randrange(h), rnd.randint(3, 8)
        d.polygon([(x, y - r * 2), (x + r * 0.4, y), (x, y + r * 2), (x - r * 0.4, y)], fill=(255, 250, 220, 210))
        d.polygon([(x - r * 2, y), (x, y + r * 0.4), (x + r * 2, y), (x, y - r * 0.4)], fill=(255, 250, 220, 210))
    v = Image.new('L', (w, h), 0)
    ImageDraw.Draw(v).ellipse((-w * 0.1, -h * 0.2, w * 1.1, h * 1.2), fill=255)
    v = v.filter(ImageFilter.GaussianBlur(120))
    return Image.composite(img, Image.alpha_composite(img, Image.new('RGBA', (w, h), (30, 10, 30, 150))), v)


def window(fld):
    win = layer()
    sh = layer()
    ImageDraw.Draw(sh).rounded_rectangle((X0 + 8, Y0 + 24, X1 + 8, Y1 + 24), 60, fill=(0, 0, 0, 170))
    win = Image.alpha_composite(win, sh.filter(ImageFilter.GaussianBlur(22)))
    d = ImageDraw.Draw(win)
    d.rounded_rectangle((X0, Y0, X1, Y1), 60, fill=(92, 54, 26), outline=(44, 24, 8), width=7)
    d.rounded_rectangle((X0 + 14, Y0 + 14, X1 - 14, Y1 - 14), 50, fill=(126, 77, 37))
    for y in range(Y0 + 30, Y1 - 20, 26):
        d.line((X0 + 26, y, X1 - 26, y + 3), fill=(113, 68, 32), width=2)
    mask = Image.new('L', fld.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, fld.width - 1, fld.height - 1), 36, fill=255)
    win.paste(fld, (IX0, IY0), mask)
    ImageDraw.Draw(win).rounded_rectangle((IX0, IY0, IX1, IY1), 36, outline=(60, 34, 12), width=5)
    return win


def parchment(img, box):
    pw0, pt, pw1, pb = box
    parch = layer()
    ImageDraw.Draw(parch).rounded_rectangle(box, 40, fill=(247, 232, 196, 255))
    pm = Image.new('L', (W, H), 0)
    ImageDraw.Draw(pm).rounded_rectangle((pw0 + 40, pt + 40, pw1 - 40, pb - 40), 24, fill=255)
    pm = pm.filter(ImageFilter.GaussianBlur(40))
    edge = Image.new('RGBA', (W, H), (222, 190, 132, 255))
    parch = Image.composite(parch, Image.composite(edge, parch, parch.split()[3]), pm)
    img = Image.alpha_composite(img, parch)
    ImageDraw.Draw(img).rounded_rectangle(box, 40, outline=(150, 96, 52), width=4)
    return img


def clip_to_field(lay):
    clip = Image.new('L', (W, H), 0)
    ImageDraw.Draw(clip).rounded_rectangle((IX0, IY0, IX1, IY1), 36, fill=255)
    lay.putalpha(ImageChops.multiply(lay.split()[3], clip))
    return lay


def figure(img, name, body, x, glow=(255, 226, 140, 110)):
    a = piece(ART + 'Peek_%s.png' % name, h=body)
    g = layer()
    ImageDraw.Draw(g).ellipse((x - body * 0.42, FLOOR - body * 0.95, x + body * 0.42, FLOOR - body * 0.05), fill=glow)
    img = Image.alpha_composite(img, g.filter(ImageFilter.GaussianBlur(60)))
    lay = layer()
    lay.alpha_composite(a, (round(x - a.width / 2), round(FLOOR - a.height)))
    return Image.alpha_composite(img, clip_to_field(lay))


def ribbon(img, text, rib, size=72):
    RIB, RIB_D, RIB_L, RIB_O, RIB_T = rib
    rx0, rx1, ry0, ry1 = 455, 1465, Y0 - 82, IY0 + 66
    my = (ry0 + ry1) / 2 + 42
    band = layer()
    db = ImageDraw.Draw(band)
    for side, bx in ((-1, rx0), (1, rx1)):
        db.polygon([(bx + side * 130, ry0 + 42), (bx - side * 50, ry0 + 42), (bx - side * 50, ry1 + 42),
                    (bx + side * 130, ry1 + 42), (bx + side * 70, my)], fill=RIB_T, outline=RIB_O)
        db.polygon([(bx, ry1 - 3), (bx - side * 50, ry1 - 3), (bx - side * 50, ry1 + 42)], fill=RIB_D, outline=RIB_O)
    db.rounded_rectangle((rx0, ry0, rx1, ry1), 24, fill=RIB, outline=RIB_O, width=6, corners=(True, True, False, False))
    db.line((rx0 + 26, ry0 + 18, rx1 - 26, ry0 + 18), fill=RIB_L, width=5)
    img = Image.alpha_composite(img, band)
    if text is None:
        return img
    ImageDraw.Draw(img).text((W / 2, (ry0 + ry1) / 2 + 6), text, font=font(size), fill=(255, 246, 214), anchor='mm',
                             stroke_width=5, stroke_fill=RIB_O)
    return img


GOLD_RIB = ((212, 150, 36), (128, 80, 14), (250, 214, 110), (92, 52, 8), (178, 120, 26))
PURPLE_RIB = ((128, 56, 170), (70, 24, 100), (190, 130, 230), (44, 12, 64), (100, 40, 140))
RED_RIB = ((190, 52, 40), (110, 24, 16), (240, 120, 90), (70, 14, 8), (150, 36, 26))


def button(img, cx, cy, wdt, text, kind):
    """text None: the button alone (the game writes its label)."""
    if kind == 'green':
        colour, light, out, tc = (70, 170, 44), (118, 214, 72), (28, 84, 18), (255, 255, 255)
    else:
        colour, light, out, tc = (236, 218, 176), (250, 240, 214), (130, 92, 50), (90, 60, 30)
    x0, y0, x1, y1 = cx - wdt / 2, cy - 54, cx + wdt / 2, cy + 54
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((x0, y0 + 11, x1, y1 + 11), 40, fill=out)
    d.rounded_rectangle((x0, y0, x1, y1), 40, fill=colour, outline=out, width=7)
    d.rounded_rectangle((x0 + 11, y0 + 10, x1 - 11, (y0 + y1) / 2), 30, fill=light)
    if text is not None:
        d.text((cx, cy + 2), text, font=font(46), fill=tc, anchor='mm', stroke_width=4 if kind == 'green' else 0,
               stroke_fill=out)


def buttons(img, cx, cy):
    button(img, cx - 175, cy, 320, 'Войти', 'green')
    button(img, cx + 175, cy, 300, 'Позже', 'plain')


def perk_rows(img, x, y, rows, icon_h=58, gap=78, size=33):
    d = ImageDraw.Draw(img)
    for i, (ic, text) in enumerate(rows):
        yy = y + i * gap
        d.ellipse((x - 40, yy - 40, x + 40, yy + 40), fill=(232, 212, 166), outline=(176, 140, 80), width=3)
        img.alpha_composite(ic, (round(x - ic.width / 2), round(yy - ic.height / 2)))
        d = ImageDraw.Draw(img)
        d.text((x + 64, yy), text, font=font(size, 'Rubik-Bold.ttf'), fill=INK, anchor='lm')
    return img


def backdrop():
    img = Image.open(R + 'Design/ui/MainMenu_VillageShot.jpg').convert('RGBA').resize((W, H), Image.LANCZOS)
    return Image.alpha_composite(img.filter(ImageFilter.GaussianBlur(6)), Image.new('RGBA', (W, H), (18, 8, 4, 200)))


def caption(img, text):
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, W, 64), fill=(20, 12, 6, 235))
    d.text((24, 32), text, font=font(30, 'Rubik-Bold.ttf'), fill=(255, 230, 170), anchor='lm')
    return img


TROPHY = tinted(piece(GLYPHS + 'Hud_Trophy.png', h=50), (200, 140, 30))
CRYSTAL = piece(ICONS + 'Res_UpgradeCrystal.png', h=54)
CLOUD = tinted(piece(GLYPHS + 'Hud_Save.png', h=46), (70, 120, 190))
SWORDS = tinted(piece(GLYPHS + 'Swords.png', h=50), (150, 60, 40))
STAR = tinted(piece(GLYPHS + 'Star.png', h=50), (230, 170, 30))


def medal(img, cx, cy, size):
    rays = piece(ART + 'InvHall_MedalRays.png', h=round(size * 2.1))
    glow = layer()
    ImageDraw.Draw(glow).ellipse((cx - size, cy - size, cx + size, cy + size), fill=(255, 220, 120, 150))
    img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(50)))
    img.alpha_composite(rays, (round(cx - rays.width / 2), round(cy - rays.height / 2)))
    m = piece(ART + 'InvHall_Medal.png', h=size)
    img.alpha_composite(m, (round(cx - m.width / 2), round(cy - m.height / 2)))
    return img


# ================================================================ A «Доска славы» (APPROVED 2026-11-28, with «Войти» centred
# and an underlined «Позже» under it) -- also writes the game's pieces + layout.json (SetupProject.BuildInvasionSignInBanner)
GAME = R + 'Assets/_Project/UI/InvasionSignIn/'
A_PARCH = (640, IY0 + 60, 1280, IY1 - 40)
A_PERK_X, A_PERK_Y, A_PERK_GAP = 720, 520, 78
A_BTN = (W / 2, 820, 440)        # centre x, centre y, width
A_LATER_Y = 922


def concept_a():
    icons = [piece(GLYPHS + 'Hud_Trophy.png', h=200), piece(ICONS + 'Res_UpgradeCrystal.png', h=200),
             piece(GLYPHS + 'Star.png', h=200)]
    icons = [tinted(icons[0], (255, 200, 80)), icons[1], tinted(icons[2], (255, 220, 120))]
    # the game's layers: Window (frame, field, King, medallion), Parchment (+ the perks' round icons), Band, SignInButton
    win = window(field(IX1 - IX0, IY1 - IY0, (120, 60, 170), (52, 18, 80), icons, 5))
    win = figure(win, 'King', 700, 330)
    win = medal(win, 1570, 560, 330)
    parch = parchment(layer(), A_PARCH)
    parch = perk_rows(parch, A_PERK_X, A_PERK_Y, [(TROPHY, ''), (CRYSTAL, ''), (CLOUD, '')], gap=A_PERK_GAP)
    band = ribbon(layer(), None, PURPLE_RIB)
    btn = layer()
    button(btn, A_BTN[0], A_BTN[1], A_BTN[2], None, 'green')
    rx0, rx1, ry0, ry1 = 455, 1465, Y0 - 82, IY0 + 66
    texts = {'Title': (rx0 + 40, ry0 + 24, rx1 - 40, ry1 - 10), 'Body': (A_PARCH[0] + 40, 350, A_PARCH[2] - 40, 450)}
    for i in range(3):
        y = A_PERK_Y + i * A_PERK_GAP
        texts['Perk%d' % i] = (A_PERK_X + 60, y - 32, A_PARCH[2] - 34, y + 32)
    bx, by, bw = A_BTN
    texts['SignInLabel'] = (bx - bw / 2 + 24, by - 46, bx + bw / 2 - 24, by + 50)
    texts['Later'] = (W / 2 - 200, A_LATER_Y - 36, W / 2 + 200, A_LATER_Y + 36)
    os.makedirs(GAME, exist_ok=True)
    layout = {'reference': [W, H], 'frame': [X0, Y0, X1, Y1], 'pieces': [], 'texts': []}
    for name, lay in (('Window', win), ('Parchment', parch), ('Band', band), ('SignInButton', btn)):
        bb = lay.getbbox()
        lay.crop(bb).save(GAME + name + '.png', optimize=True)
        layout['pieces'].append({'name': name, 'rect': list(bb)})
    for name, rect in texts.items():
        layout['texts'].append({'name': name, 'rect': [round(v) for v in rect]})
    with open(GAME + 'layout.json', 'w', encoding='utf-8') as f:
        json.dump(layout, f, indent=1)

    # the mock-up: the same layers + the sheet's words
    img = backdrop()
    for lay in (win, parch, band, btn):
        img = Image.alpha_composite(img, lay)
    d = ImageDraw.Draw(img)
    d.text((W / 2, (ry0 + ry1) / 2 + 6), 'Доска славы', font=font(72), fill=(255, 246, 214), anchor='mm', stroke_width=5,
           stroke_fill=PURPLE_RIB[3])
    d.multiline_text((W / 2, 400), 'Войди через Google Play' + chr(10) + 'и сражайся за место в рейтинге!',
                     font=font(36, 'Rubik-Medium.ttf'), fill=INK, anchor='mm', align='center', spacing=12)
    for i, t in enumerate(('Рейтинг дня и недели', 'Награды за лучшие места', 'Прогресс сохранится')):
        d.text((A_PERK_X + 64, A_PERK_Y + i * A_PERK_GAP), t, font=font(33, 'Rubik-Bold.ttf'), fill=INK, anchor='lm')
    d.text((bx, by + 2), 'Войти', font=font(50), fill=(255, 255, 255), anchor='mm', stroke_width=4, stroke_fill=(28, 84, 18))
    lf = font(40, 'Rubik-Bold.ttf')
    d.text((W / 2, A_LATER_Y), 'Позже', font=lf, fill=(120, 106, 58), anchor='mm')
    lw = d.textlength('Позже', font=lf)
    d.line((W / 2 - lw / 2, A_LATER_Y + 26, W / 2 + lw / 2, A_LATER_Y + 26), fill=(120, 106, 58), width=4)
    return caption(img, 'A «Доска славы» (утверждён): «Войти» по центру, подчёркнутое «Позже» под ней')


# ================================================================ B «Пьедестал»
def concept_b():
    icons = [piece(ICONS + 'Res_UpgradeCrystal.png', h=200), tinted(piece(GLYPHS + 'Hud_Trophy.png', h=200), (255, 210, 90)),
             tinted(piece(GLYPHS + 'Star.png', h=200), (255, 230, 140))]
    img = backdrop()
    img = Image.alpha_composite(img, window(field(IX1 - IX0, IY1 - IY0, (70, 130, 200), (30, 50, 110), icons, 9, cy=0.2)))
    # the podium on the left, crystals heaped on its steps, «?» on the first place
    pod = piece(ART + 'InvHall_RatePodium.png', w=640)
    px, py = 120, IY1 - pod.height - 10
    g = layer()
    ImageDraw.Draw(g).ellipse((px - 40, py - 260, px + pod.width + 40, py + pod.height), fill=(255, 230, 150, 120))
    img = Image.alpha_composite(img, g.filter(ImageFilter.GaussianBlur(60)))
    img.alpha_composite(pod, (px, py))
    rnd = random.Random(3)
    for cx, top, n in ((px + pod.width * 0.5, py + 10, 7), (px + pod.width * 0.18, py + 70, 4), (px + pod.width * 0.82, py + 100, 3)):
        for k in range(n):
            c = piece(ICONS + 'Res_UpgradeCrystal.png', h=rnd.randint(60, 84)).rotate(rnd.uniform(-20, 20), Image.BICUBIC, expand=True)
            img.alpha_composite(c, (round(cx - c.width / 2 + rnd.uniform(-60, 60)), round(top - c.height + rnd.uniform(-40, 0) - (k % 3) * 18)))
    d = ImageDraw.Draw(img)
    qx, qy = px + pod.width * 0.5, py - 150
    d.ellipse((qx - 80, qy - 80, qx + 80, qy + 80), fill=(255, 246, 214), outline=(170, 110, 30), width=8)
    d.text((qx, qy + 4), '?', font=font(110), fill=(170, 110, 30), anchor='mm')
    crown = tinted(piece(GLYPHS + 'Star.png', h=70), (240, 180, 30))
    img.alpha_composite(crown, (round(qx - crown.width / 2), round(qy - 160)))
    img = parchment(img, (860, IY0 + 60, 1780, IY1 - 40))
    img = ribbon(img, 'Займи первое место!', GOLD_RIB, 66)
    d = ImageDraw.Draw(img)
    cx = 1320
    d.multiline_text((cx, 410), 'Лучшие защитники королевства' + chr(10) + 'получают кристаллы каждый день.',
                     font=font(36, 'Rubik-Medium.ttf'), fill=INK, anchor='mm', align='center', spacing=12)
    # the prize plaque (numbers MADE UP -- the prizes are not decided yet)
    sx0, sx1, sy0, sy1 = cx - 330, cx + 330, 500, 740
    d.rounded_rectangle((sx0, sy0, sx1, sy1), 22, fill=(232, 212, 166), outline=(176, 140, 80), width=3)
    ic = piece(ICONS + 'Res_UpgradeCrystal.png', h=44)
    for i, (place, n) in enumerate((('1 место', 100), ('2–3 место', 50), ('4–10 место', 20))):
        y = sy0 + 45 + i * 75
        d.text((sx0 + 40, y), place, font=font(34, 'Rubik-Bold.ttf'), fill=(90, 60, 30), anchor='lm')
        d.text((sx1 - 100, y), str(n), font=font(38), fill=(70, 48, 22), anchor='rm')
        img.alpha_composite(ic, (round(sx1 - 90), round(y - ic.height / 2)))
        d = ImageDraw.Draw(img)
    d.text((cx, 790), 'Войди через Google Play, чтобы попасть в рейтинг', font=font(28, 'Rubik-Medium.ttf'),
           fill=(110, 80, 40), anchor='mm')
    buttons(img, cx, 890)
    return caption(img, 'B «Пьедестал»: пьедестал с кристаллами и «?» на первом месте, таблица наград (числа для примера)')


# ================================================================ C «Зов короля»
def concept_c():
    icons = [tinted(piece(GLYPHS + 'Swords.png', h=200), (255, 220, 160)), tinted(piece(GLYPHS + 'Hud_Trophy.png', h=200), (255, 210, 90)),
             piece(ICONS + 'Res_UpgradeCrystal.png', h=200), tinted(piece(GLYPHS + 'Hud_Shield.png', h=200), (255, 230, 180))]
    img = backdrop()
    img = Image.alpha_composite(img, window(field(IX1 - IX0, IY1 - IY0, (230, 120, 50), (120, 30, 20), icons, 13)))
    img = figure(img, 'King', 700, 330)
    img = figure(img, 'Queen', 660, 1600)
    img = parchment(img, (640, IY0 + 60, 1280, IY1 - 40))
    img = ribbon(img, 'Рейтинговая игра', RED_RIB, 68)
    d = ImageDraw.Draw(img)
    d.multiline_text((W / 2, 420), '«Орки идут! Королевству нужны' + chr(10) + 'герои. Войди, и твоё имя' + chr(10) +
                     'впишут в Доску славы!»', font=font(36, 'Rubik-Medium.ttf'), fill=INK, anchor='mm', align='center',
                     spacing=12)
    d.rounded_rectangle((W / 2 - 250, 540, W / 2 + 250, 770), 22, fill=(232, 212, 166), outline=(176, 140, 80), width=3)
    d.text((W / 2, 575), 'Только для вошедших:', font=font(28, 'Rubik-Bold.ttf'), fill=(150, 50, 30), anchor='mm')
    img = perk_rows(img, W / 2 - 190, 635, [(TROPHY, 'место в рейтинге'), (CRYSTAL, 'награды за места')],
                    gap=86, size=31)
    buttons(img, W / 2, 890)
    return caption(img, 'C «Зов короля»: Король и Королева, огненное поле, слова Короля, плашка «только для вошедших»')


if __name__ == '__main__':
    shots = []
    for name, make in (('A', concept_a), ('B', concept_b), ('C', concept_c)):
        img = make().convert('RGB')
        path = OUT + 'InvasionSignIn_%s.png' % name
        img.save(path, optimize=True)
        shots.append(img)
        print(path)
    sheet = Image.new('RGB', (W, H * 3 // 2))
    for i, s in enumerate(shots):
        sheet.paste(s.resize((W // 2, H // 2)), ((i % 2) * W // 2, (i // 2) * H // 2))
    sheet.resize((W // 2, H * 3 // 4)).save(os.environ.get('TEMP', '.') + '/invasion_signin_sheet.jpg', quality=80)
