"""Turns a tutorial clip's frames (playtest_shots/clips/<name>/f000.png..., TutorialClips.cs) into a GIF preview
and a sprite sheet the game plays. Usage: python Tools/ui/tutorial_clip.py <name> [out_dir] [frame_width]"""
import os, sys, glob, math
from PIL import Image

name = sys.argv[1]
out = sys.argv[2] if len(sys.argv) > 2 else os.path.join('Design', 'concepts', 'tutorial-clips')
width = int(sys.argv[3]) if len(sys.argv) > 3 else 320
frames = [Image.open(p).convert('RGB') for p in sorted(glob.glob(os.path.join('playtest_shots', 'clips', name, 'f*.png')))]
if not frames: sys.exit('no frames')
h = round(frames[0].height * width / frames[0].width)
small = [f.resize((width, h), Image.LANCZOS) for f in frames]
os.makedirs(out, exist_ok=True)
small[0].save(os.path.join(out, name + '.gif'), save_all=True, append_images=small[1:], duration=1000 // 12, loop=0, optimize=True)
cols = math.ceil(math.sqrt(len(small)))
rows = math.ceil(len(small) / cols)
sheet = Image.new('RGB', (cols * width, rows * h))
for i, f in enumerate(small): sheet.paste(f, ((i % cols) * width, (i // cols) * h))
sheet.save(os.path.join(out, name + '_sheet.jpg'), quality=82)
print(len(small), 'frames', cols, 'x', rows, os.path.getsize(os.path.join(out, name + '_sheet.jpg')) // 1024, 'KB sheet',
      os.path.getsize(os.path.join(out, name + '.gif')) // 1024, 'KB gif')
