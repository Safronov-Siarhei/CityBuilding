"""Sheets of the mobile-first styles. Usage: soft_mobile_sheet.py <render dir>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

src = sys.argv[1]
out = os.path.join(os.path.dirname(__file__), "..", "..", "Design", "concepts", "soft-style")
font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 40)
NAMES = (("old", "Сейчас в игре"), ("ink", "9. Нарисованные чёрные линии"), ("soft", "10. Мягкая роспись"),
         ("flat", "11. Крупные формы, без текстуры"), ("cel", "12. Тёплый мультфильм"))
for kind, skip in (("row", 1), ("town", 0)):
    names = NAMES[skip:]
    sheet = Image.new("RGB", (1920, 910 * len(names) - 10), "white")
    for i, (k, t) in enumerate(names):
        im = Image.open(os.path.join(src, "%s_%s.png" % (k, kind))).convert("RGB")
        ImageDraw.Draw(im).text((30, 24), t, font=font, fill="white", stroke_width=5, stroke_fill="#4a3020")
        sheet.paste(im, (0, 910 * i))
    sheet.save(os.path.join(out, "Mobile_%s.png" % ("Rows" if kind == "row" else "Town")))
