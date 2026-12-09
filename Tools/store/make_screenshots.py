"""Google Play screenshots with captions (2026-12-09).

A raw 1920x1080 frame from the game (the user's own, Design/store/screenshots/raw/<n>.png, or
StoreShots' playtest_shots/store/) gets a caption in one of three looks, all in the game's skin
(Rubik ExtraBold, parchment, dark wood, gold; pieces from Assets/_Project/UI/Skin):

  A  "frame"  -- caption on a dark band, the shot smaller in a gold frame, the interface whole
  B  "scroll" -- the shot full-bleed, the caption on a parchment ribbon at the top
  C  "plaque" -- the shot full-bleed, the caption on a wooden plaque with a gold rim at the bottom

THE TEMPLATE (the user's choice 2026-12-09: style E, gradient 1). To add or change a screenshot:
put the raw 1920x1080 frame into Design/store/screenshots/raw/, add or edit its row in
Design/store/screenshots/screenshots.tsv (order, raw file, EN caption, RU caption; "Title | line under it"),
then
    python Tools/store/make_screenshots.py build          # all rows -> Design/store/screenshots/en|ru/NN.png
    python Tools/store/make_screenshots.py build 2 5      # only rows 2 and 5

The other looks are kept for comparison:
    python Tools/store/make_screenshots.py styles <raw.png> "<caption en>" "<caption ru>" [ABCDEF123]
        -> playtest_shots/store/style_<X>_<en|ru>.png

Card: Design/features/store-listing.md.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'playtest_shots', 'store')
SKIN = os.path.join(ROOT, 'Assets', '_Project', 'UI', 'Skin')
FONT = os.path.join(ROOT, 'Assets', '_Project', 'Resources', 'Fonts', 'Rubik-ExtraBold.ttf')
W, H = 1920, 1080

GOLD = (246, 205, 104)
GOLD_DARK = (150, 98, 28)
INK = (70, 38, 12)
PARCH = (243, 227, 184)
PARCH_DARK = (214, 186, 128)
EDGE = (90, 52, 24)

BORDERS = json.load(open(os.path.join(SKIN, 'borders.json')))


def nine(name, w, h, scale=1.0):
    """A skin piece stretched to w x h as Unity's nine-slice does; borders = (left, bottom, right, top)."""
    src = Image.open(os.path.join(SKIN, name + '.png')).convert('RGBA')
    if scale != 1.0:
        src = src.resize((round(src.width * scale), round(src.height * scale)), Image.LANCZOS)
    l, b, r, t = [round(v * scale) for v in BORDERS[name]]
    sw, sh = src.size
    out = Image.new('RGBA', (w, h))
    xs = [(0, l, 0, l), (l, sw - r, l, w - r), (sw - r, sw, w - r, w)]
    ys = [(0, t, 0, t), (t, sh - b, t, h - b), (sh - b, sh, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0:
                continue
            out.paste(src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS), (dx0, dy0))
    return out


def fit_font(text, max_w, size):
    d = ImageDraw.Draw(Image.new('RGB', (1, 1)))
    font = ImageFont.truetype(FONT, size)
    while d.textlength(text, font=font) > max_w and size > 40:
        size -= 3
        font = ImageFont.truetype(FONT, size)
    return font, d.textlength(text, font=font)


def shadowed_text(img, xy, text, font, fill, stroke, stroke_w, shadow=(0, 0, 0, 190), blur=7, off=(4, 7)):
    sh = Image.new('RGBA', img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).text((xy[0] + off[0], xy[1] + off[1]), text, font=font, fill=shadow, stroke_width=stroke_w, stroke_fill=shadow)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)))
    ImageDraw.Draw(img).text(xy, text, font=font, fill=fill, stroke_width=stroke_w, stroke_fill=stroke)


def drop_shadow(img, piece, xy, blur=12, off=(0, 8), alpha=150):
    a = piece.split()[3].point(lambda v: v * alpha // 255)
    sh = Image.new('RGBA', piece.size, (0, 0, 0, 0))
    sh.putalpha(a)
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    layer.paste(sh, (xy[0] + off[0], xy[1] + off[1]))
    img.alpha_composite(layer.filter(ImageFilter.GaussianBlur(blur)))
    img.alpha_composite(piece, xy)


def style_a(shot, text):
    band, margin = 168, 26
    back = shot.filter(ImageFilter.GaussianBlur(28))
    back = Image.blend(back, Image.new('RGB', (W, H), (24, 16, 10)), 0.55).convert('RGBA')
    ph = H - band - margin
    pw = round(ph * W / H)
    x0, y0 = (W - pw) // 2, band
    d = ImageDraw.Draw(back)
    d.rounded_rectangle((x0 - 9, y0 - 9, x0 + pw + 8, y0 + ph + 8), radius=14, fill=GOLD_DARK)
    d.rounded_rectangle((x0 - 5, y0 - 5, x0 + pw + 4, y0 + ph + 4), radius=11, fill=GOLD)
    back.paste(shot.resize((pw, ph), Image.LANCZOS), (x0, y0))
    font, tw = fit_font(text, W - 160, 96)
    shadowed_text(back, ((W - tw) / 2, (band - font.size) / 2 - 8), text, font, GOLD, INK, 5)
    return back


def ribbon(w, h):
    """A parchment ribbon: a body with a dark edge and two folded, notched tails."""
    tail, fold = round(h * 0.9), round(h * 0.28)
    img = Image.new('RGBA', (w + 2 * tail, h + fold), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for side in (0, 1):
        # the tails sit lower and behind, notched at the outer end
        if side == 0:
            x0, x1 = 0, tail + 30
            poly = [(x0, fold), (x1, fold), (x1, h + fold), (x0, h + fold), (x0 + tail * 0.45, fold + (h / 2))]
            fold_tri = [(tail, h), (tail + 30, h + fold), (tail + 30, h)]
        else:
            x0, x1 = w + tail - 30, w + 2 * tail
            poly = [(x0, fold), (x1, fold), (x1 - tail * 0.45, fold + h / 2), (x1, h + fold), (x0, h + fold)]
            fold_tri = [(w + tail, h), (w + tail - 30, h + fold), (w + tail - 30, h)]
        d.polygon(poly, fill=PARCH_DARK, outline=EDGE, width=6)
        d.polygon(fold_tri, fill=(150, 112, 60), outline=EDGE, width=4)
    # the body, gently arched by drawing it as a rounded rectangle
    d.rounded_rectangle((tail, 0, w + tail, h), radius=10, fill=PARCH, outline=EDGE, width=7)
    d.line((tail + 18, 14, w + tail - 18, 14), fill=(255, 245, 214), width=3)
    d.line((tail + 18, h - 16, w + tail - 18, h - 16), fill=PARCH_DARK, width=3)
    return img


def style_b(shot, text):
    img = shot.convert('RGBA')
    # a soft dark wash at the top so the ribbon sits on the picture, not on the bright sky
    wash = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wash)
    for y in range(240):
        wd.line((0, y, W, y), fill=(20, 12, 6, int(140 * (1 - y / 240) ** 1.6)))
    img.alpha_composite(wash)
    font, tw = fit_font(text, 1180, 84)
    h = 128
    w = int(tw + 140)
    rib = ribbon(w, h)
    x = (W - rib.width) // 2
    y = 18
    drop_shadow(img, rib, (x, y))
    tail = round(h * 0.9)
    tx = x + tail + (w - tw) / 2
    ty = y + (h - font.size) / 2 - 10
    shadowed_text(img, (tx, ty), text, font, INK, (255, 244, 214), 2, shadow=(0, 0, 0, 0), blur=1, off=(0, 0))
    return img


def style_c(shot, text):
    img = shot.convert('RGBA')
    font, tw = fit_font(text, 1300, 80)
    w = int(tw + 150)
    h = 150
    rim = nine('pill_gold', w, h, 0.9)
    body = nine('pill_wood', w - 22, h - 22, 0.8)
    plaque = rim.copy()
    plaque.alpha_composite(body, (11, 8))
    x = (W - w) // 2
    y = H - h - 22
    drop_shadow(img, plaque, (x, y), blur=14, off=(0, 10), alpha=170)
    tx = x + (w - tw) / 2
    ty = y + (h - 14 - font.size) / 2 - 8
    shadowed_text(img, (tx, ty), text, font, GOLD, INK, 4, blur=4, off=(2, 4))
    return img


STYLES = {'A': style_a, 'B': style_b, 'C': style_c}


# ---- looks after the top city builders' pages (2026-12-09): Township's plank, Forge of Empires' /
# City Island's bottom band with a big two-line title, Clash of Clans' / Rise of Kingdoms' hero cut-out

def chunky(text, font, top=(255, 236, 140), bottom=(242, 150, 30), stroke=10, depth=8):
    """Game-title letters: a top-to-bottom gold gradient, a thick dark edge, a dark extrusion below."""
    d = ImageDraw.Draw(Image.new('RGB', (1, 1)))
    l, t, r, b = d.textbbox((0, 0), text, font=font, stroke_width=stroke)
    w, h = r - l + 4, b - t + depth + 4
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    org = (-l + 2, -t + 2)
    ext = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    de = ImageDraw.Draw(ext)
    for k in range(depth, 0, -1):
        de.text((org[0], org[1] + k), text, font=font, fill=(52, 26, 8), stroke_width=stroke, stroke_fill=(52, 26, 8))
    img.alpha_composite(ext)
    ImageDraw.Draw(img).text(org, text, font=font, fill=(70, 36, 10), stroke_width=stroke, stroke_fill=(70, 36, 10))
    mask = Image.new('L', (w, h), 0)
    ImageDraw.Draw(mask).text(org, text, font=font, fill=255)
    grad = Image.new('RGBA', (w, h))
    gd = ImageDraw.Draw(grad)
    y0, y1 = org[1] + font.getbbox(text)[1], org[1] + font.getbbox(text)[3]
    for y in range(h):
        k = min(1, max(0, (y - y0) / max(1, y1 - y0)))
        gd.line((0, y, w, y), fill=tuple(round(top[i] + (bottom[i] - top[i]) * k) for i in range(3)) + (255,))
    img.paste(grad, (0, 0), mask)
    # a thin light line along the top of the letters
    hl = Image.new('L', (w, h), 0)
    ImageDraw.Draw(hl).text((org[0], org[1] + 2), text, font=font, fill=255)
    hl = Image.eval(ImageChops_sub(mask, hl), lambda v: v // 2)
    img.paste(Image.new('RGBA', (w, h), (255, 252, 230, 255)), (0, 0), hl)
    return img


def ImageChops_sub(a, b):
    from PIL import ImageChops
    return ImageChops.subtract(a, b)


def plain(text, font, fill=(255, 248, 230), stroke=6, stroke_fill=(40, 20, 6)):
    d = ImageDraw.Draw(Image.new('RGB', (1, 1)))
    l, t, r, b = d.textbbox((0, 0), text, font=font, stroke_width=stroke)
    img = Image.new('RGBA', (r - l + 4, b - t + 4), (0, 0, 0, 0))
    ImageDraw.Draw(img).text((-l + 2, -t + 2), text, font=font, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)
    return img


def split(text):
    """'Headline | subline' -> (headline, subline)."""
    head, _, sub = text.partition('|')
    return head.strip(), sub.strip()


def style_d(shot, text):
    """Township: a wooden plank across the top-left corner, tilted, the words in cream capitals."""
    img = shot.convert('RGBA')
    head, _ = split(text)
    head = head.upper()
    font, tw = fit_font(head, 1050, 88)
    words = plain(head, font, fill=(255, 244, 214), stroke=5, stroke_fill=(60, 30, 8))
    w, h = int(words.width + 260), 150
    plank = nine('pill_wood_light', w, h, 0.8)
    grain = ImageDraw.Draw(plank)
    for k in range(4):
        y = 34 + k * 24
        grain.line((70, y, w - 60, y + (k % 2) * 3), fill=(120, 72, 34, 90), width=3)
    plank.alpha_composite(words, (150, (h - 14 - words.height) // 2))
    plank = plank.rotate(3.2, resample=Image.BICUBIC, expand=True)
    drop_shadow(img, plank, (-120, 14), blur=12, off=(6, 10), alpha=160)
    return img


def bottom_band(img, kind):
    """The dark under the title. 1: tall, smooth (smoothstep), warm brown; 2: the same plus a soft
    dark cloud right behind the words; 3: a light band and a glow round the letters only."""
    band = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(band)
    if kind in (1, 2):
        top, peak = 470, 205 if kind == 1 else 150
        for y in range(H - top, H):
            k = (y - (H - top)) / top
            k = k * k * (3 - 2 * k)
            bd.line((0, y, W, y), fill=(26, 14, 6, int(peak * k)))
    else:
        top = 300
        for y in range(H - top, H):
            k = (y - (H - top)) / top
            k = k * k * (3 - 2 * k)
            bd.line((0, y, W, y), fill=(26, 14, 6, int(110 * k)))
    img.alpha_composite(band)
    if kind == 2:
        cloud = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(cloud).ellipse((W * 0.14, H - 290, W * 0.86, H + 40), fill=(20, 10, 4, 150))
        img.alpha_composite(cloud.filter(ImageFilter.GaussianBlur(70)))


def glow(img, piece, xy, radius=22, alpha=170):
    a = piece.split()[3].point(lambda v: min(255, v * alpha // 255))
    g = Image.new('RGBA', piece.size, (20, 10, 4, 0))
    g.putalpha(a)
    pad = radius * 3
    layer = Image.new('RGBA', (piece.width + 2 * pad, piece.height + 2 * pad), (0, 0, 0, 0))
    layer.paste(g, (pad, pad))
    layer = layer.filter(ImageFilter.GaussianBlur(radius))
    img.alpha_composite(layer, (xy[0] - pad, xy[1] - pad)) if xy[0] - pad >= 0 else img.alpha_composite(layer.crop((pad - xy[0], 0, layer.width, layer.height)), (0, xy[1] - pad))


def style_e(shot, text, kind=1):
    """Forge of Empires / City Island: a dark band at the bottom, a big gold title and a line under it."""
    img = shot.convert('RGBA')
    head, sub = split(text)
    bottom_band(img, kind)
    font, _ = fit_font(head.upper(), 1500, 118)
    title = chunky(head.upper(), font)
    y = H - 60 - title.height - (54 if sub else 0)
    x = (W - title.width) // 2
    if kind == 3:
        glow(img, title, (x, y))
    img.alpha_composite(title, (x, y))
    if sub:
        sfont, _ = fit_font(sub.upper(), 1400, 46)
        line = plain(sub.upper(), sfont, stroke=4)
        lx, ly = (W - line.width) // 2, y + title.height + 4
        if kind == 3:
            glow(img, line, (lx, ly), radius=12, alpha=200)
        img.alpha_composite(line, (lx, ly))
    return img


def style_f(shot, text, hero='MenuArt/Peek_King.png'):
    """Clash of Clans / Rise of Kingdoms: a character stands at the side, the tilted title beside him."""
    img = shot.convert('RGBA')
    head, sub = split(text)
    # a soft dark wash on the left so the words stand out
    wash = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wash)
    for x in range(900):
        wd.line((x, 0, x, H), fill=(14, 8, 4, int(170 * (1 - x / 900) ** 1.5)))
    img.alpha_composite(wash)
    man = Image.open(os.path.join(ROOT, 'Assets', '_Project', 'UI', hero)).convert('RGBA')
    mh = int(H * 0.92)
    man = man.resize((round(man.width * mh / man.height), mh), Image.LANCZOS)
    drop_shadow(img, man, (40, H - mh + 10), blur=16, off=(10, 0), alpha=140)
    words = head.upper().split(' ')
    # two lines when it is long: the first word(s) small, the rest big
    if len(words) > 2:
        mid = (len(words) + 1) // 2
        lines = [' '.join(words[:mid]), ' '.join(words[mid:])]
    else:
        lines = [' '.join(words)]
    x = 40 + man.width - 40
    titles = []
    for line in lines:
        font, _ = fit_font(line, W - x - 80, 132)
        titles.append(chunky(line, font).rotate(4, resample=Image.BICUBIC, expand=True))
    step = [t.height - 40 for t in titles]
    total = sum(step) + 40 + (56 if sub else 0)
    y = H - 150 - total
    for i, t in enumerate(titles):
        img.alpha_composite(t, (int(x + i * 30), int(y)))
        y += step[i]
    if sub:
        sfont, _ = fit_font(sub.upper(), W - x - 60, 44)
        line = plain(sub.upper(), sfont, stroke=4)
        img.alpha_composite(line, (int(x + 50), int(y + 46)))
    return img


STYLES.update({'D': style_d, 'E': style_e, 'F': style_f,
               '1': lambda sh, t: style_e(sh, t, 1), '2': lambda sh, t: style_e(sh, t, 2), '3': lambda sh, t: style_e(sh, t, 3)})


def to_frame(img, part='auto'):
    """Any screenshot -> 1920x1080: cut to 16:9 (a two-monitor shot: the left or right monitor), then scale."""
    img = img.convert('RGB')
    w, h = img.size
    if part in ('left', 'right') or (part == 'auto' and w / h > 3):
        half = w // 2
        img = img.crop((0, 0, half, h) if part != 'right' else (half, 0, w, h))
        w, h = img.size
    if w / h > W / H:                       # too wide: trim the sides
        nw = round(h * W / H)
        img = img.crop(((w - nw) // 2, 0, (w - nw) // 2 + nw, h))
    elif w / h < W / H:                     # too tall: trim top and bottom
        nh = round(w * H / W)
        img = img.crop((0, (h - nh) // 2, w, (h - nh) // 2 + nh))
    return img.resize((W, H), Image.LANCZOS)


def render(img, text, style=None, part='auto'):
    """The finished screenshot (an RGB 1920x1080 image) for a screenshot of any size and a caption."""
    return STYLES[style or LOOK](to_frame(img, part), text).convert('RGB')


def make(raw, text, style, out):
    render(Image.open(raw), text, style).save(out, optimize=True)


SHOTS = os.path.join(ROOT, 'Design', 'store', 'screenshots')
LOOK = 'E'   # the user's choice 2026-12-09: style E (Forge of Empires' bottom band), gradient 1 (tall, smooth, warm brown)


def build(only=None):
    """Every row of Design/store/screenshots/screenshots.tsv -> en/NN.png and ru/NN.png."""
    rows = open(os.path.join(SHOTS, 'screenshots.tsv'), encoding='utf-8').read().splitlines()
    head = rows[0].split('	')
    for row in rows[1:]:
        if not row.strip():
            continue
        r = dict(zip(head, row.split('	')))
        if only and r['order'] not in only:
            continue
        for lang in ('en', 'ru'):
            os.makedirs(os.path.join(SHOTS, lang), exist_ok=True)
            out = os.path.join(SHOTS, lang, '%02d.png' % int(r['order']))
            make(os.path.join(SHOTS, 'raw', r['raw']), r[lang], LOOK, out)
            print(out)


if __name__ == '__main__':
    if len(sys.argv) >= 2 and sys.argv[1] == 'build':
        build(sys.argv[2:])
    elif len(sys.argv) >= 5 and sys.argv[1] == 'styles':
        os.makedirs(OUT, exist_ok=True)
        for style in (sys.argv[5] if len(sys.argv) > 5 else ''.join(STYLES)):
            for lang, text in (('en', sys.argv[3]), ('ru', sys.argv[4])):
                out = os.path.join(OUT, f'style_{style}_{lang}.png')
                make(sys.argv[2], text, style, out)
                print(out)
    else:
        print(__doc__)
