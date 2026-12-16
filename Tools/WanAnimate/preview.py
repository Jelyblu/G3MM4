"""Sheet -> sequence strip over a dark backdrop, animated GIF at a given fps, and jump stats."""
import sys, numpy as np
from PIL import Image
sheet, strip, gif, fps = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])
s = Image.open(sheet); cw, ch = s.width // 6, s.height // 6
f = [np.asarray(s.crop(((i % 6) * cw, (i // 6) * ch, (i % 6 + 1) * cw, (i // 6 + 1) * ch))).astype(float) for i in range(36)]
d = [np.abs(f[i] - f[(i + 1) % 36]).mean() for i in range(36)]
print('mean %.2f max/mean %.2f loop(35->0)/mean %.2f' % (np.mean(d), max(d) / np.mean(d), d[35] / np.mean(d)))
st = Image.new('RGBA', (cw * 12, ch * 3), (55, 30, 75, 255))
for i in range(36): st.alpha_composite(Image.fromarray(f[i].astype(np.uint8)), ((i % 12) * cw, (i // 12) * ch))
st.save(strip)
bg = [Image.alpha_composite(Image.new('RGBA', (cw, ch), (55, 30, 75, 255)), Image.fromarray(x.astype(np.uint8))).convert('RGB').resize((cw * 2, ch * 2)) for x in f]
bg[0].save(gif, save_all=True, append_images=bg[1:] * 2, duration=round(1000 / fps), loop=0)
