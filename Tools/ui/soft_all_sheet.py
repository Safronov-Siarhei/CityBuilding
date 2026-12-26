"""Lays soft_all.py's pictures out by group. Usage: soft_all_sheet.py <dir> <skin>; the groups are read from soft_buildings.py."""
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFont

D, SKIN = sys.argv[1:3]
OUT = "Design/concepts/soft-style"
src = open("Tools/blender/soft_buildings.py", encoding="utf-8").read()
src = src[src.index("\nALL = ("):]
font = lambda s: ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", s)
heads = [(m.start(), m[1]) for m in re.finditer(r'\n    \("([^"]+)", \(\(', src)] + [(len(src), "")]
T, G = 480, 8
for n, ((a, title), (z, _)) in enumerate(zip(heads, heads[1:])):
    items = re.findall(r'\("(\w+)", (?:lambda: pave\([^)]*\)|[\w.]+), "([^"]+)"\)', src[a:z])
    cols = 4
    rows = -(-len(items) // cols)
    im = Image.new("RGB", (cols * T + (cols - 1) * G, 90 + rows * (T + G)), (250, 244, 230))
    d = ImageDraw.Draw(im)
    d.text((24, 20), title, font=font(48), fill=(74, 42, 34))
    for i, (name, ru) in enumerate(items):
        x, y = (i % cols) * (T + G), 90 + (i // cols) * (T + G)
        im.paste(Image.open(os.path.join(D, "all_%s_%s.png" % (SKIN, name))).convert("RGB"), (x, y))
        d.text((x + T / 2, y + T - 32), ru, font=font(34), fill="white", stroke_width=5, stroke_fill=(74, 42, 34), anchor="mm")
    im.save(os.path.join(OUT, "All_%s_%d.png" % (SKIN, n + 1)))
    print("sheet", n + 1, len(items))
