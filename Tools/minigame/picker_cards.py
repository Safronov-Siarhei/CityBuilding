"""The mini-games picker's card pictures (the user, 2026-12-12, concept Picker_A + «Игра дня» variant 1): one shot per
game cropped to the card's picture box (aspect 1.18), written as small JPGs into UI/MiniGame/Card_<id>.jpg.
    python Tools/minigame/picker_cards.py"""
import os

from PIL import Image

R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..') + '/'
OUT = R + 'Assets/_Project/UI/MiniGame/'
# (id, source, crop box in the source)
SHOTS = [
    ('td', 'RunLogs/td_board_1.png', None),
    ('m3', 'Design/concepts/minigame-match3/Mine3D_Game.png', (430, 120, 1490, 1020)),
    ('sea', 'RunLogs/searun_1.png', (420, 60, 1500, 975)),
    ('pairs', 'Design/concepts/minigame-pairs/Bg_A_Tavern.png', (430, 130, 1490, 1030)),
]
W, H = 472, 400
for gid, src, box in SHOTS:
    im = Image.open(R + src).convert('RGB')
    if box:
        im = im.crop(box)
    s = max(W / im.width, H / im.height)
    im = im.resize((int(im.width * s) + 1, int(im.height * s) + 1), Image.LANCZOS)
    l, t = (im.width - W) // 2, (im.height - H) // 2
    im.crop((l, t, l + W, t + H)).save(OUT + 'Card_' + gid + '.jpg', quality=84)
    print(gid, os.path.getsize(OUT + 'Card_' + gid + '.jpg'))
