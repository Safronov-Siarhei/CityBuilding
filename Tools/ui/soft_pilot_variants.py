"""Sheets of the outlined style variants. Usage: soft_pilot_variants.py <dir with v1 v2 v3>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

src = sys.argv[1]
out = os.path.join(os.path.dirname(__file__), "..", "..", "Design", "concepts", "soft-style")
font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 44)
NAMES = ("1. Мягкий + тонкая обводка", "2. Гранёный + чёрная обводка", "3. Комикс: толстая обводка, тени в два тона")
rows = Image.new("RGB", (1920, 2420), "white")
close = Image.new("RGB", (1920, 1940), "white")
for k, name in enumerate(NAMES):
    im = Image.open(os.path.join(src, "v%d" % (k + 1), "row_new.png")).convert("RGB")
    strip = Image.new("RGB", (1920, 640))
    for i, n in enumerate(("Hovel", "Sawmill", "Tower")):
        c = Image.open(os.path.join(src, "v%d" % (k + 1), "close_%s.png" % n)).convert("RGB")
        strip.paste(c.resize((640, 640), Image.LANCZOS), (640 * i, 0))
    for pic, sheet, step in ((im, rows, 810), (strip, close, 650)):
        ImageDraw.Draw(pic).text((36, 26), name, font=font, fill="white", stroke_width=5, stroke_fill="#4a3020")
        sheet.paste(pic, (0, step * k))
rows.save(os.path.join(out, "Variants_Rows.png"))
close.save(os.path.join(out, "Variants_Close.png"))
