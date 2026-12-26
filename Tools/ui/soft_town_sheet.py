"""Comparison sheets of soft_town.py's renders. Usage: soft_town_sheet.py <dir>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

D = sys.argv[1]
OUT = "Design/concepts/soft-style"
F = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 46)
NAMES = (("old", "Сейчас в игре"), ("paint", "5. Рисованная сказка (облегчённая)"), ("flat", "11. Крупные формы"))
for shot in ("wide", "near", "kinds"):
    ims = [Image.open(os.path.join(D, "town_%s_%s.png" % (k, shot))).convert("RGB") for k, _ in NAMES]
    w, h = ims[0].size
    sheet = Image.new("RGB", (w, h * 3 + 20), "white")
    d = ImageDraw.Draw(sheet)
    for i, (im, (_, t)) in enumerate(zip(ims, NAMES)):
        sheet.paste(im, (0, i * (h + 10)))
        d.text((30, i * (h + 10) + 22), t, font=F, fill="white", stroke_width=6, stroke_fill=(74, 42, 34))
    sheet.save(os.path.join(OUT, "Town_%s.png" % shot.capitalize()))
