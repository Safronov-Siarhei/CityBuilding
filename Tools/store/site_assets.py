"""Pictures for the site's home page (docs/index.html, https://citycraft-game.web.app/; the user, 2026-11-28: «давай
сделаем сайт»): the main menu's mode cards (game renders) made small for phones.

    python Tools/store/site_assets.py  ->  docs/assets/mode_sandbox.jpg, mode_invasion.jpg, mode_campaign.jpg
"""
import os

from PIL import Image

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
ART = R + 'Assets/_Project/UI/MenuArt/'
OUT = R + 'docs/assets/'

for name in ('Sandbox', 'Invasion', 'Campaign'):
    im = Image.open(ART + 'Card_%s.png' % name).convert('RGB').resize((560, 630), Image.LANCZOS)
    path = OUT + 'mode_%s.jpg' % name.lower()
    im.save(path, quality=82, optimize=True, progressive=True)
    print(path, os.path.getsize(path) // 1024, 'KB')

# the feature list's round icons: the game's own white glyphs, tinted the page's brown
GLYPHS = R + 'Assets/_Project/UI/Glyphs/'
for name, out in (('Hammer', 'build'), ('Hud_World', 'islands'), ('Swords', 'army'), ('Skull', 'dungeons'),
                  ('Upgrade', 'research'), ('Hud_Save', 'cloud')):
    g = Image.open(GLYPHS + name + '.png').convert('RGBA')
    g = g.crop(g.getbbox())
    k = 56 / max(g.size)
    g = g.resize((max(1, round(g.width * k)), max(1, round(g.height * k))), Image.LANCZOS)
    tint = Image.new('RGBA', g.size, (90, 48, 16, 255))
    tint.putalpha(g.split()[3])
    path = OUT + 'ico_%s.png' % out
    tint.save(path, optimize=True)
    print(path)
