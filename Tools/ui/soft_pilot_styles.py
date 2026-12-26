"""Sheets of styles 4-8 (style 2 beside them for comparison). Usage: soft_pilot_styles.py <dir with v2 v4..v8>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

src = sys.argv[1]
out = os.path.join(os.path.dirname(__file__), "..", "..", "Design", "concepts", "soft-style")
font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 38)
NAMES = {4: "4. Игрушечный пластик", 5: "5. Рисованная сказка", 6: "6. Кривые домики", 7: "7. Пастель",
         8: "8. Чистый минимализм", 2: "2. Для сравнения: гранёный + обводка"}
grid = Image.new("RGB", (1930, 1590), "white")
close = Image.new("RGB", (1920, 5 * 560 - 10), "white")


def tag(im, text):
    ImageDraw.Draw(im).text((24, 18), text, font=font, fill="white", stroke_width=5, stroke_fill="#4a3020")


for i, (k, name) in enumerate(NAMES.items()):
    d = os.path.join(src, "v%d" % k)
    im = Image.open(os.path.join(d, "row_new.png")).convert("RGB").crop((190, 0, 1652, 800)).resize((960, 525), Image.LANCZOS)
    tag(im, name)
    grid.paste(im, (970 * (i % 2), 533 * (i // 2)))
    if k == 2:
        continue
    strip = Image.new("RGB", (1920, 550))
    for j, n in enumerate(("Hovel", "Sawmill", "Tower")):
        c = Image.open(os.path.join(d, "close_%s.png" % n)).convert("RGB").resize((640, 640), Image.LANCZOS)
        strip.paste(c.crop((0, 0, 640, 550)), (640 * j, 0))
    tag(strip, name)
    close.paste(strip, (0, 560 * i))
grid.save(os.path.join(out, "Styles_Rows.png"))
close.save(os.path.join(out, "Styles_Close.png"))
