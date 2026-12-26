"""The five new designs next to the ones in the game. Usage: soft_five_sheet.py <dir>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

D, OUT, T, G, H = sys.argv[1], "Design/concepts/soft-style", 720, 10, 96
font = lambda s: ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", s)
INK = (74, 42, 34)
for n, group in enumerate(((("Castle", "Ратуша"), ("Laboratory", "Лаборатория")), (("Tavern", "Таверна"), ("Smelter", "Плавильня"), ("FisherHut", "Рыбацкая хижина")))):
    im = Image.new("RGB", (T * 3 + G * 2, H + len(group) * (T + G)), (250, 244, 230))
    d = ImageDraw.Draw(im)
    for c, t in enumerate(("Opus 5.5: сейчас в игре", "Opus 5.6: новая модель", "Opus 5.6: с другой стороны")):
        d.text((c * (T + G) + T / 2, H / 2), t, font=font(42), fill=INK, anchor="mm")
    for r, (name, ru) in enumerate(group):
        for c, tag in enumerate(("old_a", "new_a", "new_b")):
            im.paste(Image.open(os.path.join(D, "five_%s_%s.png" % (name, tag))).convert("RGB").resize((T, T), Image.LANCZOS), (c * (T + G), H + r * (T + G)))
        d.text((24, H + r * (T + G) + 18), ru, font=font(44), fill="white", stroke_width=6, stroke_fill=INK)
    im.save(os.path.join(OUT, "Five_%d.png" % (n + 1)))
