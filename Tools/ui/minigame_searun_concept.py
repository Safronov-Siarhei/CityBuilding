"""Concept screen for mini-game 3 «Морской забег» (2026-12-11): the Blender render (Tools/blender/searun_concept.py,
sandbox camera: 50 degrees, FOV 60) with the HUD of the other mini-games: menu top left, points top centre, the ship's
3 hearts top right (no mending), the «Колба» crystal scale on the left, the miles under the points.

    python Tools/ui/minigame_searun_concept.py
writes Design/concepts/minigame-searun/SeaRun_A_Play.png."""
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
_p = os.path.join(HERE, 'minigame_match3_bar_concepts.py')
_src = open(_p, encoding='utf-8').read().replace('\nmain()\n', '\n')
_K = {'__name__': 'barkit', '__file__': _p}
exec(compile(_src, _p, 'exec'), _K)
globals().update({k: v for k, v in _K.items() if not k.startswith('__')})

OUTS = R + 'Design/concepts/minigame-searun/'
img = Image.open(OUTS + 'SeaRun_Render.png').convert('RGBA')
d = ImageDraw.Draw(img)
put(img, skin('round_main', (96, 96)), (70, 70))
put(img, pic(UI + 'Glyphs/Hud_Menu.png', height=50), (70, 72))
stroked(d, (W // 2, 48), '2 340', 52)
stroked(d, (W // 2, 98), '1 250 м', 30, fill=(220, 236, 255))
heart = pic(UI + 'Glyphs/Hud_Heart.png', height=60)
for i in range(3):
    h = Image.new('RGBA', heart.size, (230, 50, 50, 255) if i < 2 else (90, 70, 70, 255))
    h.putalpha(heart.getchannel('A'))
    put(img, h, (W - 230 + i * 74, 70))
put(img, skin('chip', (190, 66)), (W - 150, 150))
put(img, pic(CRYSTAL, height=48), (W - 200, 150))
d = ImageDraw.Draw(img)
d.text((W - 160, 152), '3', font=font(38), fill=(60, 36, 16), anchor='lm')
# the game's own tube layers (Tools/minigame/m3_tube.py), 62% full, crystal floating above
MG = UI + 'MiniGame/'
back = Image.open(MG + 'M3_TubeBack.png').convert('RGBA')
liq = Image.open(MG + 'M3_TubeLiquid.png').convert('RGBA')
front = Image.open(MG + 'M3_TubeFront.png').convert('RGBA')
tube = back.copy()
cut = int(liq.height * (1 - (38 / 760 + (692 / 760 - 38 / 760) * 0.62)))
tube.alpha_composite(liq.crop((0, cut, liq.width, liq.height)), (0, cut))
tube.alpha_composite(front)
tube = tube.resize((tube.width * 7 // 10, tube.height * 7 // 10), Image.LANCZOS)
put(img, tube, (130, 520))
put(img, pic(CRYSTAL, height=70), (130, 520 - tube.height // 2 - 10))
d = ImageDraw.Draw(img)
stroked(d, (130, 520 + tube.height // 2 + 30), '840 / 1200', 28)
stroked(d, (130, 520 + tube.height // 2 + 62), 'очков', 22)
d = ImageDraw.Draw(img)
caption(img, ['Концепт «Морской забег»: камера как в песочнице (50°), корабль плывёт вверх по трём полосам.',
              'Рифы, ядро с берега (красный круг заранее), морской змей поперёк двух полос, сундуки с золотом = очки.',
              '3 сердца без починки; очки и мили наполняют колбу кристалла; дальше препятствия всё гуще.'])
img.convert('RGB').save(OUTS + 'SeaRun_A_Play.png')
print('written')
