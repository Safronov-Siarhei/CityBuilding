"""Squad window concept (the user, 2026-12-13: «новый концепт окна на основе существующей логики»).
Same logic as the built window (Garrison + up to 5 squads, tap a soldier to move him, create a squad),
laid out as columns: every squad visible at once, tabs that show which one is open, no dropdowns.

    python Tools/ui/squad_window_concept.py <playtest screenshot>  ->  Design/concepts/squad-window/Squads_A.png
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from diplomacy_concepts import (W, H, INK, CREAM, SKIN, SHOP, GLYPHS, ICONS, load, nine, panel, card, text, put, dim, font)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Design/concepts/squad-window")
GOLD = (236, 172, 60)


def bg(shot):
    im = Image.open(shot).convert("RGB"); im = im.crop((50, 32, im.width - 36, im.height - 10)).resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(6))
    c = im.convert("RGBA"); dim(c, 120); return c


def pill(kind, w, h):
    return nine(os.path.join(ROOT, "Assets/_Project/UI/Skin", f"pill_{kind}.png"), (w, h), (h // 2, h // 2, h // 2, h // 2))


def soldier(c, x, y, w, sel=False, name="Копейщик", lvl=1, hp=1.0):
    h = 92
    cd = card(w, h, sel); c.alpha_composite(cd, (x, y))
    d = ImageDraw.Draw(c)
    p = load(ICONS, "PortraitSpearman", (72, 72)); c.alpha_composite(p, (x + 12, y + 10))
    text(d, (x + 96, y + 28), name, 26, INK, anchor="lm")
    text(d, (x + 96, y + 56), f"Ур. {lvl}", 22, (110, 80, 40), "Bold", anchor="lm")
    bx0, bx1 = x + 170, x + w - 18
    d.rounded_rectangle([bx0, y + 50, bx1, y + 64], 7, fill=(90, 60, 30))
    d.rounded_rectangle([bx0 + 2, y + 52, bx0 + 2 + int((bx1 - bx0 - 4) * hp), y + 62], 5, fill=(80, 170, 60))


def column(c, x, y, w, h, crest_i, title, count, n, sel=-1, target=False, garrison=False):
    d = ImageDraw.Draw(c)
    fill = (226, 140, 58, 255) if not target else (240, 196, 90, 255)
    d.rounded_rectangle([x, y, x + w, y + h], 22, fill=fill, outline=(150, 86, 30), width=5)
    if target:
        d.rounded_rectangle([x - 6, y - 6, x + w + 6, y + h + 6], 26, outline=(255, 236, 140), width=6)
    # header: crest + name + count
    if garrison:
        cr = load(ICONS, "Barracks", (86, 86))
    else:
        cr = load(GLYPHS, f"Crest_{crest_i}", (86, 86))
    c.alpha_composite(cr, (x + 16, y + 14))
    text(d, (x + 114, y + 42), title, 30, CREAM, anchor="lm", stroke=3, stroke_fill=(90, 46, 16))
    text(d, (x + 114, y + 80), f"{count}", 26, CREAM, "Bold", anchor="lm", stroke=2, stroke_fill=(90, 46, 16))
    d.line([(x + 16, y + 118), (x + w - 16, y + 118)], fill=(150, 86, 30), width=3)
    for i in range(n):
        soldier(c, x + 14, y + 132 + i * 102, w - 28, sel == i, hp=1.0 if i % 3 else 0.7)
    if target:
        text(d, (x + w / 2, y + h - 46), "Нажми — перевести сюда", 24, (110, 60, 10), "Bold")


def new_column(c, x, y, w, h):
    d = ImageDraw.Draw(c)
    for i in range(0, 2 * (w + h), 28):   # dashed frame
        pass
    d.rounded_rectangle([x, y, x + w, y + h], 22, fill=(250, 232, 190, 120), outline=(170, 120, 60), width=4)
    plus = pill("gold", 110, 110); put(c, plus, x + w / 2, y + h / 2 - 50)
    text(d, (x + w / 2, y + h / 2 - 54), "+", 80, CREAM, stroke=4, stroke_fill=(110, 60, 10))
    text(d, (x + w / 2, y + h / 2 + 40), "Новый отряд", 30, INK)
    text(d, (x + w / 2, y + h / 2 + 78), "до 5 отрядов", 22, (110, 80, 40), "Bold")


def main():
    shot = sys.argv[1]
    c = bg(shot)
    px, py, pw, ph = 120, 50, 1680, 990
    c.alpha_composite(panel(pw, ph), (px, py))
    d = ImageDraw.Draw(c)
    # tabs: the open one gold and raised, the other one wood
    t1 = pill("gold", 400, 84); t2 = pill("wood_light", 400, 76)
    put(c, t1, W / 2 - 215, py + 92); put(c, t2, W / 2 + 215, py + 94)
    text(d, (W / 2 - 215, py + 88), "Отряды", 36, CREAM, stroke=3, stroke_fill=(110, 60, 10))
    text(d, (W / 2 + 215, py + 90), "Создать отряд", 32, (90, 60, 30))
    # columns
    cy, ch, cw, gap = py + 170, 640, 360, 26
    x0 = px + 50
    column(c, x0, cy, cw, ch, 0, "Гарнизон", "5 солдат", 5, sel=1, garrison=True)
    column(c, x0 + (cw + gap), cy, cw, ch, 0, "Отряд 1", "3 / 20", 3, target=True)
    column(c, x0 + 2 * (cw + gap), cy, cw, ch, 1, "Отряд 2", "4 / 20", 4)
    new_column(c, x0 + 3 * (cw + gap), cy, cw, ch)
    # the move arrow from the chosen soldier to the target column
    sx, sy = x0 + cw - 10, cy + 132 + 102 + 46
    tx = x0 + cw + gap + 40
    d.line([(sx, sy), (tx, sy)], fill=(255, 236, 140), width=10)
    d.polygon([(tx + 26, sy), (tx - 4, sy - 20), (tx - 4, sy + 20)], fill=(255, 236, 140))
    text(d, (W / 2, py + ph - 120), "Нажми на солдата, потом на отряд — он перейдёт туда", 26, (90, 60, 30), "Bold")
    # «Закрыть» underlined, as in the newer windows
    zx, zy = W / 2, py + ph - 66
    text(d, (zx, zy), "Закрыть", 32, INK)
    tw = d.textlength("Закрыть", font=font(32))
    d.line([(zx - tw / 2, zy + 22), (zx + tw / 2, zy + 22)], fill=INK, width=3)
    os.makedirs(OUT, exist_ok=True)
    c.convert("RGB").save(os.path.join(OUT, "Squads_A.png"))


if __name__ == "__main__":
    main()
