"""Four frame concepts for the tutorial clip window (the user disliked the parchment panel, 2026-12-19).
python Tools/ui/tutorial_clip_frames.py -> Design/concepts/tutorial-clips/Frame_{A,B,C,D}.png + Frames_All.png"""
import glob, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = 'Design/concepts/tutorial-clips'
SKIN = 'Assets/_Project/Resources/HudSkins/Classic/'
BG = Image.open('playtest_shots/store/s1_a_ui_ru.png').convert('RGBA').resize((1920, 1080))
CLIP = Image.open(sorted(glob.glob('playtest_shots/clips/lighthouse/f*.png'))[44]).convert('RGBA')
CAP = 'Маяк открывает туман'
BOLD = 'C:/Windows/Fonts/georgiab.ttf'
CW, CH = 440, 275
AT = (130, 400)

def font(s): return ImageFont.truetype(BOLD, s)
def nine(img, w, h, b):
    l, t, r, bt = b; W, H = img.size; o = Image.new('RGBA', (w, h))
    for src, dst in [((0,0,l,t),(0,0,l,t)),((W-r,0,W,t),(w-r,0,w,t)),((0,H-bt,l,H),(0,h-bt,l,h)),((W-r,H-bt,W,H),(w-r,h-bt,w,h)),
                     ((l,0,W-r,t),(l,0,w-r,t)),((l,H-bt,W-r,H),(l,h-bt,w-r,h)),((0,t,l,H-bt),(0,t,l,h-bt)),((W-r,t,W,H-bt),(w-r,t,w,h-bt)),((l,t,W-r,H-bt),(l,t,w-r,h-bt))]:
        o.paste(img.crop(src).resize((dst[2]-dst[0], dst[3]-dst[1]), Image.LANCZOS), dst[:2])
    return o
def rounded(img, r):
    m = Image.new('L', img.size, 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, img.width-1, img.height-1), r, fill=255)
    o = img.copy(); o.putalpha(m); return o
def shadow(size, r, blur=14, alpha=150, pad=30):
    s = Image.new('RGBA', (size[0]+pad*2, size[1]+pad*2), (0,0,0,0))
    ImageDraw.Draw(s).rounded_rectangle((pad, pad+8, pad+size[0], pad+size[1]+8), r, fill=(0,0,0,alpha))
    return s.filter(ImageFilter.GaussianBlur(blur)), pad
def outlined(d, xy, text, f, fill, edge, w=3, anchor='mm'):
    d.text(xy, text, font=f, fill=fill, anchor=anchor, stroke_width=w, stroke_fill=edge)
clip = CLIP.resize((CW, CH), Image.LANCZOS)

def a_wood():
    b = 22; w, h = CW + b*2, CH + b*2
    o = Image.new('RGBA', (w, h + 80))
    d = ImageDraw.Draw(o)
    for i in range(b):
        c = (92 + i*2, 56 + i, 30 + i//2, 255)
        d.rounded_rectangle((i, i, w-1-i, h-1-i), 16-min(i, 14), outline=c, width=1)
    d.rounded_rectangle((0, 0, w-1, h-1), 16, outline=(52, 30, 14, 255), width=3)
    d.rectangle((b-3, b-3, w-b+2, h-b+2), outline=(214, 172, 82, 255), width=3)
    o.paste(clip, (b, b))
    for cx, cy in [(11, 11), (w-12, 11), (11, h-12), (w-12, h-12)]:
        d.ellipse((cx-8, cy-8, cx+8, cy+8), fill=(236, 196, 96, 255), outline=(120, 80, 24, 255), width=2)
    plaque = nine(Image.open(SKIN + 'plaque.png').convert('RGBA'), 400, 104, (50, 48, 50, 48))
    o.alpha_composite(plaque, ((w-400)//2, h - 34))
    outlined(d, (w//2, h + 18), CAP, font(26), (255, 236, 190), (60, 34, 12), 3)
    return o

def b_medal():
    r = 165; R = r + 22; size = R * 2 + 4
    o = Image.new('RGBA', (size, size + 80))
    m = Image.new('L', (r*2, r*2), 0); ImageDraw.Draw(m).ellipse((0, 0, r*2-1, r*2-1), fill=255)
    c = CLIP.crop(((CLIP.width-CLIP.height)//2, 0, (CLIP.width+CLIP.height)//2, CLIP.height)).resize((r*2, r*2), Image.LANCZOS); c.putalpha(m)
    d = ImageDraw.Draw(o); cx = cy = R + 2
    d.ellipse((cx-R, cy-R, cx+R, cy+R), fill=(70, 40, 16, 255))
    for i in range(16):
        t = abs(i - 8) / 8
        d.ellipse((cx-R+3+i, cy-R+3+i, cx+R-3-i, cy+R-3-i), outline=(int(246-60*t), int(204-70*t), int(104-50*t), 255), width=1)
    o.paste(c, (cx - r, cy - r), c)
    d.ellipse((cx-r, cy-r, cx+r, cy+r), outline=(90, 56, 20, 255), width=3)
    y = size - 18
    d.polygon([(cx-210, y), (cx+210, y), (cx+190, y+30), (cx+210, y+60), (cx-210, y+60), (cx-190, y+30)], fill=(168, 38, 32, 255))
    d.line([(cx-200, y+6), (cx+200, y+6)], fill=(214, 82, 66, 255), width=2)
    outlined(d, (cx, y+30), CAP, font(25), (255, 240, 210), (90, 16, 12), 2)
    return o

def c_scroll():
    pw, ph = CW + 60, CH + 110
    o = Image.new('RGBA', (pw + 40, ph + 40))
    d = ImageDraw.Draw(o)
    d.rectangle((20, 20, 20+pw, 20+ph), fill=(240, 222, 178, 255))
    for i in range(0, ph, 3):
        d.line([(20, 20+i), (20+pw, 20+i)], fill=(232, 210, 160, 255) if i % 6 else (244, 228, 188, 255))
    for y in (6, ph + 6):
        for i in range(28):
            t = abs(i - 14) / 14
            col = (int(150 - 70*t), int(96 - 50*t), int(48 - 26*t), 255)
            d.line([(4, y+i), (pw+36, y+i)], fill=col)
        for x in (0, pw+24):
            d.rounded_rectangle((x, y-4, x+16, y+32), 6, fill=(214, 170, 78, 255), outline=(110, 70, 22, 255), width=2)
    o.paste(clip, (50, 48))
    d.rectangle((48, 46, 50+CW+1, 48+CH+1), outline=(120, 84, 40, 255), width=2)
    d.text((20+pw//2, 48+CH+38), CAP, font=font(27), fill=(80, 50, 22), anchor='mm')
    return o

def d_clean():
    r = 22; o = Image.new('RGBA', (CW + 60, CH + 60))
    s, pad = shadow((CW, CH), r); o.alpha_composite(s.crop((pad-30, pad-30, pad-30+o.width, pad-30+o.height)))
    c = clip.copy()
    g = Image.new('RGBA', c.size, (0, 0, 0, 0)); gd = ImageDraw.Draw(g)
    for i in range(80): gd.line([(0, CH-80+i), (CW, CH-80+i)], fill=(0, 0, 0, int(170 * i / 80)))
    c.alpha_composite(g)
    d = ImageDraw.Draw(c); outlined(d, (CW//2, CH-30), CAP, font(27), (255, 255, 255), (20, 14, 8), 3)
    c = rounded(c, r); o.alpha_composite(c, (30, 30))
    ImageDraw.Draw(o).rounded_rectangle((30, 30, 30+CW-1, 30+CH-1), r, outline=(236, 196, 96, 255), width=4)
    return o

os.makedirs(OUT, exist_ok=True)
shots = []
for key, make, title in (('A', a_wood, 'А. Деревянная рамка'), ('B', b_medal, 'Б. Медальон'), ('C', c_scroll, 'В. Свиток'), ('D', d_clean, 'Г. Без рамки')):
    bg = BG.copy(); bg.alpha_composite(make(), AT)
    outlined(ImageDraw.Draw(bg), (960, 1040), title, font(40), (255, 255, 255), (0, 0, 0), 4)
    bg.convert('RGB').save(f'{OUT}/Frame_{key}.png'); shots.append(bg.convert('RGB'))
sheet = Image.new('RGB', (1920, 1080))
for i, s in enumerate(shots): sheet.paste(s.resize((960, 540), Image.LANCZOS), ((i % 2) * 960, (i // 2) * 540))
sheet.save(f'{OUT}/Frames_All.png')
print('ok')
