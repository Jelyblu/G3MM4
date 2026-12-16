"""Plants the feet of a standing loop (idle) on a 6x6 sheet: the boots slide when the whole body drifts
(the video model sways all of her, and smoothsway.py moves whole frames). Each frame's boots are measured
on the sole band and moved back to their mean x; the correction fades out up the legs (full at the soles,
none from the hips up), so the upper body keeps its sway and the legs lean slightly instead of sliding.
Usage: plantfeet.py <in sheet> <out sheet> [hip=0.55]   (hip: fraction of the figure height, from the top,
where the correction reaches zero)"""
import sys, numpy as np, cv2
from PIL import Image
src, out = sys.argv[1], sys.argv[2]; hip = float(sys.argv[3]) if len(sys.argv) > 3 else 0.55
s = Image.open(src).convert('RGBA'); cw, ch = s.width // 6, s.height // 6
C = [np.asarray(s.crop(((i % 6) * cw, (i // 6) * ch, (i % 6 + 1) * cw, (i // 6 + 1) * ch))).astype(np.float32) for i in range(36)]

def feet_x(c):
    """Mean x of the boot soles: the alpha-weighted centroid of the lowest 14 opaque rows."""
    a = c[..., 3] / 255; ys = np.where(a.max(1) > 0.5)[0]; band = a[ys.max() - 13:ys.max() + 1]
    return (band * np.arange(cw)).sum() / band.sum(), ys.min(), ys.max()

m = [feet_x(c) for c in C]; fx = np.array([v[0] for v in m])
top, bot = min(v[1] for v in m), max(v[2] for v in m)
y_hip = top + hip * (bot - top); y_sole = bot - 10
yy = np.arange(ch, dtype=np.float32)
t = np.clip((yy - y_hip) / (y_sole - y_hip), 0, 1); w = t * t * (3 - 2 * t)   # smoothstep up the legs
o = Image.new('RGBA', s.size, (0, 0, 0, 0)); X, Y = np.meshgrid(np.arange(cw, dtype=np.float32), yy)
for i, c in enumerate(C):
    dx = fx.mean() - fx[i]
    pre = c.copy(); pre[..., :3] *= pre[..., 3:] / 255            # premultiplied, so edges don't darken
    r = cv2.remap(pre, (X - dx * w[:, None]).astype(np.float32), Y, cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    a = r[..., 3:].clip(1e-3, 255); r[..., :3] = r[..., :3] * 255 / a
    o.paste(Image.fromarray(r.clip(0, 255).astype(np.uint8)), ((i % 6) * cw, (i // 6) * ch))
o.save(out)
def boots(img):
    """Check, independent of the correction: x of each boot's own silhouette on the sole band, per frame."""
    a = np.asarray(img)[..., 3] > 128; res = []
    for i in range(36):
        c = a[(i // 6) * ch:(i // 6 + 1) * ch, (i % 6) * cw:(i % 6 + 1) * cw]; b = np.where(c.any(1))[0].max()
        n, _, st, cen = cv2.connectedComponentsWithStats(c[b - 14:b + 1].astype(np.uint8))
        xs = sorted(cen[j][0] for j in range(1, n) if st[j, 4] > 15)
        res.append((xs[0], xs[-1]) if len(xs) >= 2 else (np.nan, np.nan))
    return np.array(res)
b0, b1 = boots(s), boots(o)
print('per-boot travel (silhouette), px: back %.2f -> %.2f, front %.2f -> %.2f'
      % (np.nanmax(b0[:, 0]) - np.nanmin(b0[:, 0]), np.nanmax(b1[:, 0]) - np.nanmin(b1[:, 0]),
         np.nanmax(b0[:, 1]) - np.nanmin(b0[:, 1]), np.nanmax(b1[:, 1]) - np.nanmin(b1[:, 1])))
