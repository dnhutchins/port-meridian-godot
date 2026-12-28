# The other half of ground.mjs: raw pixels to WebP. The gloss and the crevices go into a picture of their own beside the bumps.
import sys, os
from PIL import Image
src, to = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'godot', 'ground'); os.makedirs(to, exist_ok=True)
for n in ('asphalt', 'concrete', 'grass', 'gravel', 'slabs', 'tiles'):
    c = Image.frombytes('RGBA', (1024, 1024), open(f'{src}/{n}-color.raw', 'rb').read()); m = Image.frombytes('RGBA', (1024, 1024), open(f'{src}/{n}-mat.raw', 'rb').read()); r, g, b, a = m.split()
    c.convert('RGB').save(f'{to}/{n}-color.webp', quality=88, method=6); Image.merge('RGB', (r, g, Image.new('L', r.size, 128))).save(f'{to}/{n}-bump.webp', quality=88, method=6); Image.merge('RGB', (b, a, b)).save(f'{to}/{n}-gloss.webp', quality=80, method=6)
