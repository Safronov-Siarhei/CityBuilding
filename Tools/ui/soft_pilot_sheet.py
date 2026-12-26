"""Review sheets of the soft-style pilot: before/after rows and three close-ups. Usage: soft_pilot_sheet.py <render dir>"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

src = sys.argv[1]
out = os.path.join(os.path.dirname(__file__), "..", "..", "Design", "concepts", "soft-style")
os.makedirs(out, exist_ok=True)
font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 44)


def tag(im, text, xy=(36, 30)):
    ImageDraw.Draw(im).text(xy, text, font=font, fill="white", stroke_width=5, stroke_fill="#4a3020")


a, b = (Image.open(os.path.join(src, "row_%s.png" % k)).convert("RGB") for k in ("old", "new"))
tag(a, "Сейчас"), tag(b, "Новый стиль")
sheet = Image.new("RGB", (1920, 1610), "white")
sheet.paste(a, (0, 0)), sheet.paste(b, (0, 810))
sheet.save(os.path.join(out, "Pilot_Before_After.png"))
close = Image.new("RGB", (1920, 640))
for i, (n, t) in enumerate((("Hovel", "Лачуга"), ("Sawmill", "Лесопилка"), ("Tower", "Башня"))):
    im = Image.open(os.path.join(src, "close_%s.png" % n)).convert("RGB").resize((640, 640), Image.LANCZOS)
    tag(im, t)
    close.paste(im, (640 * i, 0))
close.save(os.path.join(out, "Pilot_Close.png"))
