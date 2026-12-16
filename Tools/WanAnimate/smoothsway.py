"""Smooth the whole-body drift of a looping 6x6 sheet: measures each frame's global shift, smooths that
path cyclically and moves every frame (sub-pixel) onto the smoothed path. The sway stays, the jerks go.
Usage: smoothsway.py <in sheet> <out sheet> [sigma=3]"""
import sys, numpy as np, cv2
from PIL import Image
src, out = sys.argv[1], sys.argv[2]; sig = float(sys.argv[3]) if len(sys.argv) > 3 else 3
s = Image.open(src).convert('RGBA'); cw, ch = s.width // 6, s.height // 6
C = [np.asarray(s.crop(((i % 6) * cw, (i // 6) * ch, (i % 6 + 1) * cw, (i // 6 + 1) * ch))).astype(np.float32) for i in range(36)]
g = [cv2.cvtColor(c[..., :3], cv2.COLOR_RGB2GRAY) * (c[..., 3] / 255) for c in C]
d = np.array([cv2.phaseCorrelate(g[i], g[(i + 1) % 36])[0] for i in range(36)])
d -= d.mean(0)                               # the loop must close: no net drift over the cycle
path = np.vstack([[0, 0], np.cumsum(d, 0)[:-1]])
k = np.arange(-18, 18); w = np.exp(-k ** 2 / (2 * sig ** 2)); w /= w.sum()
smooth = np.array([[sum(w[j] * path[(i + k[j]) % 36, a] for j in range(36)) for a in (0, 1)] for i in range(36)])
o = Image.new('RGBA', s.size, (0, 0, 0, 0))
for i, c in enumerate(C):
    dx, dy = smooth[i] - path[i]
    M = np.float32([[1, 0, dx], [0, 1, dy]])
    pre = c.copy(); pre[..., :3] *= pre[..., 3:] / 255     # premultiply so edges don't darken
    r = cv2.warpAffine(pre, M, (cw, ch), flags=cv2.INTER_CUBIC, borderValue=0)
    a = r[..., 3:].clip(1e-3, 255); r[..., :3] = r[..., :3] * 255 / a; r = r.clip(0, 255)
    o.paste(Image.fromarray(r.astype(np.uint8)), ((i % 6) * cw, (i // 6) * ch))
o.save(out); print('max correction px %.2f' % np.abs(smooth - path).max())
