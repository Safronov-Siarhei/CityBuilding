"""One texture for every building, in four skins (mobile-first style concepts, 2026-12-26).
7x7 cells; the same cell order in soft_mobile.py (CELLS). Writes atlas_<skin>.png (1536 px master, 512-1024 in a game).
Usage: soft_mobile_atlas.py <out dir>"""
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
C, N = 256, 7
S = 2                 # supersampling
W = C * S
CELLS = ("roof slate blue wall palis door gate window stone plank logend ridge_r ridge_s ridge_b trim gable "
         "leaf sand steel gold dark iron water flower wood corner red slit blade lid violet crimson ridge_v ridge_c plaster castle straw ridge_y rock void lawn ember white pink crystal copper").split()
PAL = dict(
    paint=dict(roof="DD5630", slate="66849E", blue="3D74D2", log="BC7840", logend="E6B676", dark="6B3B24", door="8A4626", stone="C9C1B4",
               trim="EBD3A2", rr="9C3322", rs="3B5069", rb="234491", leaf="55A440", sand="DDB673", glass="FFCB4E", line=None),
    ink=dict(roof="FF6B3D", slate="8199B8", blue="3F86F5", log="E09A55", logend="FFDFA6", dark="8A4E31", door="B65B31", stone="CBC3DA",
             trim="FFEFC9", rr="D6452E", rs="566A8C", rb="2A57BE", leaf="63C84E", sand="F3D58C", glass="FFDB62", line="1A1118"),
    soft=dict(roof="FF6F52", slate="6FB0C9", blue="4C8DFB", log="F2AE62", logend="FFE8BC", dark="A35C3A", door="D06A3C", stone="D6CFEA",
              trim="FFF6DF", rr="E04A40", rs="3F87A6", rb="3063D2", leaf="6FD25C", sand="F8DD9C", glass="FFE27A", line=None),
    flat=dict(roof="FF6A45", slate="7E9CC0", blue="4289F7", log="E8A45C", logend="FFE0AA", dark="94532F", door="C4633A", stone="D9D4DA",
              trim="FFF3D6", rr="DC4933", rs="55709A", rb="2B5AC4", leaf="66CC50", sand="F5D994", glass="FFDE6A", line=None),
    cel=dict(roof="F2644A", slate="78A8A8", blue="4A7FD8", log="D99B62", logend="F7DDB0", dark="7C4A3C", door="A9553F", stone="C6BFCB",
             trim="FBEBCB", rr="B93F3B", rs="467A80", rb="30549F", leaf="7CBB55", sand="EDD49A", glass="FFE08A", line="5A2F2C"))


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def tone(c, k, warm=0):
    return tuple(max(0, min(255, int(x * k + w))) for x, w in zip(c, (warm, 0, -warm)))


class Skin:
    def __init__(self, name):
        self.name, self.p = name, {k: (rgb(v) if v else None) for k, v in PAL[name].items()}
        self.ink = self.p["line"] is not None
        self.soft = name in ("soft", "paint")
        v, c = {"paint": ("7E4CC0", "B8323A"), "cel": ("7F62B8", "B8434A")}.get(name, ("8F5CF0", "E23B4A"))
        self.p.update(violet=rgb(v), crimson=rgb(c), rv=tone(rgb(v), .68), rc=tone(rgb(c), .7), straw=(255, 200, 74) if name == "flat" else (232, 176, 66), ry=(214, 146, 40))
        self.lw = {"ink": 9, "cel": 6}.get(name, 0) * S // 2

    def new(self, c):
        return Image.new("RGB", (W, W), c)

    def shape(self, im, pts, c, light=1.13, shade=.8, width=None):
        """One painted piece: flat; soft = lit from above-left with a soft foot; ink = with its line."""
        m = Image.new("L", (W, W), 0)
        ImageDraw.Draw(m).polygon(pts, fill=255)
        ys = [p[1] for p in pts]
        body = self.new(c)
        if self.name != "flat":
            k = .07 * W if self.soft else .05 * W
            inner = m.filter(ImageFilter.GaussianBlur(k))
            up = ImageChops.offset(inner, 0, int(-k * .9))
            dn = ImageChops.offset(inner, 0, int(k * .9))
            if self.soft:
                body = Image.composite(body, self.new(tone(c, shade, -6)), up.point(lambda v: min(255, int(v * 1.5))))
                body = Image.composite(body, self.new(tone(c, light, 6)), dn.point(lambda v: min(255, int(v * 1.7))))
            else:
                hard = ImageChops.offset(m, 0, int(-.035 * W))
                body = Image.composite(body, self.new(tone(c, shade + .06)), hard)
        if self.name == "paint":      # the worn lower lip catches the light
            lip = ImageChops.subtract(m, ImageChops.offset(m, 0, int(-.022 * W))).filter(ImageFilter.GaussianBlur(2 * S))
            body = Image.composite(self.new(tone(c, 1.32, 14)), body, lip.point(lambda v: int(v * .8)))
        im.paste(body, (0, 0), m)
        if self.ink:
            w = width or self.lw
            ImageDraw.Draw(im).line(pts + pts[:2], fill=self.p["line"], width=w, joint="curve")

    def rect(self, im, x0, y0, x1, y1, c, r=0, **kw):
        pts = []
        for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
            for i in range(5 if r else 1):
                a = math.radians(a0 + 22.5 * i)
                pts.append((cx + r * math.cos(a), cy + r * math.sin(a)) if r else (cx, cy))
        self.shape(im, [(x * W, y * W) for x, y in pts], c, **kw)

    def frame(self, im):
        if self.ink:
            ImageDraw.Draw(im).rectangle((0, 0, W - 1, W - 1), outline=self.p["line"], width=self.lw)
        return im

    def tiles(self, c, dark, rows=5, cols=6, seed=1):
        rnd = random.Random(seed)
        if self.name == "flat":
            return self.new(c)
        im = self.new(tone(dark, .8))
        for r in reversed(range(rows)):
            for k in range(-1, cols + 1):
                x0 = (k + (.5 if r % 2 else 0)) / cols
                y0, y1 = r / rows - .02, (r + 1) / rows + .025
                t = tone(c, rnd.choice((.93, 1, 1, 1.07)))
                w = 1 / cols
                pts = [(x0, y0), (x0 + w, y0), (x0 + w, y1 - w * .42)]
                pts += [(x0 + w / 2 + w / 2 * math.cos(a), y1 - w * .42 + w * .42 * math.sin(a))
                        for a in (math.pi * i / 8 for i in range(1, 8))] + [(x0, y1 - w * .42)]
                self.shape(im, [(x * W, y * W) for x, y in pts], t)
        if self.soft:      # the ridge end a touch lighter: the light comes from the sky
            g = Image.linear_gradient("L").resize((W, W))
            im = Image.composite(im, im.point(lambda v: min(255, int(v * 1.1))), g)
        return im

    def bars(self, c, n, vertical=False, seed=3):
        rnd = random.Random(seed)
        im = self.new(tone(c, .6))
        for i in range(n):
            t = tone(c, rnd.choice((.92, 1, 1.07)))
            a = (0, i / n, 1, (i + 1) / n)
            self.rect(im, *(a if not vertical else (a[1], a[0], a[3], a[2])), t, r=.0)
            if self.ink:
                d = ImageDraw.Draw(im)
                for _ in range(2):      # a short grain stroke
                    s, q, L = rnd.uniform(.08, .7), (i + rnd.uniform(.35, .7)) / n, rnd.uniform(.08, .2)
                    p = [(s * W, q * W), ((s + L) * W, q * W)]
                    d.line([(y, x) for x, y in p] if vertical else p, fill=tone(c, .62), width=self.lw // 2)
        return im

    def cell(self, n):
        p = self.p
        if n in ("roof", "slate", "blue", "violet", "crimson", "straw"):
            return self.tiles(p[n], p[{"roof": "rr", "slate": "rs", "blue": "rb", "violet": "rv", "crimson": "rc", "straw": "ry"}[n]], seed=len(n))
        if n == "wall":
            return self.new(p["log"]) if self.name == "flat" else self.bars(p["log"], 5)
        if n == "palis":
            return self.new(p["log"]) if self.name == "flat" else self.bars(p["log"], 5, True, 8)
        if n == "plank":
            return self.bars(tone(p["log"], 1.04), 4, seed=5)
        if n == "wood":
            return self.bars(tone(p["log"], .96), 3, seed=6)
        if n in ("door", "gate"):
            im = self.new(p["trim"])
            r = .5
            def arch(m):
                q = .5 - m
                return ([(m * W, W * (1.02))] + [((.5 - q * math.cos(a)) * W, (.36 - q * .62 * math.sin(a)) * W)
                        for a in (math.pi * i / 12 for i in range(13))] + [((1 - m) * W, W * 1.02)])
            self.shape(im, arch(.13), p["door"] if n == "door" else tone(p["dark"], .55))
            if n == "door":
                d = ImageDraw.Draw(im)
                for x in (.38, .62):
                    d.line([(x * W, .12 * W), (x * W, W)], fill=p["line"] or tone(p["door"], .7), width=max(self.lw // 2, 7))
                d.ellipse([.68 * W, .56 * W, .79 * W, .67 * W], fill=(255, 208, 74), outline=p["line"], width=self.lw // 2)
            return self.frame(im)
        if n == "window":
            im = self.new(p["trim"])
            g = p["glass"]
            self.rect(im, .16, .13, .84, .82, g, r=.12, light=1.08, shade=.9)
            d = ImageDraw.Draw(im)
            d.polygon([(.24 * W, .5 * W), (.44 * W, .2 * W), (.54 * W, .2 * W), (.28 * W, .62 * W)], fill=(255, 246, 200))
            for a in ((.46, .13, .54, .82), (.16, .44, .84, .52)):
                self.rect(im, *a, p["trim"], width=max(1, self.lw // 2), shade=.95)
            return self.frame(im)
        if n == "stone":
            im = self.new(tone(p["stone"], .72))
            if self.name == "flat":
                return self.new(p["stone"])
            for r in range(3):
                for k in range(-1, 4):
                    x = (k + (.5 if r % 2 else 0)) / 3.5
                    self.rect(im, x + .012, r / 3 + .012, x + .275, (r + 1) / 3 - .012, tone(p["stone"], (.94, 1, 1.05)[(k + r) % 3]), r=.06)
            return im
        if n == "plaster":      # one bay of half-timbering, repeated along the wall
            c = tone(p["trim"], 1.05)
            im = self.new(c)
            if self.name == "flat":
                return im
            if self.soft:
                im = Image.composite(im, self.new(tone(c, .86)), Image.linear_gradient("L").resize((W, W)).transpose(Image.FLIP_TOP_BOTTOM))
            b = p["dark"]
            q = lambda *a: self.shape(im, [(x * W, y * W) for x, y in a], b)
            q((.1, .8), (.2, .9), (.5, .22), (.4, .12))
            q((.9, .8), (.8, .9), (.5, .22), (.6, .12))
            for a in ((-.05, 0, .08, 1), (.92, 0, 1.05, 1), (-.05, -.03, 1.05, .11), (-.05, .88, 1.05, 1.04)):
                self.rect(im, *a, b)
            return im
        if n == "castle":
            c = tone(p["stone"], 1.06, 3)
            if self.name == "flat":
                return self.new(c)
            im, rnd = self.new(tone(c, .74)), random.Random(4)
            for r in range(5):
                for k in range(-1, 4):
                    x = (k + (.5 if r % 2 else 0)) / 3
                    self.rect(im, x + .01, r / 5 + .01, x + .323, (r + 1) / 5 - .01, tone(c, rnd.choice((.94, 1, 1, 1.05))), r=.03)
            return im
        if n in ("logend", "lid"):
            im = self.new(tone(p["log"], .85) if n == "logend" else tone(p["dark"], .9))
            c = p["logend"] if n == "logend" else (92, 203, 242)
            d = ImageDraw.Draw(im)
            d.ellipse([.05 * W, .05 * W, .95 * W, .95 * W], fill=c, outline=p["line"] or tone(p["log"], .85), width=max(self.lw, 10))
            if n == "logend":
                d.ellipse([.3 * W, .3 * W, .7 * W, .7 * W], outline=tone(c, .8), width=8 * S)
            else:
                d.arc([.2 * W, .2 * W, .8 * W, .8 * W], 190, 300, fill=(225, 248, 255), width=10 * S)
            return im
        if n == "corner":      # stacked log ends on the house's corners
            im = self.new(tone(p["log"], .7))
            for i in range(5):
                self.rect(im, .0, i / 5 + .008, 1, (i + 1) / 5 - .008, p["logend"], r=.09)
                ImageDraw.Draw(im).ellipse([.36 * W, (i + .3) / 5 * W, .64 * W, (i + .7) / 5 * W], outline=tone(p["logend"], .78), width=6 * S)
            return im
        if n == "gable":
            im = self.bars(p["trim"], 6, True, 4) if self.name != "flat" else self.new(p["trim"])
            self.rect(im, .39, .3, .61, .62, p["dark"], r=.1)
            self.rect(im, .425, .335, .575, .585, p["glass"], r=.07, width=max(1, self.lw // 2))
            return im
        if n == "blade":
            im = self.new((226, 235, 246))
            d = ImageDraw.Draw(im)
            if self.name != "flat":
                d.polygon([(.2 * W, .1 * W), (.4 * W, .05 * W), (.75 * W, .95 * W), (.55 * W, W)], fill=(248, 252, 255))
            d.ellipse([.34 * W, .34 * W, .66 * W, .66 * W], fill=(255, 200, 66), outline=p["line"] or (222, 160, 40), width=max(self.lw, 6))
            return im
        if n == "slit":
            im = self.new(p["trim"])
            self.rect(im, .25, .16, .75, .88, tone(p["dark"], .6), r=.2)
            return self.frame(im)
        if n == "flower":
            im = self.new(p["leaf"])
            d = ImageDraw.Draw(im)
            for i, c in enumerate(((240, 82, 79), (255, 158, 181), (255, 214, 80), (240, 82, 79), (255, 255, 255))):
                x, y = .12 + i * .19, .42 + .14 * (i % 2)
                d.ellipse([(x - .11) * W, (y - .33) * W, (x + .11) * W, (y + .33) * W], fill=c, outline=p["line"], width=self.lw // 2)
            return im
        if n == "leaf" and self.name != "flat":
            im = self.new(p["leaf"])
            rnd = random.Random(2)
            for _ in range(16):
                x, y = rnd.random(), rnd.random()
                d = ImageDraw.Draw(im)
                d.arc([(x - .09) * W, (y - .07) * W, (x + .09) * W, (y + .1) * W], 20, 160, fill=tone(p["leaf"], .8 if rnd.random() < .5 else 1.18), width=7 * S)
            return im
        c = {"ridge_r": p["rr"], "ridge_s": p["rs"], "ridge_b": p["rb"], "ridge_v": p["rv"], "ridge_c": p["rc"], "ridge_y": p["ry"], "rock": tone(p["stone"], .84), "void": (52, 44, 66), "lawn": tone(p["leaf"], 1.04, 8),
             "ember": (255, 138, 44), "white": (250, 247, 242), "pink": (255, 178, 172), "crystal": (164, 92, 255), "copper": (240, 124, 62), "trim": p["trim"], "leaf": p["leaf"], "sand": p["sand"],
             "steel": (226, 235, 246), "gold": (255, 200, 66), "dark": p["dark"], "iron": (104, 104, 136), "water": (92, 203, 242),
             "red": (240, 82, 79)}[n]
        im = self.new(c)
        if self.soft:
            g = Image.linear_gradient("L").resize((W, W))
            im = Image.composite(self.new(tone(c, .9)), self.new(tone(c, 1.06)), g)
        return self.frame(im) if n.startswith("ridge") or n in ("trim", "dark") else im


def brush(im, seed):
    """Broad brush tone: warm lights, cool darks."""
    rnd = random.Random(seed)
    a = Image.new("L", (9, 6))
    a.putdata([rnd.randrange(256) for _ in range(54)])
    a = a.resize((W, W), Image.BICUBIC)
    dark = im.convert("RGB", (.84, 0, 0, 0, 0, .82, 0, 0, 0, 0, .93, 0))
    lite = im.convert("RGB", (1.13, 0, 0, 0, 0, 1.09, 0, 0, 0, 0, 1.0, 0))
    return Image.composite(lite, dark, a)


for skin in PAL:
    s = Skin(skin)
    if skin == "paint":
        s.cell = lambda n, f=s.cell: f(n) if n in ("window", "gold", "flower", "water") else brush(f(n), len(n))
    at = Image.new("RGB", (C * N, C * N))
    for i, n in enumerate(CELLS):
        at.paste(s.cell(n).resize((C, C), Image.LANCZOS), (C * (i % N), C * (i // N)))
    at.save(os.path.join(OUT, "atlas_%s.png" % skin))
print("atlases", OUT)
