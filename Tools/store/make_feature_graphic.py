"""Google Play store graphics (2026-12-07): the 512x512 store icon and the 1024x500 feature graphic.

    python Tools/store/make_feature_graphic.py siege  ->  Design/store/Feature_Siege.png (THE banner: the siege render
        Feature_Siege_Raw2048.png from render_icons_3d.py -- siege, plus the logo at the top middle)
    python Tools/store/make_feature_graphic.py  ->  Design/store/Store_Icon_512.png,
                                                    Design/store/Feature_A.png (town + logo),
                                                    Design/store/Feature_B.png (town + logo + the orc chief),
                                                    Design/store/Feature_Sheet.png (both, and how Play crops them)

The store icon is the game's own launcher icon (Assets/_Project/UI/AppIcon.png, the 3D orc) at 512, no alpha:
Google wants the store icon and the launcher icon to look the same. The feature graphic uses the summer loading
picture (a render of the game's town), the menu's logo and the rate-us window's orc chief. Play shows
the feature graphic with no text of its own; keep the subject in the middle (phones crop the sides).
"""
import os
import sys

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
UI = R + 'Assets/_Project/UI/'
OUT = R + 'Design/store/'
W, H = 1024, 500


def town():
    im = Image.open(UI + 'Loading/Load_summer.png').convert('RGB')
    k = W / im.width
    im = im.resize((W, round(im.height * k)), Image.LANCZOS)
    top = (im.height - H) // 2
    im = im.crop((0, top, W, top + H))
    return ImageEnhance.Color(im).enhance(1.12)


def shade(im, centre_y, strength):
    """A soft dark oval behind the logo so it reads over the busy town, plus a light vignette."""
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).ellipse((W * 0.18, centre_y - 120, W * 0.82, centre_y + 120), fill=strength)
    m = m.filter(ImageFilter.GaussianBlur(60))
    v = Image.new('L', (W, H), 0)
    ImageDraw.Draw(v).rectangle((0, 0, W, H), outline=110, width=46)
    v = v.filter(ImageFilter.GaussianBlur(50))
    dark = Image.new('RGB', (W, H), (20, 12, 6))
    im = Image.composite(dark, im, m)
    return Image.composite(dark, im, v)


def paste_fit(base, path, height, x_centre, bottom, flip=False):
    fig = Image.open(path).convert('RGBA')
    fig = fig.crop(fig.getbbox())
    if flip:
        fig = fig.transpose(Image.FLIP_LEFT_RIGHT)
    k = height / fig.height
    fig = fig.resize((round(fig.width * k), height), Image.LANCZOS)
    sh = Image.new('RGBA', fig.size, (0, 0, 0, 0))
    sh.putalpha(fig.split()[3].point(lambda a: a * 0.55))
    sh = sh.filter(ImageFilter.GaussianBlur(8))
    x, y = round(x_centre - fig.width / 2), bottom - fig.height
    base.alpha_composite(sh, (x + 6, y + 6))
    base.alpha_composite(fig, (x, y))


def logo(base, cy, width):
    lg = Image.open(UI + 'MenuArt/Logo_CityCraft.png').convert('RGBA')
    k = width / lg.width
    lg = lg.resize((width, round(lg.height * k)), Image.LANCZOS)
    glow = Image.new('RGBA', lg.size, (0, 0, 0, 0))
    glow.putalpha(lg.split()[3].point(lambda a: a * 0.7))
    pad = 30
    g = Image.new('RGBA', (lg.width + pad * 2, lg.height + pad * 2), (0, 0, 0, 0))
    g.alpha_composite(glow, (pad, pad))
    g = g.filter(ImageFilter.GaussianBlur(14))
    x, y = (W - lg.width) // 2, round(cy - lg.height / 2)
    base.alpha_composite(g, (x - pad, y - pad + 4))
    base.alpha_composite(lg, (x, y))


def feature(with_heroes):
    # the summer picture already has the King standing in the middle: B adds only the orc chief facing him
    base = shade(town(), 160, 120).convert('RGBA')
    if with_heroes:
        paste_fit(base, UI + 'RateUs/Orc.png', 430, 820, H + 40)
    logo(base, 150, 560)
    return base.convert('RGB')


def siege_with_logo():
    """The approved siege render (the user, 2026-12-07) with the menu's logo at the top middle, over the sky between
    the Barbican's spires (the user picked it after a look at 12 top games: 9 of 12 carry their name; the centre is
    left free for Play's video button). Composed at 2048 and scaled down."""
    base = Image.open(OUT + 'Feature_Siege_Raw2048.png').convert('RGBA')
    bw, bh = base.size
    lg = Image.open(UI + 'MenuArt/Logo_CityCraft.png').convert('RGBA')
    w = round(bw * 0.40)
    lg = lg.resize((w, round(lg.height * w / lg.width)), Image.LANCZOS)
    pad = 60
    glow = Image.new('RGBA', (lg.width + pad * 2, lg.height + pad * 2), (0, 0, 0, 0))
    sh = Image.new('RGBA', lg.size, (20, 8, 4, 0))
    sh.putalpha(lg.split()[3].point(lambda a: a * 0.75))
    glow.alpha_composite(sh, (pad, pad))
    glow = glow.filter(ImageFilter.GaussianBlur(22))
    x, y = (bw - lg.width) // 2, round(bh * 0.045)
    base.alpha_composite(glow, (x - pad, y - pad + 8))
    base.alpha_composite(lg, (x, y))
    base.convert('RGB').resize((W, H), Image.LANCZOS).save(OUT + 'Feature_Siege.png', optimize=True)


def main():
    icon = Image.open(UI + 'AppIcon.png').convert('RGB').resize((512, 512), Image.LANCZOS)
    icon.save(OUT + 'Store_Icon_512.png', optimize=True)
    a, b = feature(False), feature(True)
    a.save(OUT + 'Feature_A.png', optimize=True)
    b.save(OUT + 'Feature_B.png', optimize=True)
    # review sheet: each variant full, and under it the middle a narrow phone header keeps
    sheet = Image.new('RGB', (W * 2 + 60, H * 2 + 90), (236, 226, 204))
    d = ImageDraw.Draw(sheet)
    for i, im in enumerate((a, b)):
        x = 20 + i * (W + 20)
        sheet.paste(im, (x, 40))
        d.text((x, 14), 'AB'[i], fill=(60, 30, 10))
        crop = im.crop((112, 0, W - 112, H)).resize((round((W - 224) * 0.8), round(H * 0.8)))
        sheet.paste(crop, (x + (W - crop.width) // 2, 60 + H + 10))
    sheet.save(OUT + 'Feature_Sheet.png', optimize=True)
    for n in ('Store_Icon_512', 'Feature_A', 'Feature_B'):
        p = OUT + n + '.png'
        print(p, Image.open(p).size, os.path.getsize(p) // 1024, 'KB')


if __name__ == '__main__':
    if sys.argv[1:] == ['siege']:
        siege_with_logo()
    else:
        main()
