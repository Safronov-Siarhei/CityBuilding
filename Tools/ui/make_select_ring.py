"""Gold selection rim for round HUD buttons (the user, 2026-12-13: the chosen squad was a flat yellow disc,
not our style). A hollow gold ring with a dark-brown outline and a light top edge, drawn over the wooden
button's rim; the button stays visible inside.

    python Tools/ui/make_select_ring.py  ->  Assets/_Project/UI/Skin/select_ring.png
"""
import math, os
from PIL import Image

S = 256
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets/_Project/UI/Skin/select_ring.png")
im = Image.new("RGBA", (S * 4, S * 4))
px = im.load()
c = S * 2
r_out, r_in = S * 2 - 6, S * 2 - 6 - 64          # outer edge, inner edge (x4 supersampled)
for y in range(S * 4):
    for x in range(S * 4):
        d = math.hypot(x - c + .5, y - c + .5)
        if r_in - 10 <= d <= r_out:
            if d > r_out - 10 or d < r_in:       # dark outline both sides
                px[x, y] = (90, 50, 24, 255)
            else:
                t = (d - r_in) / (r_out - 10 - r_in)                 # 0 inner .. 1 outer
                k = 1 - abs(t - .45) * 1.2                           # bright band in the middle
                up = (c - y) / (S * 2)                               # lighter on top
                g = max(0., min(1., .55 + .35 * k + .18 * up))
                px[x, y] = (int(150 + 105 * g), int(96 + 110 * g), int(24 + 50 * g), 255)
im = im.resize((S, S), Image.LANCZOS)
im.save(OUT)
